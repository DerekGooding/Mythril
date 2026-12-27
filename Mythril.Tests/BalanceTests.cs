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

    // The simulator jumps from one finished task to the next. The game moves in small steps.
    [TestMethod]
    public void WholeRun_PlaysOutTheSameInTheGameLoop()
    {
        var played = GameReplay.Play(_content, _run);

        Assert.IsEmpty(_content.Quests.All.Where(q => !played.CompletedQuests.Contains(q.Name)));
    }
}
