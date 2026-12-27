using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

/// <summary>Small games whose right answer can be worked out by hand, each also replayed in the real game loop.</summary>
[TestClass]
public class PartySimulatorTests
{
    private static readonly Item _gold = new("Gold", "", ItemType.Currency);
    private static readonly Item _ore = new("Ore", "", ItemType.Material);
    private static readonly Item _coal = new("Coal", "", ItemType.Material);
    private static readonly Item _steel = new("Steel", "", ItemType.Material);
    private static readonly Item _fire = new("Fire", "", ItemType.Spell);
    private static readonly Stat _strength = new("Strength", "");
    private static readonly CadenceAbility _smelt = new("Smelt", "");
    private static readonly CadenceAbility _junctionStrength = new("J-Str", "");

    private static readonly CadenceUnlock[] _abilities = [new("Smith", _smelt, [], "Strength"), new("Smith", _junctionStrength, [], "Strength")];

    private sealed record QuestSpec(string Name, int Seconds, ItemQuantity[]? Costs = null, ItemQuantity[]? Rewards = null,
        QuestType Type = QuestType.Single, string? After = null, int Strength = 0, string Place = "Home", bool GivesCadence = false);

    private static GameContent Build(QuestSpec[] specs, (Item Input, Recipe Recipe)[]? recipes = null, int fireAtFull = 100)
    {
        var content = new GameContent();
        var quests = specs.ToDictionary(s => s.Name, s => new Quest(s.Name, ""));
        var smith = new Cadence("Smith", "", _abilities);
        content.Items.Load([_gold, _ore, _coal, _steel, _fire]);
        content.Stats.Load([_strength]);
        content.Abilities.Load([_smelt, _junctionStrength]);
        content.Cadences.Load([smith]);
        content.Quests.Load(quests.Values);
        content.QuestDetails.Load(specs.ToDictionary(s => quests[s.Name], s => new QuestDetail(s.Seconds, s.Costs ?? [], s.Rewards ?? [], s.Type, "Strength",
            s.Strength > 0 ? new Dictionary<string, int> { ["Strength"] = s.Strength } : null)));
        content.QuestUnlocks.Load(specs.Where(s => s.After != null).ToDictionary(s => quests[s.Name], s => new[] { quests[s.After!] }));
        content.QuestToCadenceUnlocks.Load(specs.Where(s => s.GivesCadence).ToDictionary(s => quests[s.Name], _ => new[] { smith }));
        content.Locations.Load(specs.GroupBy(s => s.Place).Select(g => new Location(g.Key, [.. g.Select(s => quests[s.Name])])));
        content.StatAugments.Load(new() { [_fire] = [new StatAugment(_strength, fireAtFull)] });
        content.Refinements.Load(recipes == null ? [] : new() { [_smelt] = ("Strength", recipes.ToDictionary(r => r.Input, r => r.Recipe)) });
        return content;
    }

    private static PartyRun Play(GameContent content, string endQuest, bool smithIsLearned = false)
    {
        void Prepare(ResourceManager game)
        {
            if (!smithIsLearned) return;
            game.UnlockCadence(content.Cadences.All[0]);
            foreach (var ability in _abilities) game.UnlockAbility("Smith", ability.Name);
        }
        var simulator = new PartySimulator(content) { EndQuest = endQuest, TimeLimitSeconds = 3600 };
        Prepare(simulator.Game);
        var run = simulator.Run();
        Assert.IsNotNull(run.EndSeconds, $"Never finished: {string.Join(", ", run.Unfinished)}");

        Assert.Contains(endQuest, GameReplay.Play(content, run, game => Prepare(game.Resources)).CompletedQuests);
        return run;
    }

    private static ItemQuantity[] Of(Item item, int quantity) => [new ItemQuantity(item, quantity)];

    [TestMethod]
    public void ThreeHeroes_WorkAtTheSameTime()
    {
        var content = Build([new("A", 60), new("B", 60), new("C", 60), new("End", 10, After: "C")]);
        Assert.AreEqual(61 + 11, Play(content, "End").EndSeconds!.Value, 0.01);
    }

