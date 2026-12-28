//! BattlegroundsTracker: reads the four boards of a Duos Combat.
//!
//! cinder tells the players of a Duos team apart by their Player entities, but real logs have only two of those: ours,
//! and one that stands for every opponent. Here the PLAYER_ID of the heroes tells whose board it is. How the log lays
//! out a Duos Combat is in the repo's docs/power-log.md.

use super::*;

/// Follows one Power.log: cinder's tracker, plus the boards of the latest Duos Combat.
#[derive(Default)]
pub struct LogReader {
    pub tracker: Tracker,
    in_combat: bool,
    combat: BoardsSeen,
}

/// The boards of a whole Duos Combat.
pub struct DuosBoards {
    /// The two boards the Combat starts with, at the first attack, as in Solo.
    pub fronts: Combat,
    /// No minion attacked before a Reserve board entered: `fronts` stands as the boards entered, before Start of Combat.
    pub fronts_as_entered: bool,
    /// Our Reserve board and the opponents', each alone on its own side, before its Start of Combat.
    pub reserves: [Combat; 2],
}

/// What the log has shown of the latest Duos Combat's boards.
#[derive(Default)]
struct BoardsSeen {
    /// Our own board as the Combat starts.
    own: Option<Combat>,
    /// The other players' boards, which the log copies before any board enters.
    copies: Vec<BoardCopy>,
    /// The Front boards, as they entered.
    fronts: Option<Combat>,
    /// The heroes now facing each other, ours first.
    heroes: Option<[u32; 2]>,
    reserves: [Option<Combat>; 2],
}

/// The entities of a player's copied board, in the order the log creates them.
#[derive(Default)]
struct BoardCopy {
    hero: u32,
    /// The hero's powers, trinkets and Deity, and the hand.
    others: Vec<u32>,
    board: Vec<u32>,
    on_board: bool,
    complete: bool,
}

impl LogReader {
    pub fn ingest(&mut self, line: &[u8]) {
        self.tracker.ingest(line);
        if !self.is_duos() {
            return;
        }
        let Some((_, event)) = log::parse(line) else {
            return;
        };
        match event {
            Event::Tag {
                entity: Some(Reference::Game),
                tag: "BACON_IN_COMBAT_PHASE",
                value,
            } => {
                self.in_combat = value == "1";
                if self.in_combat {
                    self.combat = BoardsSeen {
                        own: self.tracker.boards_in_play(),
                        ..BoardsSeen::default()
                    };
                }
            }
            _ if !self.in_combat => {}
            // Set back to 0 once the boards that now face each other are complete.
            Event::Tag {
                entity: Some(Reference::Game),
                tag: "3533",
                value: "0",
            } => self.see_boards_enter(),
            Event::Tag {
                entity: Some(Reference::Id(hero)),
                tag: "BACON_COMBAT_PHASE_HERO",
                value: "1",
            } => self.combat.copies.push(BoardCopy {
                hero,
                ..BoardCopy::default()
            }),
            event => {
                if let Some(copy) = self.combat.copies.last_mut() {
                    copy.see(&event);
                }
            }
        }
    }

    pub fn is_duos(&self) -> bool {
        self.tracker.mode.contains("DUO")
    }

    /// The boards of the latest Combat; none until its first attack, or when the log doesn't give all four.
    pub fn duos_boards(&self) -> Option<DuosBoards> {
        let attacked = self.tracker.fights.last()?;
        let entered = self.combat.fronts.as_ref()?;
        if attacked.round != entered.round {
            return None;
        }
        let [Some(ours), Some(theirs)] = &self.combat.reserves else {
            return None;
        };
        let fronts_as_entered = heroes(attacked) != heroes(entered);
        let mut boards = DuosBoards {
            fronts: if fronts_as_entered { entered } else { attacked }.clone(),
            fronts_as_entered,
            reserves: [ours.clone(), theirs.clone()],
        };
        let tracker = &self.tracker;
        for combat in std::iter::once(&mut boards.fronts).chain(&mut boards.reserves) {
            // What the log has told since then of the cards it hid, as cinder does in Solo.
            let later = &tracker.combat_lookahead;
            later.backfill_combat(combat, tracker.game_entity, &tracker.seats);
        }
        for reserve in &mut boards.reserves {
            forget_unknown_cards_in_hand(reserve);
        }
        Some(boards)
    }

