using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

/// <summary>
/// The targets from docs/progression-design.md, checked on two simulated parties that take ten seconds for each new choice.
/// Every quest belongs to a stage and has to fit its time, cost and reward, no wait may be too long, and the whole game has to
/// take 6 to 8 hours for both.
/// </summary>
[TestClass]
public class ProgressionTargetTests
{
    private const double PauseSeconds = 10;
    private const double LongestWaitMinutes = 15;

    // A quest without a requirement on its own stat is timed at the usual stat of its stage.
    private sealed record Stage(int UsualStat, double SpeedLimit, string EndsWith, (int Min, int Max) Quest, (int Min, int Max) Boss,
        (int Min, int Max) Repeat, double MaxCostMinutes, (double Min, double Max) RewardMinutes, string[] Quests);

    private static readonly Stage[] _stages =
    [
        new(10, 2, "Recruit:J-Str", (5, 45), default, (20, 40), 4, (1, 2),
            ["Prologue", "Help Around the Village", "Visit Starting Town", "Learn About Cadences", "Learn about the Mines", "Learn about Greenwood Forest", "Hunt Bats", "Scavenge Scrap"]),
        new(20, 2, "Arcanist:J-Magic", (60, 240), default, (30, 60), 10, (2, 4),
            ["Hunt Goblins", "Chop Wood", "Forage for Reagents", "Hunt Spiders", "Hunt Slimes", "Unlock Mining", "Mine Iron Ore", "Recover the Ancient Tome",
             "Mend the Well Rope", "Shore Up the East Drift", "Scatter the Goblin Camp", "Return the Stolen Tools"]),
        new(40, 3, "Defeat Treant Guardian", (180, 480), (480, 720), (45, 75), 20, (3, 8),
            ["Ancient Inscriptions", "Finding the Hearth", "Archive Sifting", "Study Ancient Texts", "Gather Moonberries", "Defeat Treant Guardian",
             "The Miners' Last Shift", "Read the Cracked Murals", "Map the Whispering Paths", "Burn Back the Blight", "Hunt Thornlings", "Listen to the Root",
             "Slime Outbreak", "Moon Harvest", "Shatter the Crystals", "High Altitude Survey",
             "Trail the Goblins North", "Raid the Goblin Stores", "Follow the Tally Marks", "Clear the Deep Nests", "Sort the Loose Pages"]),
        new(65, 5, "Rekindling the Spark", (300, 600), (600, 900), (45, 75), 20, (5, 12),
            ["Hunt Sand-Sharks", "Locate the Hidden Oasis", "Harvest Sea-Life", "Deep Sea Scavenge", "Gather Luminous Algae", "Hunt Oasis Guardians", "Channel Oasis Waters",
             "Dig Out the Caravan", "Follow the Dry Riverbed", "Chart the Drowned Stair", "Restore the Reading Room", "Sandstorm Salvage", "Purify the Grove",
             "Rekindling the Spark", "Defeat the Crystal Warden", "Read the Caravan's Ledger", "Walk the Ledger's Route", "Wade the Shining Shallows",
             "Open the Sluice Gate", "Net the Tide Pools", "Open the Lamp Room", "Tend the Grove", "Read the Margin Notes",
             "Tune the Smith's Hammer", "Tune the Hunters' Horn", "Tune the Mill Wheel"]),
        new(90, 6, "Defeat the Mythril Construct", (300, 540), (600, 720), (60, 90), 15, (3, 10),
            ["Open the Foundry Gates", "Hunt Slag Hounds", "Clear the Flues", "Light the First Crucible", "Repair the Ore Rail", "Raise the Conduit Line",
             "Hunt Storm Kites", "Climb the Spire", "Catch the Lightning", "Defeat the Storm Warden", "Listen to the Storm", "Listen to the Stone",
             "Gather Archive Fragments", "Hunt Page Moths", "Rebuild the Index", "Decipher the Founders' Oath", "Open the Locked Wing", "Swim to the Belfry",
             "Hunt Bell Crabs", "Raise the Lesser Bells", "Defeat the Tide Warden", "Listen to the Tide", "Ring the Evening Bell", "Set the Four Notes",
             "Power the Forge", "Ascetic Meditation", "Heavy Training", "Spirit Walk", "Master the Void", "Defeat the Mythril Construct",
             "Reopen the East Drift", "Mine the Deep Seam", "Hang the Storm Lanterns", "Graft the Root", "Wake the Great Bellows", "Slag Tap", "Kite Swarm", "Low Tide",
             "Tune the Road Stones", "Tune the Gatherers' Baskets", "Tune the Scribes' Lamps"]),
        new(200, 8, PartySimulator.DefaultEndQuest, (300, 540), (600, 720), (60, 90), 15, (3, 10),
            ["Listen to the Heart", "Breach the Rift", "Attune Void Crystals", "Harvest Void Essence", "Seal Lesser Rift Nodes", "Rift Anomaly", "Commune with the Fallen",
             "Cross the Fading Line", "Hunt Hollows", "Find the Lost Miners", "Sing Them Home", "Plant the First Colour", "Anchor the Field Bells", "Relight the Beacons",
             "Hold the Breach", "Trace the Stolen Sparks", "Bargain with the Fallen", "Rebuild the Great Anvil", "Wake the Root", "Ring the Drowned Bells", "Chain the Storm",
             "Carve the Stone Road", "Step Through", "Hunt Echo Stags", "Walk the Far Shore", "Return the First Spark", "Speak the Founders' Names",
             "Forge the Mythril Aegis", "Defeat the Void Sovereign", "Mend the Stopped Windmills", "Grey Harvest", "Gather the Shore Sparks", "Read the Glass Tide"]),
    ];