    [TestMethod]
    public void Heroes_StartWithStatsOfTen() =>
        Assert.AreEqual(101, Play(Build([new("End", 100)]), "End").EndSeconds!.Value, 0.01);

    [TestMethod]
    public void Travel_TakesTime()
    {
        var content = Build([new("Start", 5), new("End", 20, After: "Start", Place: "Away")]);
        // Places that aren't on the travel map are ten seconds apart.
        Assert.AreEqual(6 + 11 + 21, Play(content, "End").EndSeconds!.Value, 0.01);
    }

    [TestMethod]
    public void Recipes_UseEveryIngredient()
    {
        var content = Build(
            [
                new("Dig", 10, Rewards: Of(_ore, 4)),
                new("Burn", 10, Rewards: Of(_coal, 6)),
                new("End", 10, Costs: Of(_steel, 2))
            ],
            [(_ore, new Recipe(2, _steel, 1, Of(_coal, 3)))]);
        var run = Play(content, "End", smithIsLearned: true);

        Assert.AreEqual(0, run.FinalInventory.GetValueOrDefault("Ore"));
        Assert.AreEqual(0, run.FinalInventory.GetValueOrDefault("Coal"));
    }

    [TestMethod]
    public void Gold_IsEarnedInTheWorkshop_WhenThatIsFaster()
    {
        var content = Build(
            [
                new("Beg", 60, Rewards: Of(_gold, 1), Type: QuestType.Recurring),
                new("Dig", 10, Rewards: Of(_ore, 5), Type: QuestType.Recurring),
                new("End", 10, Costs: Of(_gold, 500))
            ],
            [(_ore, new Recipe(5, _gold, 500))]);
        var run = Play(content, "End", smithIsLearned: true);

        Assert.IsLessThan(60, run.EndSeconds!.Value);
        Assert.Contains("Smelt (Ore): Gold", run.Totals.Keys);
    }

    // Ten copies of a spell worth +100 at a full hundred give +10, not the +30 of a full stack.
    [TestMethod]
    public void Spells_CountForTheirRealQuantity()
    {
        var content = Build([new("Cast", 5, Rewards: Of(_fire, 10)), new("End", 1000, After: "Cast")]);
        var run = Play(content, "End", smithIsLearned: true);

        Assert.AreEqual(20, run.Stats[^1].BestStats["Strength"]);
        Assert.AreEqual(6 + TaskScaling.GetQuestSeconds(1000, 20) + 1, run.EndSeconds!.Value, 0.01);
    }

    [TestMethod]
    public void StatGate_WaitsUntilTheStackIsLargeEnough()
    {
        var content = Build([new("Cast", 20, Rewards: Of(_fire, 5), Type: QuestType.Recurring), new("End", 10, Strength: 25)]);
        var run = Play(content, "End", smithIsLearned: true);

        var end = run.Starts.Single(s => s.Task == "End");
        // Fifteen copies are needed, at five per run.
        Assert.IsGreaterThanOrEqualTo(3, run.Starts.Count(s => s.Task == "Cast" && s.Seconds < end.Seconds));
        Assert.IsGreaterThanOrEqualTo(25, run.Stats.Last(s => s.Seconds <= end.Seconds).BestStats["Strength"]);
    }

    [TestMethod]
    public void QuestThatOpensSomethingNow_GoesBeforeOneThatOnlyWillLater()
    {
        // Both cost all the ore there is, and "Later" stays closed after "Tease" until the end.
        var content = Build(
        [
            new("Dig", 10, Rewards: Of(_ore, 5), Type: QuestType.Recurring),
            new("Tease", 10, Of(_ore, 50)), new("Hurry", 10, Of(_ore, 50)),
            new("Next", 10, After: "Hurry"), new("End", 500, After: "Next"), new("Later", 10)
        ]);
        Quest Find(string name) => content.Quests.All.First(q => q.Name == name);
        content.QuestUnlocks.ByKey[Find("Later")] = [Find("Tease"), Find("End")];
        var run = Play(content, "End");

        double StartOf(string task) => run.Starts.First(s => s.Task == task).Seconds;
        Assert.IsLessThan(StartOf("Tease"), StartOf("Hurry"));
    }