    /// Takes the boards that have just entered: both Front boards, then each Reserve board as it takes over.
    fn see_boards_enter(&mut self) {
        let Some(combat) = self.tracker.boards_in_play() else {
            return;
        };
        let now = heroes(&combat);
        let before = std::mem::replace(&mut self.combat.heroes, now);
        // The heroes that cinder waits for to strike at the end.
        self.tracker.combat_heroes = now;
        if self.combat.fronts.is_none() {
            // A copy stands for a Reserve board until that enters.
            if let Some(now) = now {
                self.combat.reserves = [self.copied_teammate(now[0]), self.copied_opponent(now[1])];
            }
            self.combat.fronts = Some(before_start_of_combat(combat));
            return;
        }
        for (index, side) in [CombatSide::Friendly, CombatSide::Opposing]
            .into_iter()
            .enumerate()
        {
            if now.map(|heroes| heroes[index]) != before.map(|heroes| heroes[index]) {
                self.combat.reserves[index] = Some(alone(combat.clone(), side));
            }
        }
    }

    /// Our team's Reserve board, when `front` is the hero of our Front board.
    fn copied_teammate(&self, front: u32) -> Option<Combat> {
        let local = self.tracker.local_player()?;
        if self.player_of(front) != local.player_id {
            return Some(alone(self.combat.own.clone()?, CombatSide::Friendly));
        }
        self.copy(CombatSide::Friendly, |player| {
            Some(player) == local.teammate()
        })
    }

    /// The opponents' Reserve board, when `front` is the hero of their Front board.
    fn copied_opponent(&self, front: u32) -> Option<Combat> {
        let local = self.tracker.local_player()?;
        let known = [local.player_id, local.teammate(), self.player_of(front)];
        self.copy(CombatSide::Opposing, |player| {
            !known.contains(&Some(player))
        })
    }

    fn copy(&self, side: CombatSide, is_wanted: impl Fn(u8) -> bool) -> Option<Combat> {
        let mut copies = self.combat.copies.iter();
        let copy = copies.find(|copy| self.player_of(copy.hero).is_some_and(&is_wanted))?;
        Some(alone(self.tracker.play_copy(copy, side)?, side))
    }

    fn player_of(&self, hero: u32) -> Option<u8> {
        self.tracker.entities.get(&hero)?.player_id
    }
}

impl Entity {
    fn teammate(&self) -> Option<u8> {
        self.tags.get("BACON_DUO_TEAMMATE_PLAYER_ID")?.parse().ok()
    }
}

impl BoardCopy {
    fn see(&mut self, event: &Event<'_>) {
        match event {
            _ if self.complete => {}
            Event::Entity {
                entity: Reference::Id(id),
                created: true,
                ..
            } => {
                let cards = if self.on_board {
                    &mut self.board
                } else {
                    &mut self.others
                };
                cards.push(*id);
            }
            // 1 while the minions are created.
            Event::Tag {
                entity: Some(Reference::Game),
                tag: "1453",
                value,
            } => (self.on_board, self.complete) = (*value == "1", *value == "0"),
            _ => {}
        }
    }
}

impl Tracker {
    /// Both sides as they stand.
    fn boards_in_play(&self) -> Option<Combat> {
        let local = self.local_seat()?;
        let opponent = *self.seats.keys().find(|&&seat| seat != local)?;
        self.capture_fight_for_seats("", local, opponent, None, None)
            .map(|(combat, _)| combat)
    }

