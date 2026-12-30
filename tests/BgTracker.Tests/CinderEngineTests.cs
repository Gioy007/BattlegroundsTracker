using System.Text;
using BgTracker;
using static CombatOddsLog;

public class CinderEngineTests
{
    [Fact]
    public void APanicInTheBridgeReachesCSharpAsAnError()
    {
        var engine = new CinderEngine(File.ReadAllBytes("cards.json"));
        engine.Dispose();

        // The bridge panics on the freed engine's null handle and must turn that into an error, not a crash.
        var error = Assert.Throws<InvalidOperationException>(() => engine.Feed("a line"));
        Assert.Contains("panic: engine is null", error.Message);
    }

    [Fact]
    public async Task ABoardAgainstAnEmptyBoardWinsForCertain()
    {
        // With nothing in the way, our hero (83) attacks at once.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1, Minion(21, ours: true, "BG27_000", attack: 2, health: 2)), FirstAttack(attacker: 83));

        Assert.Equal(new CombatOdds.Odds(Win: 100, Tie: 0, Loss: 0, KnocksOut: 0, KnockedOut: 0, Simulations: 1), odds);
    }

    [Fact]
    public async Task AKnownCombatGivesItsExactOdds()
    {
        // Our 4/4 attacks first. If it hits the 4/1, both die and the 1/1 wins the Combat: 5 damage (their Tier 2 + its Tier 3)
        // knocks us out at 5 Health. If it hits the 1/1, that dies, then the 4/1 attacks and both die: a tie.
        // Worked by hand, that is 50% and 50%; with its fixed seed the engine always gets these numbers.
        var odds = await OddsOf(health: 5, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 4, health: 4),
            Minion(31, ours: false, "BG27_000", attack: 4, health: 1, position: 1),
            Minion(32, ours: false, "BG27_000", attack: 1, health: 1, position: 2)), FirstAttack());

        Assert.Equal(new CombatOdds.Odds(Win: 0, Tie: 49.47, Loss: 50.53, KnocksOut: 0, KnockedOut: 50.53, Simulations: 10_000, LeastLoss: 5, WorstLoss: 5), odds);
    }

    [Fact]
    public async Task ALossGoesFromTheLeastToTheMostDamage()
    {
        // Our 1/1 hits one of their two minions and dies, and only the 4/1 dies with it: the 9/9 survives alone, or both do.
        // That is their Tier 2 and one minion of Tier 3, or two.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 1, health: 1),
            Minion(31, ours: false, "BG27_000", attack: 4, health: 1, position: 1),
            Minion(32, ours: false, "BG27_000", attack: 9, health: 9, position: 2)), FirstAttack());

        var known = Assert.IsType<CombatOdds.Odds>(odds);
        Assert.Equal((100, 5, 8), (known.Loss, known.LeastLoss, known.WorstLoss));
    }

    [Theory]
    [InlineData(0, 11)] // their Tier 2, and three minions of Tier 3
    [InlineData(5, 5)]
    public async Task TheWorstLossKeepsToTheGamesCapOnDamage(int cap, int damage)
    {
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 1, health: 1),
            Minion(31, ours: false, "BG27_000", attack: 9, health: 9, position: 1),
            Minion(32, ours: false, "BG27_000", attack: 9, health: 9, position: 2),
            Minion(33, ours: false, "BG27_000", attack: 9, health: 9, position: 3), DamageCap(cap)), FirstAttack());

        Assert.Equal(damage, Assert.IsType<CombatOdds.Odds>(odds).WorstLoss);
    }

    [Fact]
    public async Task AMinionThatAttacksAtOnceOpensTheCombat()
    {
        // The opponent's Lock and Load fires the 1/1 at our 4/4 and it dies, then the 4/1 trades with our 4/3: a tie.
        // If the 4/1 attacked first, as the leftmost of the larger board does, the 1/1 would survive and win.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 4, health: 4),
            Minion(31, ours: false, "BG27_000", attack: 4, health: 1, position: 1),
            Minion(32, ours: false, "BG27_000", attack: 1, health: 1, position: 2), """
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=41 CardID=BG22_HERO_000p_Alt
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO_POWER
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=TAG_SCRIPT_DATA_NUM_1 value=1
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
            D 22:18:46.5 GameState.DebugPrintPower() - BLOCK_START BlockType=TRIGGER Entity=41 EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1 TriggerKeyword=TAG_NOT_SET
            """), FirstAttack(attacker: 32), "D 22:18:46.5 GameState.DebugPrintPower() - BLOCK_END");

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Tie);
    }

    [Fact]
    public async Task TentacularDoesntSummonAnotherTentacle()
    {
        // Our 2/2 Tentacle falls to the 4/4 and leaves it with 2 Health, which a second one would take.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG23_HERO_201pt", attack: 2, health: 2),
            "D 22:18:46.2 GameState.DebugPrintPower() -         tag=CREATOR value=41",
            Minion(31, ours: false, "BG27_000", attack: 4, health: 4), """
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=41 CardID=BG23_HERO_201p
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=3
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=HERO_POWER
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=TAG_SCRIPT_DATA_NUM_1 value=2
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
            """), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Loss);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task APrototypeBuilderOnAFullBoardSummonsOnceThereIsSpace(bool hasSummoned)
    {
        // Each of our minions deals its Attack once and dies: 8 in all, just what the 100/8 can take, so a tie.
        // The first 1/1 to die makes room for the Builder's Ancestral Automaton, a 3/4, and with it we win.
        // When the seventh minion is already that Automaton, there isn't another.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            [.. Enumerable.Range(1, 5).Select(position => Minion(20 + position, ours: true, "BG27_000", attack: 1, health: 1, position)),
            Minion(26, ours: true, "BG37_018", attack: 2, health: 6, position: 6),
            Minion(27, ours: true, "BG27_000", attack: 1, health: 1, position: 7),
            .. hasSummoned ? ["D 22:18:46.2 GameState.DebugPrintPower() -         tag=CREATOR value=26"] : Array.Empty<string>(),
            Minion(31, ours: false, "BG27_000", attack: 100, health: 8)]), FirstAttack());

        var known = Assert.IsType<CombatOdds.Odds>(odds);
        Assert.Equal(hasSummoned ? (0, 100) : (100, 0), (known.Win, known.Tie));
    }

    [Fact]
    public async Task AMinionInHandMarkedUnplayableIsNotSummoned()
    {
        // The Shredder leaves the 10/7 at 5 Health and summons the 6/3 from our hand with Divine Shield, which wins.
        // The 4/4 has more Health, but is marked; summoned instead, it would trade: a tie.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG21_HERO_030t", attack: 2, health: 1),
            "D 22:18:46.2 GameState.DebugPrintPower() -         tag=DEATHRATTLE value=1",
            Minion(22, ours: true, "BG27_000", attack: 4, health: 4).Replace("value=PLAY", "value=HAND"),
            "D 22:18:46.2 GameState.DebugPrintPower() -         tag=LITERALLY_UNPLAYABLE value=1",
            Minion(23, ours: true, "BG27_000", attack: 6, health: 3, position: 2).Replace("value=PLAY", "value=HAND"),
            Minion(31, ours: false, "BG27_000", attack: 10, health: 7)), FirstAttack());

        var known = Assert.IsType<CombatOdds.Odds>(odds);
        Assert.Equal((100, 0), (known.Win, known.Tie));
    }

    [Fact]
    public async Task TheMarkAMinionGetsWhenItIsSummonedFromTheHandDoesntRuleItOut()
    {
        // Our 10/7 meets the Shredder and the 6/3 of the test above. The opponent's hand is hidden, and the log shows the 6/3 only once the Shredder summons it.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 10, health: 7),
            Minion(31, ours: false, "BG21_HERO_030t", attack: 2, health: 1),
            "D 22:18:46.2 GameState.DebugPrintPower() -         tag=DEATHRATTLE value=1", """
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=32 CardID=
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=HAND
            """), FirstAttack(), """
            D 22:18:46.5 GameState.DebugPrintPower() - BLOCK_START BlockType=TRIGGER Entity=31 EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1 TriggerKeyword=DEATHRATTLE
            D 22:18:46.5 GameState.DebugPrintPower() -     SHOW_ENTITY - Updating Entity=32 CardID=BG27_000
            D 22:18:46.5 GameState.DebugPrintPower() -         tag=CARDTYPE value=MINION
            D 22:18:46.5 GameState.DebugPrintPower() -         tag=ATK value=6
            D 22:18:46.5 GameState.DebugPrintPower() -         tag=HEALTH value=3
            D 22:18:46.5 GameState.DebugPrintPower() -         tag=ZONE value=HAND
            D 22:18:46.5 GameState.DebugPrintPower() -         tag=LITERALLY_UNPLAYABLE value=1
            D 22:18:46.5 GameState.DebugPrintPower() - BLOCK_END
            """);

        var known = Assert.IsType<CombatOdds.Odds>(odds);
        Assert.Equal((0, 0), (known.Win, known.Tie));
    }

    [Fact]
    public async Task HydraliskGainsItsPlayersTierInAttackBeforeItStrikes()
    {
        // On Tier 2 our 2/2 strikes as a 4/2 and kills the 1/4. With 2 Attack it would need a second strike, and tie.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG31_HERO_811t4", attack: 2, health: 2),
            Minion(31, ours: false, "BG27_000", attack: 1, health: 4)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Win);
    }

    [Fact]
    public async Task ColossusHitsOnlyItsTargetsNeighborsForTheDamageInTheLog()
    {
        // Our 1/2 attacks the Taunt in the middle, and its 9 damage kills the 1/9 on each side. The 1/2 Taunt has 1 Health left, and they trade: a tie.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG31_HERO_802pt", attack: 1, health: 2),
            "D 22:18:46.2 GameState.DebugPrintPower() -         tag=TAG_SCRIPT_DATA_NUM_2 value=9",
            Minion(31, ours: false, "BG27_000", attack: 1, health: 9, position: 1),
            Minion(32, ours: false, "BG27_000", attack: 1, health: 2, position: 2),
            "D 22:18:46.2 GameState.DebugPrintPower() -         tag=TAUNT value=1",
            Minion(33, ours: false, "BG27_000", attack: 1, health: 9, position: 3)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Tie);
    }

    [Fact]
    public async Task VoidRayGivesAttackToTheFriendlyMinionThatAttacks()
    {
        // Our 1/2 strikes as a 6/2 and kills the 1/6.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 1, health: 2, position: 1),
            Minion(22, ours: true, "BG31_HERO_802pt5", attack: 1, health: 1, position: 2),
            Minion(31, ours: false, "BG27_000", attack: 1, health: 6)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Win);
    }

    [Fact]
    public async Task AVoidRayThatAttacksGetsItsAttackTwice()
    {
        // As in the real log: as the attacker and as itself. Our 2/1 strikes as a 12/1 and trades with the 1/12.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG31_HERO_802pt5", attack: 2, health: 1),
            Minion(31, ours: false, "BG27_000", attack: 1, health: 12)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Tie);
    }

    [Fact]
    public async Task MutaliskGainsAttackWhenAFriendlyMinionKills()
    {
        // Our 5/1 trades with the Taunt, so the 2/2 Mutalisk meets the 1/5 as a 5/2 and wins. As a 2/2 it would lose.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 5, health: 1, position: 1),
            Minion(22, ours: true, "BG31_HERO_811t6", attack: 2, health: 2, position: 2),
            Minion(31, ours: false, "BG27_000", attack: 1, health: 1, position: 1),
            "D 22:18:46.2 GameState.DebugPrintPower() -         tag=TAUNT value=1",
            Minion(32, ours: false, "BG27_000", attack: 1, health: 5, position: 2)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Win);
    }

    [Fact]
    public async Task JellyBellyGrowsWhenAFriendlyMinionIsReborn()
    {
        // The 100/7 kills whatever it meets, and takes 1 from our 1/1, 2 from it Reborn, and 4 from Jelly Belly: a tie.
        // Without its +2 Attack we would lose.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 1, health: 1, position: 1),
            "D 22:18:46.2 GameState.DebugPrintPower() -         tag=REBORN value=1",
            Minion(22, ours: true, "BG25_005", attack: 2, health: 3, position: 2),
            Minion(31, ours: false, "BG27_000", attack: 100, health: 7)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Tie);
    }

    [Fact]
    public async Task AdvancedBallisticsGivesTheOtherMinionsItsAmountOfAttack()
    {
        // The 100/7 takes 1 from the Battlecruiser, then 6 from the 1/1 it gave +5 Attack to: a tie. Without it we would lose.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG31_HERO_801pt", attack: 1, health: 1, position: 1),
            Enchantment(23, on: 21, ours: true, "BG31_HERO_801ptde", amount: 5),
            Minion(22, ours: true, "BG27_000", attack: 1, health: 1, position: 2),
            Minion(31, ours: false, "BG27_000", attack: 100, health: 7)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Tie);
    }

    [Fact]
    public async Task CaduceusReactorGivesTheLeftmostMinionItsAmount()
    {
        // The 6/7 takes 1 from the Battlecruiser and 1 from the Taunt, then trades with the leftmost 1/1, now a 6/6: a tie.
        // If the Taunt had got the +5/+5 instead, it would have killed the 6/7 and left us the 1/1; without it we would lose.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG31_HERO_801pt", attack: 1, health: 1, position: 1),
            "D 22:18:46.2 GameState.DebugPrintPower() -         tag=DEATHRATTLE value=1",
            Enchantment(24, on: 21, ours: true, "BG31_HERO_801ptee", amount: 5),
            Minion(22, ours: true, "BG27_000", attack: 1, health: 1, position: 2),
            Minion(23, ours: true, "BG27_000", attack: 1, health: 1, position: 3),
            "D 22:18:46.2 GameState.DebugPrintPower() -         tag=TAUNT value=1",
            Minion(31, ours: false, "BG27_000", attack: 6, health: 7)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Tie);
    }

    [Theory]
    [InlineData(61, 100.0)]
    [InlineData(62, null)] // one Health left, and the Carrier has no Attack: nobody wins
    public async Task ACarrierSummonsAnInterceptorOfItsLoggedSizeAndMakesTheNextOneBigger(int health, double? win)
    {
        // Whatever fights the opponent's minion hits it once and dies: four 1/1 (4), the 2/1 each comes back as (8), and
        // the Interceptors of the fourth and the eighth death, a 21/21 and a 28/28 (49). Together that is 61.
        string[] taunts = [.. Enumerable.Range(1, 4).SelectMany(position => new[] { Minion(20 + position, ours: true, "BG27_000", attack: 1, health: 1, position), Tag("TAUNT"), Tag("REBORN") })];

        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            [.. taunts, Minion(25, ours: true, "BG31_HERO_802pt1", attack: 0, health: 1, position: 5), Tag("AVENGE"), Tag("STEALTH"), Tag("TAG_SCRIPT_DATA_NUM_2", 21),
            Minion(31, ours: false, "BG27_000", attack: 100, health)]), FirstAttack());

        Assert.Equal(win, (odds as CombatOdds.Odds)?.Win);
    }

    [Fact]
    public async Task BanelingDealsItsAttackToAnEnemyAsItDies()
    {
        // The 1/6 takes 3 from the attack and 3 from the Deathrattle: a tie. Without the Deathrattle we would lose.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG31_HERO_811t5", attack: 3, health: 1), Tag("DEATHRATTLE"),
            Minion(31, ours: false, "BG27_000", attack: 1, health: 6)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Tie);
    }

    [Fact]
    public async Task LurkerGrowsWithEachFriendlyDeath()
    {
        // Our 1/1 leaves the 2/4 at 3 Health and dies, so the 2/2 Lurker meets it as a 3/3 and wins. As a 2/2 it would lose.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 1, health: 1, position: 1), Tag("TAUNT"),
            Minion(22, ours: true, "BG31_HERO_811t7", attack: 2, health: 2, position: 2), Tag("AVENGE"),
            Minion(31, ours: false, "BG27_000", attack: 2, health: 4)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Win);
    }

    [Fact]
    public async Task UltraliskAlsoDamagesTheMinionsBesideItsTarget()
    {
        // One attack kills both 4/4 and the 4/4 Ultralisk with them: a tie. If it hit only one, we would lose.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG31_HERO_811t10", attack: 4, health: 4),
            Minion(31, ours: false, "BG27_000", attack: 4, health: 4, position: 1),
            Minion(32, ours: false, "BG27_000", attack: 4, health: 4, position: 2)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Tie);
    }

    [Fact]
    public async Task TimewarpedArmGivesAttackToAMinionBeforeItIsHit()
    {
        // The 100/9 attacks one of our two 1/1, which hits back as a 9/1: both die, and the other wins.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG34_Giant_027", attack: 1, health: 1, position: 1),
            Minion(22, ours: true, "BG27_000", attack: 1, health: 1, position: 2),
            Minion(31, ours: false, "BG27_000", attack: 100, health: 9)), FirstAttack(attacker: 31));

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Win);
    }

    [Theory]
    [InlineData(1, 15)] // the summoned 11/11 comes back as a 2/1
    [InlineData(0, 13)] // the Embalmer has already given its Reborn this turn
    public async Task TimewarpedScourfinSummonsFromHandAndTimewarpedEmbalmerGivesReborn(int left, int health)
    {
        // Whatever fights the opponent's minion hits it once and dies: the Scourfin (1), the 1/1 from our hand with +10/+10
        // (11), and the Embalmer (1). With exactly that much Health, it is a tie.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG34_Giant_017", attack: 1, health: 1, position: 1), Tag("DEATHRATTLE"),
            Minion(22, ours: true, "BG34_Giant_332", attack: 1, health: 1, position: 2), Tag("TAG_SCRIPT_DATA_NUM_1", left),
            Minion(23, ours: true, "BG27_000", attack: 1, health: 1).Replace("value=PLAY", "value=HAND"),
            Minion(31, ours: false, "BG27_000", attack: 100, health)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Tie);
    }

    [Theory]
    [InlineData("BG34_Giant_104", 5, 7)] // the other Quilboar gets its Blood Gems, +5 Attack: 1 + 6
    [InlineData("BG34_Giant_202", 0, 7)] // gains +5/+4 as the Deathrattle triggers: 1 + 6
    [InlineData("BG34_Giant_609", 0, 6)] // gives our minions +4/+3 as the Deathrattle triggers: 1 + 5
    public async Task WhatADeathrattleOfTimewarpedBristlerDoesForTheMinionBesideIt(string beside, int bloodGems, int health)
    {
        // The opponent's minion takes 1 from the Bristler, then what the one beside it has become: a tie with exactly that much Health.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG34_Giant_104", attack: 1, health: 1, position: 1), Tag("DEATHRATTLE"), Tag("TAUNT"),
            Enchantment(23, on: 21, ours: true, "BG20_GEMe", bloodGems),
            Minion(22, ours: true, beside, attack: 1, health: 1, position: 2),
            Minion(31, ours: false, "BG27_000", attack: 100, health)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Tie);
    }

    [Theory]
    [InlineData(1, 7)] // it attacks first and dies, so nothing comes from the hand: seven 1/1
    [InlineData(7, 18)] // another minion dies first: the 11/1 Murloc joins them
    public async Task DiremuckForagerSummonsFromHandOnlyWhileItLives(int position, int health)
    {
        // Whatever fights the opponent's minion hits it once and dies. With exactly that much Health, it is a tie.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            [.. Enumerable.Range(1, 7).Select(i => Minion(20 + i, ours: true, i == position ? "BG27_556" : "BG27_000", attack: 1, health: 1, position: i)),
            Minion(28, ours: true, "BG32_330", attack: 11, health: 1).Replace("value=PLAY", "value=HAND"),
            Minion(31, ours: false, "BG27_000", attack: 100, health)]), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Tie);
    }

    [Fact]
    public async Task ABattlecruiserWithUltraCapacitorComesBackAsItWas()
    {
        // It deals its 10 twice: a tie. Reborn as a 2/1 it would lose. Missile Pod did its part at the Start of Combat.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG31_HERO_801pt", attack: 10, health: 5), Tag("REBORN"),
            Enchantment(23, on: 21, ours: true, "BG31_HERO_801ptje"),
            Enchantment(24, on: 21, ours: true, "BG31_HERO_801ptie"),
            Minion(31, ours: false, "BG27_000", attack: 100, health: 20)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Tie);
    }

    [Fact]
    public async Task CardsThatOnlyActInTheTavernDontRuleTheOddsOut()
    {
        // Minions are consumed only in the Tavern, and Ruthless Pursuer only makes a card in hand cheaper.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG34_Giant_311", attack: 4, health: 4),
            Minion(22, ours: true, "BG27_000", attack: 1, health: 1).Replace("value=PLAY", "value=HAND"),
            Enchantment(23, on: 22, ours: true, "BG37_230e"),
            Minion(31, ours: false, "BG27_000", attack: 1, health: 1)), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(odds).Win);
    }

    // Our 4/4 against a 1/1.
    static readonly string[] Boards = [Minion(21, ours: true, "BG27_000", attack: 4, health: 4), Minion(31, ours: false, "BG27_000", attack: 1, health: 1)];

    [Fact]
    public async Task AHiddenSecretOfTheOpponentChangesTheOdds()
    {
        // Our 4/4 attacks the 1/1, which dies: we win. With the secret Pack Tactics, the attack first summons a 3/3 copy of
        // the 1/1, which then attacks our 4/3 and dies with it: a tie.
        var without = await OddsOf(health: 30, CombatStart(turn: 1, Boards), FirstAttack());
        var with = await OddsOf(health: 30, CombatStart(turn: 1, [.. Boards, HiddenSecret(41, "TB_Bacon_Secrets_15")]), FirstAttack());

        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(without).Win);
        Assert.Equal(100, Assert.IsType<CombatOdds.Odds>(with).Tie);
    }

    [Theory]
    [InlineData("tag=TECH_LEVEL value=4")]
    [InlineData("tag=COST value=3")] // the log doesn't give its Tier either
    public async Task ACardMissingFromTheCardDataMakesTheOddsUnsupportedAndIsNamed(string tag)
    {
        // Patch day: BG99_001 isn't in the card data, so its card ID is the only name there is. BG19_010 isn't either, but cinder knows it.
        var odds = await OddsOf(health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 4, health: 4),
            Minion(31, ours: false, "BG99_001", attack: 4, health: 1, position: 1),
            $"D 22:18:46.2 GameState.DebugPrintPower() -         {tag}",
            Minion(32, ours: false, "BG19_010", attack: 2, health: 2, position: 2),
            $"D 22:18:46.2 GameState.DebugPrintPower() -         {tag}"), FirstAttack());

        Assert.Equal(["BG99_001", "Sewer Rat"], Assert.IsType<CombatOdds.Unsupported>(odds).Cards);
    }

    [Fact]
    public async Task ACardNewerThanTheEngineIsNamedFromTheCardData()
    {
        // A trinket of ours that cinder's own table of cards doesn't have yet, after a patch.
        var cards = CardsWith("""{"dbfId":999001,"id":"BG99_MagicItem_001","name":"New Trinket","set":"BATTLEGROUNDS","type":"BATTLEGROUND_TRINKET"}""");

        var odds = await OddsOf(cards, health: 30, CombatStart(turn: 1, Minion(21, ours: true, "BG27_000", attack: 2, health: 2), """
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=41 CardID=BG99_MagicItem_001
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=3
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=BATTLEGROUND_TRINKET
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
            """), FirstAttack(attacker: 83));

        Assert.Equal(["New Trinket"], Assert.IsType<CombatOdds.Unsupported>(odds).Cards);
    }

    [Theory]
    [InlineData("BG27_000", "Iron Groundskeeper")]
    [InlineData("BG99_002", "New Minion")] // newer than the engine
    public async Task AnUnnamedEnchantmentIsBlamedOnTheMinionThatCarriesIt(string minion, string name)
    {
        // The card data doesn't have the enchantment, so its card ID is all there is to call it by.
        var cards = CardsWith("""{"attack":1,"cost":0,"dbfId":999004,"health":1,"id":"BG99_002","name":"New Minion","set":"BATTLEGROUNDS","techLevel":1,"type":"MINION"}""");

        var odds = await OddsOf(cards, health: 30, CombatStart(turn: 1,
            Minion(21, ours: true, "BG27_000", attack: 4, health: 4), Minion(31, ours: false, minion, attack: 1, health: 1), """
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=41 CardID=BG99_001e
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=ENCHANTMENT
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ATTACHED value=31
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
            """), FirstAttack());

        Assert.Equal([name], Assert.IsType<CombatOdds.Unsupported>(odds).Cards);
    }

    [Theory]
    [InlineData(true, false, "Mantid Queen")]
    [InlineData(true, true, "Mantid Queen")]
    [InlineData(false, false, "BG99_001e")] // what made it could be a hidden secret
    [InlineData(false, true, "BG99_001e")]
    public async Task AnUnnamedEnchantmentOfOursThatNoMinionCarriesIsBlamedOnTheCardThatMadeIt(bool ours, bool inCardData, string name)
    {
        // As in the real logs: it sits on a Tavern spell that was played before the Combat.
        var controller = ours ? 3 : 11;
        // The card data gives one that players never see an internal name.
        var cards = inCardData ? CardsWith("""{"dbfId":999005,"id":"BG99_001e","mechanics":["ENCHANTMENT_INVISIBLE"],"name":"Mantid Queen ench","set":"BATTLEGROUNDS","type":"ENCHANTMENT"}""")
            : File.ReadAllText("cards.json");

        var odds = await OddsOf(cards, health: 30, CombatStart(turn: 1, [.. Boards, $"""
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=40 CardID=BG28_168
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value={controller}
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=BATTLEGROUND_SPELL
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=GRAVEYARD
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=41 CardID=BG99_001e
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value={controller}
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=ENCHANTMENT
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ATTACHED value=40
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CREATOR_DBID value=86783
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=PLAY
            """]), FirstAttack());

        Assert.Equal([name], Assert.IsType<CombatOdds.Unsupported>(odds).Cards);
    }

    // The card data of a patch that adds a secret and a quest, both newer than the engine.
    static readonly string PatchDayCards = CardsWith("""
        {"dbfId":999002,"id":"BG99_Secret_001","name":"New Secret","set":"BATTLEGROUNDS","type":"SPELL"},
        {"dbfId":999003,"id":"BG99_Quest_001","name":"New Quest","set":"BATTLEGROUNDS","type":"SPELL"}
        """);

    // The secret (41) triggers. GameState logs it seconds before the client shows it.
    const string SecretRevealed = """
        D 22:18:46.4 GameState.DebugPrintPower() - BLOCK_START BlockType=TRIGGER Entity=31 EffectCardId=System.Collections.Generic.List`1[System.String] EffectIndex=0 Target=0 SubOption=-1 TriggerKeyword=0
        D 22:18:46.4 GameState.DebugPrintPower() -     SHOW_ENTITY - Updating Entity=41 CardID=BG99_Secret_001
        D 22:18:46.4 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
        D 22:18:46.4 GameState.DebugPrintPower() -         tag=CARDTYPE value=SPELL
        D 22:18:46.4 GameState.DebugPrintPower() -         tag=SECRET value=1
        D 22:18:46.4 GameState.DebugPrintPower() -     TAG_CHANGE Entity=41 tag=ZONE value=GRAVEYARD
        D 22:18:46.4 GameState.DebugPrintPower() - BLOCK_END
        """;

    [Theory]
    [InlineData("BG99_Secret_001")]
    [InlineData("")] // the log doesn't tell which secret it is
    public async Task AHiddenSecretTheEngineCantModelIsNeverNamed(string secret)
    {
        // The opponent also holds a quest, which the game shows.
        string[] combat = [CombatStart(turn: 1, [.. Boards, HiddenSecret(41, secret), """
            D 22:18:46.2 GameState.DebugPrintPower() -     FULL_ENTITY - Creating ID=42 CardID=BG99_Quest_001
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CONTROLLER value=11
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=CARDTYPE value=SPELL
            D 22:18:46.2 GameState.DebugPrintPower() -         tag=ZONE value=SECRET
            """]), FirstAttack()];

        var hidden = await OddsOf(PatchDayCards, health: 30, combat);
        var revealed = await OddsOf(PatchDayCards, health: 30, [.. combat, SecretRevealed]);

        Assert.Equal(["a secret", "New Quest"], Assert.IsType<CombatOdds.Unsupported>(hidden).Cards);
        Assert.Equal(["a secret", "New Quest"], Assert.IsType<CombatOdds.Unsupported>(revealed).Cards);
    }

    [Fact]
    public async Task ASecretTriggeredBeforeTheFirstAttackIsNotNamedEither()
    {
        var odds = await OddsOf(PatchDayCards, health: 30, CombatStart(turn: 1, [.. Boards, HiddenSecret(41, "BG99_Secret_001")]),
            "D 22:18:46.3 GameState.DebugPrintPower() - TAG_CHANGE Entity=GameEntity tag=STEP value=MAIN_START", SecretRevealed, FirstAttack());

        Assert.Equal(["a secret"], Assert.IsType<CombatOdds.Unsupported>(odds).Cards);
    }

    /// <summary>A tag of the minion before it.</summary>
    static string Tag(string tag, int value = 1) => $"D 22:18:46.2 GameState.DebugPrintPower() -         tag={tag} value={value}";

    /// <summary>The test card data with more cards, given as JSON objects.</summary>
    static string CardsWith(string cards) => $"{File.ReadAllText("cards.json").TrimEnd().TrimEnd(']')},{cards}]";

    /// <summary>The Combat odds of the Combat on turn 1, from the real engine with the test card data.</summary>
    static Task<CombatOdds?> OddsOf(int health, params string[] combat) => OddsOf(File.ReadAllText("cards.json"), health, combat);

    static async Task<CombatOdds?> OddsOf(string cards, int health, params string[] combat)
    {
        var tracker = new Tracker(newOddsEngine: () => new CinderEngine(Encoding.UTF8.GetBytes(cards)));
        await tracker.ReplayWithOdds([Lobby(health: health), .. combat]);
        return tracker.Game!.CombatOdds;
    }
}
