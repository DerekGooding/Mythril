using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

[TestClass]
public class ReachabilitySimulatorTests
{
    [TestMethod]
    public void ReachabilitySimulator_RunsOnRealContentGraph_AndPasses()
    {
        var rootDir = AppDomain.CurrentDomain.BaseDirectory;
        while (rootDir != null && !File.Exists(Path.Combine(rootDir, "Mythril.sln")))
        {
            rootDir = Path.GetDirectoryName(rootDir);
        }
        Assert.IsNotNull(rootDir);

        var graphPath = Path.Combine(rootDir, "Mythril.Blazor", "wwwroot", "data", "content_graph.json");
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(graphPath));

        var simulator = new ReachabilitySimulator(
            content.Items, content.Quests, content.QuestDetails, content.QuestUnlocks,
            content.QuestToCadenceUnlocks, content.Cadences, content.Locations,
            content.Refinements, content.StatAugments, content.Stats);

        var passed = simulator.Run();
        Assert.IsTrue(passed, "All quests should be reachable with zero infinite loops.");
    }
}