    private static readonly string[] _bosses = ["Defeat Treant Guardian", "Channel Oasis Waters", "Defeat the Storm Warden", "Defeat the Tide Warden",
        "Defeat the Mythril Construct", "Hold the Breach", "Defeat the Void Sovereign"];

    // Any hero can take up one of the village's offers at any time, so they are short, and give a bonus for good instead of goods.
    private static readonly (int Min, int Max) _offer = (115, 125);

    private static GameContent _content = null!;
    private static PartyRun _run = null!;
    private static PartyRun _questsFirst = null!;
    private static PacingBaseline _baseline = null!;

    [ClassInitialize]
    public static void PlayOnce(TestContext _)
    {
        _content = new GameContent();
        new ContentLoader(_content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        _run = new PartySimulator(_content) { ReactionSeconds = PauseSeconds }.Run();
        _questsFirst = new PartySimulator(_content) { ReactionSeconds = PauseSeconds, Style = PlayerStyle.QuestsFirst }.Run();
        _baseline = PacingBaseline.Read();
    }

    private static IEnumerable<(Stage Stage, Quest Quest, QuestDetail Detail)> StagedQuests() =>
        from stage in _stages
        from name in stage.Quests
        let quest = _content.Quests.All.First(q => q.Name == name)
        select (stage, quest, _content.QuestDetails[quest]);

    private static double MinuteOf(string milestone) => _run.Milestones.First(m => m.Name == milestone).Seconds / 60;

    private static void AssertNone(IEnumerable<string> problems)
    {
        var list = problems.ToList();
        Assert.IsEmpty(list, string.Join(Environment.NewLine, list));
    }

    [TestMethod]
    public void Tasks_NeverUseAStatBeforeItCanBeRaised()
    {
        // Nothing can be raised in the opening minutes. Until each stat opens, tasks have to use one that already has,
        // or Strength, which opens first.
        var opened = _content.Stats.All.ToDictionary(s => s.Name, s =>
            _run.Stats.Where(x => x.BestStats[s.Name] > TaskScaling.BaseStat).Select(x => x.Seconds).DefaultIfEmpty(double.PositiveInfinity).First());
        Assert.AreEqual("Strength", opened.MinBy(o => o.Value).Key);

        AssertNone(_run.Starts
            .Where(s => s.PrimaryStat is not ("" or "Strength") && s.Seconds < opened[s.PrimaryStat])
            .DistinctBy(s => s.Task)
            .Select(s => $"{s.Task} uses {s.PrimaryStat} at minute {s.Seconds / 60:F1}, but it first rises at minute {opened[s.PrimaryStat] / 60:F1}"));
    }

    [TestMethod]
    public void EveryQuest_HasAStage() => CollectionAssert.AreEquivalent(
        _content.Quests.All.Select(q => q.Name).Where(n => n != PartySimulator.DefaultEndQuest).ToList(), _stages.SelectMany(s => s.Quests).ToList());

    [TestMethod]
    public void QuestTimes_FitTheirStage() => AssertNone(
        from q in StagedQuests()
        let range = q.Detail.Type is QuestType.Recurring or QuestType.Surge ? q.Stage.Repeat : q.Detail.Effects is { Length: > 0 } ? _offer : _bosses.Contains(q.Quest.Name) ? q.Stage.Boss : q.Stage.Quest
        // The slowest of the three sets the time of a party quest.
        let stat = GetTimedStat(q.Detail) ?? q.Stage.UsualStat
        let seconds = TaskScaling.GetQuestSeconds(q.Detail.DurationSeconds, stat)
        where seconds < range.Min || seconds > range.Max
        select $"{q.Quest.Name} takes {seconds} s at {stat} {q.Detail.PrimaryStat}; the target is {range.Min} to {range.Max} s");

    private static int? GetTimedStat(QuestDetail quest) =>
        quest.IsParty ? quest.RequiredStats!.Values.Min() : quest.RequiredStats?.GetValueOrDefault(quest.PrimaryStat) is > 0 and var required ? required : null;

    [TestMethod]
    public void LastQuest_IsAShortEpilogue()
    {
        var detail = _content.QuestDetails[_content.Quests.All.First(q => q.Name == PartySimulator.DefaultEndQuest)];
        Assert.IsInRange(120, 180, TaskScaling.GetQuestSeconds(detail.DurationSeconds, GetTimedStat(detail)!.Value));
    }

    [TestMethod]
    public void Costs_FitTheirStage() => AssertNone(
        from task in _run.OneTimeTasks
        let stage = _stages.FirstOrDefault(s => task.Seconds / 60 <= MinuteOf(s.EndsWith))
        where stage != null && task.CostSeconds / 60 > stage.MaxCostMinutes
        select $"{task.Name} costs {task.CostSeconds / 60:F1} hero-minutes; the limit is {stage.MaxCostMinutes}");

    [TestMethod]
    public void Rewards_FitTheirStage() => AssertNone(
        from q in StagedQuests()
        where q.Detail.Type is not (QuestType.Recurring or QuestType.Surge) && q.Detail.Effects is not { Length: > 0 }
        let minutes = Math.Round(_run.OneTimeTasks.First(t => t.Name == q.Quest.Name).RewardSeconds / 60, 1)
        let range = q.Stage.RewardMinutes
        where minutes < range.Min || minutes > range.Max
        select $"{q.Quest.Name} gives {minutes} hero-minutes of goods; the target is {range.Min} to {range.Max}");

    [TestMethod]
    public void Power_GrowsNoFasterThanPlanned() => AssertNone(
        from stage in _stages
        let sample = _run.Stats.Last(s => s.Seconds / 60 <= MinuteOf(stage.EndsWith))
        let speed = TaskScaling.GetQuestSeconds(100_000, TaskScaling.BaseStat) / (double)TaskScaling.GetQuestSeconds(100_000, sample.BestStats.Values.Max())
        where speed > stage.SpeedLimit
        select $"The strongest hero works at {speed:F1} times normal speed by \"{stage.EndsWith}\"; the limit is {stage.SpeedLimit}");

    [TestMethod]
    public void FirstJunction_ComesAroundMinuteTen() => Assert.AreEqual(10, MinuteOf("Recruit:J-Str"), 2);

    [TestMethod]
    public void SomethingNew_IsNeverMoreThanFifteenMinutesAway() =>
        AssertNone(_run.Gaps().Where(g => (g.To - g.From) / 60 > LongestWaitMinutes)
            .Select(g => $"Nothing new from minute {g.From / 60:F1} to {g.To / 60:F1}"));

    [TestMethod]
    public void WholeGame_TakesSixToEightHours()
    {
        Assert.IsInRange(360, 480, _run.EndSeconds!.Value / 60);
        Assert.IsInRange(360, 480, _questsFirst.EndSeconds!.Value / 60, "For the player who does quests first.");
    }

    // The target is 25% to 40%.
    [TestMethod]
    public void OneTimeWork_GetsNoSmallerShare() =>
        Assert.IsGreaterThanOrEqualTo(Math.Min(25, _baseline.OneTimePercent), Math.Round(_run.OneTimeShare * 100, 1));

    // Not yet held to waits of 15 minutes, as the player who buys first is.
    [TestMethod]
    public void PlayerWhoDoesQuestsFirst_AlsoFinishes()
    {
        var run = _questsFirst;
        Assert.IsEmpty(run.Unfinished, string.Join(", ", run.Unfinished));
        Assert.AreEqual(_baseline.EndQuestMinutesQuestsFirst, run.EndSeconds!.Value / 60, _baseline.EndQuestMinutesQuestsFirst * PacingBaseline.Tolerance, PacingBaseline.HowToUpdate);
        Assert.IsLessThanOrEqualTo(Math.Max(LongestWaitMinutes, _baseline.LongestWaitMinutesQuestsFirst), Math.Round(run.LongestWaitSeconds / 60, 1));
    }

    [TestMethod]
    public void Pace_GetsNoWorse()
    {
        var measures = new PaceMeasures(_content, _run).All.ToList();

        CollectionAssert.AreEquivalent(_baseline.Pace.Keys, measures.Select(m => m.Name).ToList());
        AssertNone(measures.Where(m => m.IsWorseThan(_baseline.Pace[m.Name]))
            .Select(m => $"{m.Name}: {m.Value}, but it was {_baseline.Pace[m.Name]} and the target is {m.Target}"));
    }

    [TestMethod]
    public void Length_WithPauses_MatchesTheBaseline() =>
        Assert.AreEqual(_baseline.EndQuestMinutesWithPauses, _run.EndSeconds!.Value / 60, _baseline.EndQuestMinutesWithPauses * PacingBaseline.Tolerance,
            PacingBaseline.HowToUpdate);
}
