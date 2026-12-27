using System.Diagnostics.CodeAnalysis;
using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Headless;

/// <summary>
/// Runs the balance simulation on the real game content and writes the full report to output/.
/// Mythril.Tests runs the same simulation as a pass/fail test; use this to see the details.
/// </summary>
[ExcludeFromCodeCoverage]
internal static class Program
{
    private static int Main()
    {
        var root = AppDomain.CurrentDomain.BaseDirectory;
        while (root != null && !File.Exists(Path.Combine(root, "Mythril.sln")))
        {
            root = Path.GetDirectoryName(root);
        }

        if (root == null)
        {
            Console.Error.WriteLine("Error: Could not find solution root.");
            return 1;
        }

        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(
            File.ReadAllText(Path.Combine(root, "Mythril.Blazor", "wwwroot", "data", "content_graph.json")));

        var result = new ReachabilitySimulator(
            content.Items, content.Quests, content.QuestDetails, content.QuestUnlocks,
            content.QuestToCadenceUnlocks, content.Cadences, content.Locations,
            content.Refinements, content.StatAugments, content.Stats).Run();

        return result.Passed ? 0 : 1;
    }
}