    // Something to save up for, and a long quest that leads nowhere.
    [TestMethod]
    [DataRow(PlayerStyle.BuysFirst, false)]
    [DataRow(PlayerStyle.QuestsFirst, true)]
    public void Style_DecidesWhetherAReadyQuestOrASavingGoalComesFirst(PlayerStyle style, bool startsTheQuestAtOnce)
    {
        var content = Build(
        [
            new("Dig", 10, Rewards: Of(_ore, 5), Type: QuestType.Recurring), new("Buy", 10, Of(_ore, 50)), new("Sell", 10, Of(_ore, 50)), new("End", 10, Of(_ore, 50)),
            new("Long", 1000)
        ]);
        var run = new PartySimulator(content) { EndQuest = "Long", Style = style }.Run();
        Assert.AreEqual(startsTheQuestAtOnce, run.Starts.First(s => s.Task == "Long").Seconds == 0);
    }

    [TestMethod]
    public void ImpossibleGate_IsReportedAsUnfinished()
    {
        var run = new PartySimulator(Build([new("A", 10), new("End", 10, Strength: 99)])) { EndQuest = "End", TimeLimitSeconds = 3600 }.Run();

        Assert.IsNull(run.EndSeconds);
        Assert.Contains("End", run.Unfinished);
    }

    [TestMethod]
    public void Reaction_DelaysNewChoices()
    {
        var content = Build([new("End", 100)]);
        Assert.AreEqual(111, new PartySimulator(content) { EndQuest = "End", ReactionSeconds = 10 }.Run().EndSeconds!.Value, 0.01);
    }

    [TestMethod]
    public void UnlimitedLoop_IsFoundAcrossActivities()
    {
        GameContent WithReturn(int ore) => Build(
            [new("Dig", 10, Rewards: Of(_ore, 1), Type: QuestType.Recurring), new("Melt", 10, Of(_steel, 4), Of(_ore, ore), QuestType.Recurring)],
            [(_ore, new Recipe(1, _steel, 2))]);

        Assert.IsEmpty(Economy.FindUnlimitedLoop(WithReturn(2)), "Two ore make four steel, which make two ore: no gain.");
        CollectionAssert.AreEquivalent(new[] { "Melt", "Smelt (Ore)" }, Economy.FindUnlimitedLoop(WithReturn(3)));
    }

    [TestMethod]
    public void UnlimitedLoop_CountsEveryIngredient()
    {
        // The ore comes back with interest, but each round also burns coal that nothing in the loop replaces.
        var content = Build(
            [new("Melt", 10, Of(_steel, 1), Of(_ore, 3), QuestType.Recurring), new("Mine", 10, Rewards: Of(_coal, 1), Type: QuestType.Recurring)],
            [(_ore, new Recipe(1, _steel, 1, Of(_coal, 1)))]);
        Assert.IsEmpty(Economy.FindUnlimitedLoop(content));
    }

    [TestMethod]
    public void ActivitiesFedOnlyByOneTimeRewards_RunDry()
    {
        var content = Build([new("Dig", 10, Rewards: Of(_ore, 5))], [(_ore, new Recipe(1, _gold, 1))]);
        CollectionAssert.AreEqual(new[] { "Smelt (Ore)" }, Economy.FindActivitiesThatRunDry(content));
        Assert.IsEmpty(Economy.FindTreasures(content));
    }

    [TestMethod]
    public void RareFinds_ThatMakeMoreOfSomethingCommon_AreTreasures()
    {
        QuestSpec[] quests = [new("Dig", 10, Rewards: Of(_ore, 5)), new("Work", 10, Rewards: Of(_gold, 1), Type: QuestType.Recurring)];
        var content = Build(quests, [(_ore, new Recipe(1, _gold, 1))]);
        Assert.IsEmpty(Economy.FindActivitiesThatRunDry(content));
        CollectionAssert.AreEqual(new[] { "Smelt (Ore)" }, Economy.FindTreasures(content));

        // A repeatable quest that needs the find isn't a treasure, whatever it pays.
        content = Build([.. quests, new("Trade", 10, Of(_ore, 1), Of(_gold, 1), QuestType.Recurring)]);
        CollectionAssert.AreEqual(new[] { "Trade" }, Economy.FindActivitiesThatRunDry(content));
    }
}
