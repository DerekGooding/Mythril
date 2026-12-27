using System.Diagnostics.CodeAnalysis;
using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Headless;

/// <summary>
/// Plays the real game content with a simulated party and writes the full report to output/.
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

        var report = new BalanceReport(content);
        var path = Path.Combine(root, "output", "balance_report.md");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, report.ToMarkdown());
        Console.WriteLine(report.ToMarkdown());
        Console.WriteLine($"Written to {path}");
        return report.Run.Unfinished.Count == 0 && report.UnlimitedLoop.Count == 0 ? 0 : 1;
    }
}
