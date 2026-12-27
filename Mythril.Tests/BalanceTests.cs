using System.Text.Json;
using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

/// <summary>Plays the real content with the simulated party.</summary>
[TestClass]
public class BalanceTests
{
    private const double PacingTolerance = 0.15;

    // Purify the Grove turns 20 Cure I into 10 Ancient Bark, and Refine Life turns those into 50 Cure I.
    // Empty this list when the content is fixed. Don't add to it.
    private static readonly string[] _knownUnlimitedLoop = ["Purify the Grove", "Refine Life (Ancient Bark)"];

    private sealed record PacingBaseline(double EndQuestMinutes, int Quests);

    private static GameContent _content = null!;
    private static PartyRun _run = null!;

    [ClassInitialize]
    public static void PlayOnce(TestContext _)
    {
        _content = new GameContent();
        new ContentLoader(_content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        _run = new PartySimulator(_content).Run();
    }

    [TestMethod]
    public void EveryQuestAndAbility_CanBeFinished() =>
        Assert.IsEmpty(_run.Unfinished, $"The simulated party never finished: {string.Join(", ", _run.Unfinished)}");

    [TestMethod]
    public void Pacing_MatchesTheBaseline()
    {
        var path = Path.Combine(RepoPaths.Root, "Mythril.Tests", "pacing_baseline.json");
        var baseline = JsonSerializer.Deserialize<PacingBaseline>(File.ReadAllText(path))!;
        var update = $"If this is intended, update {path}.";

        Assert.IsGreaterThanOrEqualTo(baseline.Quests, _content.Quests.All.Length, $"Quests were removed. {update}");
        Assert.IsNotNull(_run.EndSeconds, "The end quest was never finished.");
        Assert.AreEqual(baseline.EndQuestMinutes, _run.EndSeconds.Value / 60, baseline.EndQuestMinutes * PacingTolerance,
            $"Completion time moved by more than {PacingTolerance:P0}. {update}");
    }

    [TestMethod]
    public void UnlimitedLoops_AreOnlyTheKnownOne() =>
        CollectionAssert.AreEquivalent(_knownUnlimitedLoop, Economy.FindUnlimitedLoop(_content));

    [TestMethod]
    public void Report_CoversTheRun()
    {
        var report = new BalanceReport(SandboxContent.Create()).ToMarkdown();
        Assert.Contains("| Quest | Prologue |", report);
        Assert.Contains("Unlimited loop: none", report);
    }

    // The simulator jumps from one finished task to the next. The game moves in steps of a tenth of a second.
    [TestMethod]
    public void OpeningOfTheRealGame_PlaysOutTheSameInTheGameLoop()
    {
        const double Limit = 20 * 60;
        var simulator = new PartySimulator(_content) { TimeLimitSeconds = Limit };
        var simulated = simulator.Run();

        var replay = GameReplay.Play(_content, simulated.Actions);

        // The replay also finishes what was still running when the simulator stopped.
        var missing = simulated.Milestones.Where(m => m.Kind switch
        {
            MilestoneKind.Quest => !replay.State.CompletedQuests.Contains(m.Name),
            MilestoneKind.Ability => !replay.State.UnlockedAbilities.Contains(m.Name),
            MilestoneKind.Cadence => !replay.State.UnlockedCadenceNames.Contains(m.Name),
            _ => !replay.State.UnlockedLocationNames.Contains(m.Name)
        }).ToList();
        Assert.IsEmpty(missing, string.Join(Environment.NewLine, missing));
        Assert.AreEqual(simulated.TotalSeconds, replay.LastStartSeconds, Limit * 0.03);
    }
}
