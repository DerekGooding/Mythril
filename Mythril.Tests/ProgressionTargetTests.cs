using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

/// <summary>
/// The targets from docs/progression-design.md, checked on a simulated party that takes ten seconds for each new choice.
/// Stages 1 to 4 have to meet them. Stages 5 and 6 wait for the Phase 5 content, so what depends on them may only
/// not get worse than pacing_baseline.json says.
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
            ["Prologue", "Tutorial Section", "Visit Starting Town", "Learn About Cadences", "Learn about the Mines", "Learn about Greenwood Forest", "Hunt Bats", "Scavenge Scrap"]),
        new(20, 2, "Arcanist:J-Magic", (60, 240), default, (30, 60), 10, (2, 4),
            ["Hunt Goblins", "Chop Wood", "Forage for Reagents", "Hunt Spiders", "Hunt Slimes", "Unlock Mining", "Mine Iron Ore", "Recover the Ancient Tome"]),
        new(40, 3, "Defeat Treant Guardian", (180, 480), (480, 720), (45, 75), 20, (3, 8),
            ["Ancient Inscriptions", "Finding the Hearth", "Archive Sifting", "Study Ancient Texts", "Gather Moonberries", "Defeat Treant Guardian"]),
        new(65, 5, "Channel Oasis Waters", (300, 600), (600, 900), (45, 75), 30, (5, 12),
            ["Hunt Sand-Sharks", "Locate the Hidden Oasis", "Harvest Sea-Life", "Deep Sea Scavenge", "Gather Luminous Algae", "Hunt Oasis Guardians", "Channel Oasis Waters"]),
    ];

    private static readonly string[] _bosses = ["Defeat Treant Guardian", "Channel Oasis Waters"];

    private static GameContent _content = null!;
    private static PartyRun _run = null!;
    private static PacingBaseline _baseline = null!;

    [ClassInitialize]
    public static void PlayOnce(TestContext _)
    {
        _content = new GameContent();
        new ContentLoader(_content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        _run = new PartySimulator(_content) { ReactionSeconds = PauseSeconds }.Run();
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
    public void QuestTimes_FitTheirStage() => AssertNone(
        from q in StagedQuests()
        let range = q.Detail.Type == QuestType.Recurring ? q.Stage.Repeat : _bosses.Contains(q.Quest.Name) ? q.Stage.Boss : q.Stage.Quest
        let stat = q.Detail.RequiredStats?.GetValueOrDefault(q.Detail.PrimaryStat) is > 0 and var required ? required : q.Stage.UsualStat
        let seconds = TaskScaling.GetQuestSeconds(q.Detail.DurationSeconds, stat)
        where seconds < range.Min || seconds > range.Max
        select $"{q.Quest.Name} takes {seconds} s at {stat} {q.Detail.PrimaryStat}; the target is {range.Min} to {range.Max} s");

    [TestMethod]
    public void Costs_FitTheirStage() => AssertNone(
        from task in _run.OneTimeTasks
        let stage = _stages.FirstOrDefault(s => task.Seconds / 60 <= MinuteOf(s.EndsWith))
        where stage != null && task.CostSeconds / 60 > stage.MaxCostMinutes
        select $"{task.Name} costs {task.CostSeconds / 60:F1} hero-minutes; the limit is {stage.MaxCostMinutes}");

    [TestMethod]
    public void Rewards_FitTheirStage() => AssertNone(
        from q in StagedQuests()
        where q.Detail.Type != QuestType.Recurring
        let minutes = Math.Round(_run.OneTimeTasks.First(t => t.Name == q.Quest.Name).RewardSeconds / 60, 1)
        let range = q.Stage.RewardMinutes
        where minutes < range.Min || minutes > range.Max
        select $"{q.Quest.Name} gives {minutes} hero-minutes of goods; the target is {range.Min} to {range.Max}");

    [TestMethod]
    public void Power_GrowsNoFasterThanPlanned() => AssertNone(
        from stage in _stages.Append(new Stage(0, 6, "Defeat the Crystal Warden", default, default, default, 0, default, []))
        let sample = _run.Stats.Last(s => s.Seconds / 60 <= MinuteOf(stage.EndsWith))
        let speed = TaskScaling.GetQuestSeconds(100_000, TaskScaling.BaseStat) / (double)TaskScaling.GetQuestSeconds(100_000, sample.BestStats.Values.Max())
        where speed > stage.SpeedLimit
        select $"The strongest hero works at {speed:F1} times normal speed by \"{stage.EndsWith}\"; the limit is {stage.SpeedLimit}");

    [TestMethod]
    public void FirstJunction_ComesAroundMinuteTen() => Assert.AreEqual(10, MinuteOf("Recruit:J-Str"), 2);

    [TestMethod]
    public void EarlyStages_AlwaysOfferSomethingNew()
    {
        var end = MinuteOf(_stages[^1].EndsWith) * 60;
        AssertNone(_run.Gaps().Where(g => g.To <= end && (g.To - g.From) / 60 > LongestWaitMinutes)
            .Select(g => $"Nothing new from minute {g.From / 60:F1} to {g.To / 60:F1}"));
    }

    // The three below can't meet their targets before the Phase 5 content: no wait over 15 minutes, a third of the time
    // on one-time tasks, and 6 to 8 hours in all. Tighten the baseline whenever a change improves them.
    [TestMethod]
    public void LongestWait_GetsNoWorse()
    {
        var (from, to) = _run.Gaps().First();
        Assert.IsLessThanOrEqualTo(Math.Max(LongestWaitMinutes, _baseline.LongestWaitMinutes), Math.Round((to - from) / 60, 1),
            $"Nothing new from minute {from / 60:F1} to {to / 60:F1}.");
    }

    [TestMethod]
    public void OneTimeWork_GetsNoSmallerShare() =>
        Assert.IsGreaterThanOrEqualTo(Math.Min(25, _baseline.OneTimePercent), Math.Round(_run.OneTimeShare * 100, 1));

    [TestMethod]
    public void Length_WithPauses_MatchesTheBaseline() =>
        Assert.AreEqual(_baseline.EndQuestMinutesWithPauses, _run.EndSeconds!.Value / 60, _baseline.EndQuestMinutesWithPauses * PacingBaseline.Tolerance,
            $"{PacingBaseline.HowToUpdate} The goal is 360 to 480 minutes.");
}
