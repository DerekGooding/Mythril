using System.Text.Json;
using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

[TestClass]
public class ReachabilitySimulatorTests
{
    private const double PacingTolerance = 0.15;

    private sealed record PacingBaseline(double RoutedCompletionMinutes, int ReachableQuests);

    [TestMethod]
    public void RealContent_IsFullyReachable_AndMatchesPacingBaseline()
    {
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));

        var result = new ReachabilitySimulator(
            content.Items, content.Quests, content.QuestDetails, content.QuestUnlocks,
            content.QuestToCadenceUnlocks, content.Cadences, content.Locations,
            content.Refinements, content.StatAugments, content.Stats).Run();

        Assert.IsTrue(result.Passed, "Every quest must be reachable, with no infinite resource loops, and the end game must be reached.");

        var baselinePath = Path.Combine(RepoPaths.Root, "Mythril.Tests", "pacing_baseline.json");
        var baseline = JsonSerializer.Deserialize<PacingBaseline>(File.ReadAllText(baselinePath))!;
        var update = $"If this is intended, update {baselinePath}.";

        Assert.IsGreaterThanOrEqualTo(baseline.ReachableQuests, result.ReachableQuests, $"Quests were removed. {update}");
        Assert.AreEqual(
            baseline.RoutedCompletionMinutes,
            result.RoutedCompletionMinutes,
            baseline.RoutedCompletionMinutes * PacingTolerance,
            $"Completion time moved by more than {PacingTolerance:P0}. {update}");
    }
}
