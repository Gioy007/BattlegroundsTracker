//! BattlegroundsTracker: estimates a Duos Combat from its four boards.

use super::*;
use crate::fight::DuosFight;
use bg_state_engine::duos::DuosBoards;

pub struct DuosEstimate {
    pub simulation: Simulation,
    /// What the simulator leaves out of the Front boards, of our Reserve board and of the opponents'.
    pub unsupported_effects: [Vec<UnsupportedEffect>; 3],
}

pub fn estimate_duos_boards(
    boards: &DuosBoards,
    cards: &[Card],
    settings: Settings,
) -> Result<DuosEstimate> {
    let (fronts, mode) = if boards.fronts_as_entered {
        let fronts = build_start_scenario(&boards.fronts, None, cards)?;
        (fronts, StartMode::PreCombat)
    } else {
        let fronts = build_snapshot_scenario(&boards.fronts, None, cards)?;
        (fronts, StartMode::FirstAttackSnapshot)
    };
    let [ours, theirs] = &boards.reserves;
    let ours = build_start_scenario(ours, None, cards)?;
    let theirs = build_start_scenario(theirs, None, cards)?;
    let first_attacker = fronts.first_attacker;
    let unsupported_effects = [
        fronts.unsupported_effects,
        ours.unsupported_effects,
        theirs.unsupported_effects,
    ];
    let mut fronts = fronts.scenario;
    let mut reserves = Scenario {
        friendly: ours.scenario.friendly,
        opponent: theirs.scenario.opponent,
        damage_cap: fronts.damage_cap,
    };
    for (front, reserve) in [
        (&mut fronts.friendly, &mut reserves.friendly),
        (&mut fronts.opponent, &mut reserves.opponent),
    ] {
        front.teammate_minions = reserve.minions.clone();
        reserve.teammate_minions = front.minions.clone();
    }
    let fight = DuosFight::new(&fronts, mode, &reserves)?;
    let simulation = crate::run_trials(
        fronts.friendly.hero_health,
        fronts.opponent.hero_health,
        [
            fronts.friendly.effects.prevents_lethal,
            fronts.opponent.effects.prevents_lethal,
        ],
        settings,
        |random| (fight.run(random, first_attacker), None, [false; 2]),
    )?;
    Ok(DuosEstimate {
        simulation,
        unsupported_effects,
    })
}
