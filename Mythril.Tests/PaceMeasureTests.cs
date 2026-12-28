using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

/// <summary>The pace measures of short runs written by hand.</summary>
[TestClass]
public class PaceMeasureTests
{
    private static readonly Character _ash = new("Ash");
    private static readonly Character _rowan = new("Rowan");
    private static readonly Quest _story = new("Story", "");
    private static readonly Quest _hunt = new("Hunt", "");

    private static GameContent CreateContent()
    {
        var content = new GameContent();
        content.Quests.Load([_story, _hunt]);
        content.QuestDetails.Load(new()
        {
            [_story] = new QuestDetail(60, [], [], QuestType.Single, "Strength", null),
            [_hunt] = new QuestDetail(60, [], [], QuestType.Recurring, "Strength", null),
        });
        return content;
    }

    private static double Measure(PartyRun run, string name) => new PaceMeasures(CreateContent(), run).WholeGame.Single(m => m.Name.StartsWith(name)).Value;

    private static PartySample At(double minute, int openQuests, params int[] stats) => new(minute * 60, [.. stats.Select(s => new[] { s })], openQuests);

    [TestMethod]
    public void BusiestHero_CountsOneTimeQuestsOnly()
    {
        var run = new PartyRun { EndSeconds = 600 };
        run.Starts.AddRange([new(0, "Ash", 0, "Story", "", 300, false), new(0, "Rowan", 0, "Story", "", 100, false), new(0, "Rowan", 0, "Hunt", "", 9000, false)]);
        Assert.AreEqual(75, Measure(run, "Busiest hero"));
    }

    [TestMethod]
    public void Samples_LastUntilTheNextOne()
    {
        // Minutes 0 to 3 have one open quest and 4 to 9 have two.
        var run = new PartyRun { EndSeconds = 540 };
        run.Samples.AddRange([At(0, 1, 10, 10), At(4, 2, 30, 10), At(7.5, 2, 30, 25)]);

        Assert.AreEqual(40, Measure(run, "Minutes with fewer than two"));
        Assert.AreEqual(8, Measure(run, "Minute by which every hero"));
    }

    [TestMethod]
    public void RefilledStack_IsNoRise()
    {
        var run = new PartyRun { EndSeconds = 1800 };
        run.Samples.AddRange([At(0, 1, 10), At(5, 1, 50), At(10, 1, 20), At(15, 1, 50), At(25, 1, 51)]);
        Assert.AreEqual(20, Measure(run, "Longest stretch"));
    }

    [TestMethod]
    public void Restarts_AreTheSameTaskInTheSameSlotByHand()
    {
        var hunt = new QuestData(_hunt, CreateContent().QuestDetails[_hunt]);
        var run = new PartyRun { EndSeconds = 600 };
        run.Actions.AddRange([new(0, _ash, hunt), new(1, _ash, hunt, Slot: 1), new(2, _rowan, hunt), new(3, _ash, hunt), new(4, _ash, hunt, IsRepeat: true)]);
        Assert.AreEqual(1, Measure(run, "Restarts"));
    }

    [TestMethod]
    [DataRow(12, 10, false, DisplayName = "Better than before, though it misses the target")]
    [DataRow(16, 10, true, DisplayName = "Worse than before")]
    [DataRow(9, 10, false, DisplayName = "Within the target")]
    public void Measure_IsWorse_WhenItMissesBothTheTargetAndTheEarlierValue(double value, double target, bool expected)
    {
        Assert.AreEqual(expected, new PaceMeasure("", value, target, true).IsWorseThan(15));
        Assert.AreEqual(expected, new PaceMeasure("", -value, -target, false).IsWorseThan(-15));
    }
}
