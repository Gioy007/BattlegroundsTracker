//! BattlegroundsTracker: fights a Duos Combat between four whole boards, each with everything a Solo board has.
//! Unlike cinder's `DuoCombat`, it follows the rules measured on real logs (the repo's docs/power-log.md).

use super::*;

/// What boards refer to by index: spawns, templates, granted Deathrattles and Golden units.
pub(super) type Tables = (
    Vec<Spawn>,
    Vec<UnitTemplate>,
    Vec<GrantedDeathrattleKind>,
    Vec<Unit>,
);

pub(crate) struct DuosFight {
    fronts: Combat,
    /// Its tables and pools hold what the Front boards need too.
    reserves: Combat,
}

impl DuosFight {
    /// The Front boards in the state that `mode` tells, and the Reserve boards before their Start of Combat.
    pub(crate) fn new(fronts: &Scenario, mode: StartMode, reserves: &Scenario) -> Result<Self> {
        let mut fronts = Combat::from_scenario_with_mode(fronts, mode)?;
        let tables = (
            std::mem::take(&mut fronts.spawns),
            std::mem::take(&mut fronts.templates),
            std::mem::take(&mut fronts.granted_drs),
            std::mem::take(&mut fronts.golden_units),
        );
        let mut reserves =
            Combat::from_scenario_with_tables(reserves, StartMode::PreCombat, tables)?;
        for (pool, fronts_pool) in [
            (&mut reserves.undead_pool, &mut fronts.undead_pool),
            (&mut reserves.deathrattle_pool, &mut fronts.deathrattle_pool),
            (&mut reserves.shop_pool, &mut fronts.shop_pool),
            (
                &mut reserves.undead_creation_pool,
                &mut fronts.undead_creation_pool,
            ),
        ] {
            if pool.is_empty() {
                std::mem::swap(pool, fronts_pool);
            }
        }
        Ok(Self { fronts, reserves })
    }

    /// The damage the opponents take, negative when we do and 0 for a tie; none when the fight never ends.
    pub(crate) fn run(
        &self,
        random: &mut TrialRandom,
        mut first_attacker: Option<usize>,
    ) -> Option<i16> {
        let teams = [&self.fronts, &self.reserves];
        // By turn on the field, then by side.
        let mut boards = teams.map(|team| team.boards);
        let mut on_field = [0, 0];
        loop {
            let team = [0, 1].map(|side| teams[on_field[side]]);
            let mut pair = [0, 1].map(|side| boards[on_field[side]][side]);
            let pools = CombatPools {
                static_effects: [&team[0].static_effects[0], &team[1].static_effects[1]],
                teammate_minions: [&team[0].teammate_minions[0], &team[1].teammate_minions[1]],
                starting_boards: [0, 1].map(|side| {
                    let board = &team[side].boards[side];
                    &board.slots[..board.len()]
                }),
                ..self.reserves.pools()
            };
            if matches!(
                fight(&mut pair, random, first_attacker.take(), pools)?,
                FightResult::Stalled
            ) {
                return None;
            }
            let mut reserve_enters = false;
            for side in [0, 1] {
                // The survivors go on as they are, in their attack order, without another Start of Combat.
                pair[side].start_mode_is_snapshot = true;
                boards[on_field[side]][side] = pair[side];
                if pair[side].len() == 0 && on_field[side] == 0 {
                    on_field[side] = 1;
                    reserve_enters = true;
                }
            }
            if !reserve_enters {
                return Some(self.damage(&boards, on_field));
            }
        }
    }

    /// The damage of the last hero strike, by the hero whose board is left.
    fn damage(&self, boards: &[[Board; 2]; 2], on_field: [usize; 2]) -> i16 {
        let Some(side) = [0, 1]
            .into_iter()
            .find(|&side| boards[on_field[side]][side].len() > 0)
        else {
            return 0;
        };
        let board = &boards[on_field[side]][side];
        let mut minions = board.minion_damage();
        if on_field[side] == 0 {
            // The Reserve board never entered: its leftmost minions fill the free slots.
            let mut reserve = boards[1][side];
            reserve.len = reserve.len.min((MAX_BOARD_SIZE - board.len()) as u8);
            minions += reserve.minion_damage();
        }
        signed_damage(i16::from(board.tier) + minions, side, self.fronts.cap)
    }
}
