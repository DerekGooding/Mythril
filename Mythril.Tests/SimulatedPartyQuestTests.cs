using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

/// <summary>Small games in which the simulated player has to bring three heroes together, and could get stuck.</summary>
[TestClass]
public class SimulatedPartyQuestTests
{
    private static readonly string[] _stats = ["Strength", "Magic", "Speed"];
    private static readonly Item _gold = new("Gold", "", ItemType.Currency);
    private static readonly Item[] _spells = [.. _stats.Select(s => new Item($"{s} spell", "", ItemType.Spell))];

    /// <summary>One spell for each stat, and one cadence that raises it, or every stat. The Strength cadence also gives its hero a second task slot.</summary>
    private static GameContent Build(Dictionary<string, QuestDetail> quests, Dictionary<string, string> after, string away, bool cadencesRaiseAll = false)
    {
        var content = new GameContent();
        var all = quests.Keys.ToDictionary(name => name, name => new Quest(name, ""));
        var cadences = _stats.Select(stat => new Cadence($"{stat} cadence", "",
        [
            .. _stats.Where(s => s == stat || cadencesRaiseAll).Select(s => new CadenceUnlock($"{stat} cadence", new CadenceAbility(JunctionManager.GetJunctionAbilityName(s), ""), [], "Strength")),
            .. stat == "Strength" ? [new CadenceUnlock("Strength cadence", new CadenceAbility("Slots", "") { Effects = [new(EffectType.Logistics, 1)] }, [], "Strength")] : Array.Empty<CadenceUnlock>()
        ])).ToArray();
        content.Items.Load([_gold, .. _spells]);
        content.Stats.Load([.. _stats.Select(s => new Stat(s, ""))]);
        content.Abilities.Load([.. cadences.SelectMany(c => c.Abilities).Select(a => a.Ability).DistinctBy(a => a.Name)]);
        content.Cadences.Load(cadences);
        content.Quests.Load(all.Values);
        content.QuestDetails.Load(quests.ToDictionary(q => all[q.Key], q => q.Value));
        content.QuestUnlocks.Load(after.ToDictionary(a => all[a.Key], a => new[] { all[a.Value] }));
        content.Locations.Load([new Location("Home", [.. all.Values.Where(q => q.Name != away)]), new Location("Away", [all[away]])]);
        content.StatAugments.Load(_spells.Zip(content.Stats.All).ToDictionary(s => s.First, s => new[] { new StatAugment(s.Second, 100) }));
        return content;
    }

    private static QuestDetail Work(int seconds, int gold = 0, int strength = 0) =>
        new(seconds, gold < 0 ? [new(_gold, -gold)] : [], gold > 0 ? [new(_gold, gold)] : [], QuestType.Single, "Strength",
            strength > 0 ? new() { ["Strength"] = strength } : null);

    private static QuestDetail Party(int each, int gold = 0) =>
        new(10, gold > 0 ? [new(_gold, gold)] : [], [], QuestType.Single, "Strength", _stats.ToDictionary(s => s, _ => each), IsParty: true);

    private static void AssertFinishes(GameContent content)
    {
        void Prepare(ResourceManager game)
        {
            foreach (var cadence in content.Cadences.All)
            {
                game.UnlockCadence(cadence);
                foreach (var ability in cadence.Abilities) game.UnlockAbility(cadence.Name, ability.Name);
            }
            foreach (var spell in _spells) game.Inventory.Add(spell, 15);
        }
        var simulator = new PartySimulator(content) { EndQuest = "End", TimeLimitSeconds = 3600 };
        Prepare(simulator.Game);
        var run = simulator.Run();

        Assert.IsNotNull(run.EndSeconds, $"Never finished: {string.Join(", ", run.Unfinished)}");
        Assert.Contains("End", GameReplay.Play(content, run, game => Prepare(game.Resources)).CompletedQuests);
    }

    // The heroes have one cadence each, so one of them has to borrow another before anybody has both stats.
    [TestMethod]
    public void Hero_BorrowsACadence_ForAQuestThatNeedsTwoStats() => AssertFinishes(Build(
        new() { ["Guard"] = Work(5), ["End"] = Work(10) with { RequiredStats = new() { ["Strength"] = 25, ["Magic"] = 25 } } },
        new() { ["End"] = "Guard" }, away: "End"));

    [TestMethod]
    public void Heroes_ShareTheirEquipment_BeforeTheyGather() => AssertFinishes(Build(
        new() { ["Guard"] = Work(100, strength: 25), ["Boss"] = Party(25), ["End"] = Work(5) },
        new() { ["End"] = "Boss" }, away: "Boss"));

    // Each hero could raise every stat, so they have to divide them.
    [TestMethod]
    public void Heroes_WhoCanRaiseEverything_DivideTheStats() => AssertFinishes(Build(
        new() { ["Guard"] = Work(100, strength: 25), ["Boss"] = Party(25), ["End"] = Work(5) },
        new() { ["End"] = "Boss" }, away: "Boss", cadencesRaiseAll: true));

    // There is only this much gold. While the heroes walk to the boss, a free slot could spend it on something else.
    [TestMethod]
    public void GoldForAParty_IsNotSpent_WhileTheHeroesWalkThere() => AssertFinishes(Build(
        new() { ["Fund"] = Work(5, gold: 50), ["Stoke"] = Work(3), ["Spend"] = Work(5, gold: -50), ["Boss"] = Party(10, gold: 50), ["End"] = Work(5) },
        new() { ["Stoke"] = "Fund", ["Boss"] = "Fund", ["Spend"] = "Stoke", ["End"] = "Boss" }, away: "Boss"));
}