    /// A copied board as cinder reads it when it is in play on one side, with nothing else there.
    fn play_copy(&self, copy: &BoardCopy, side: CombatSide) -> Option<Combat> {
        let local = self.local_seat()?;
        let mut seats = self.seats.keys();
        let seat = *seats.find(|&&seat| (seat == local) == (side == CombatSide::Friendly))?;
        let mut stage = Tracker {
            mode: self.mode.clone(),
            turn: self.turn,
            hs_build: self.hs_build,
            game_entity: self.game_entity,
            observed_local_seat: self.observed_local_seat,
            seats: self.seats.clone(),
            ..Tracker::default()
        };
        let is = |id: &u32, kind: &str| {
            self.entities.get(id).and_then(Self::entity_card_type) == Some(kind)
        };
        let anomalies = self
            .entities
            .keys()
            .filter(|id| is(id, "BATTLEGROUND_ANOMALY"));
        // The cards go on stage with their enchantments and the cards that their effects refer to.
        let mut ids: Vec<u32> = [&[copy.hero][..], &copy.others, &copy.board].concat();
        ids.extend(self.game_entity.iter().chain(anomalies));
        while let Some(id) = ids.pop() {
            let Some(entity) = self.entities.get(&id) else {
                continue;
            };
            if stage.entities.insert(id, entity.clone()).is_some() {
                continue;
            }
            for tag in ["TAG_SCRIPT_DATA_ENT_1", "TAG_SCRIPT_DATA_ENT_2"] {
                ids.extend(entity.tags.get(tag).and_then(|id| id.parse::<u32>().ok()));
            }
            if let Some(enchantments) = self.attached_children.get(&id) {
                ids.extend(enchantments);
                stage.attached_children.insert(id, enchantments.clone());
            }
        }
        let mut put = |id: u32, zone: &str, position: usize| {
            stage.tag(id, "CONTROLLER", &seat.to_string(), false, "");
            stage.tag(id, "ZONE", zone, false, "");
            stage.tag(id, "ZONE_POSITION", &position.to_string(), false, "");
        };
        put(copy.hero, "PLAY", 0);
        for &id in &copy.others {
            let Some(entity) = self.entities.get(&id) else {
                continue;
            };
            let is_secret = entity.card.as_deref() == Some("BG_OldGod")
                || entity
                    .tags
                    .get("SECRET")
                    .is_some_and(|value| &**value == "1");
            match Self::entity_card_type(entity) {
                None | Some("ENCHANTMENT") => {}
                Some("SPELL") if is_secret => put(id, "SECRET", 0),
                Some("MINION" | "SPELL" | "BATTLEGROUND_SPELL") => put(id, "HAND", 0),
                Some(_) => put(id, "PLAY", 0),
            }
        }
        let minions = copy.board.iter().filter(|id| is(id, "MINION"));
        for (index, &id) in minions.enumerate() {
            put(id, "PLAY", index + 1);
        }
        stage.boards_in_play()
    }
}

fn heroes(combat: &Combat) -> Option<[u32; 2]> {
    let snapshot = combat.snapshot.as_ref()?;
    Some([
        snapshot.friendly.hero.as_ref()?.entity_id,
        snapshot.opposing.hero.as_ref()?.entity_id,
    ])
}

/// The Combat with only the board on `side`, before its Start of Combat.
fn alone(mut combat: Combat, side: CombatSide) -> Combat {
    let snapshot = Arc::make_mut(combat.snapshot.get_or_insert_default());
    let (fighter, enemy, enemy_board, enemy_snapshot) = match side {
        CombatSide::Friendly => (
            &mut combat.setup.friendly,
            &mut combat.setup.opposing,
            &mut combat.opposing,
            &mut snapshot.opposing,
        ),
        CombatSide::Opposing => (
            &mut combat.setup.opposing,
            &mut combat.setup.friendly,
            &mut combat.friendly,
            &mut snapshot.friendly,
        ),
    };
    // The simulator wants a Tier and some Health on both sides. The team's Health is read from the Front board's hero.
    fighter.effective_health.get_or_insert(1);
    *enemy = Fighter {
        tavern_tier: Some(1),
        effective_health: Some(1),
        ..Fighter::default()
    };
    enemy_board.clear();
    *enemy_snapshot = SideSnapshot::default();
    before_start_of_combat(combat)
}

/// The copies of a hand tell its cards. What is left unknown came during the Combat, such as Grave Narrator's gifts.
// shortcut: they are left out. It matters only to an effect that would choose one of them without having done so in the log, which shows
// what is summoned from a hand. Draw random minions for them, when these odds prove off.
fn forget_unknown_cards_in_hand(combat: &mut Combat) {
    let start = combat.start.as_mut().map(Arc::make_mut);
    let snapshots = [combat.snapshot.as_mut(), start.and_then(|start| start.snapshot.as_mut())];
    for snapshot in snapshots.into_iter().flatten() {
        let snapshot = Arc::make_mut(snapshot);
        for side in [&mut snapshot.friendly, &mut snapshot.opposing] {
            side.hand.retain(|card| card.card_id.is_some());
        }
    }
}

fn before_start_of_combat(mut combat: Combat) -> Combat {
    combat.start = Some(Arc::new(CombatStart {
        clock: combat.clock.clone(),
        friendly: combat.friendly.clone(),
        opposing: combat.opposing.clone(),
        setup: combat.setup,
        snapshot: combat.snapshot.clone(),
    }));
    combat
}
