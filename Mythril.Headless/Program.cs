using System.Diagnostics.CodeAnalysis;
using System.Text.Encodings.Web;
using System.Text.Json;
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
    private static readonly JsonSerializerOptions _json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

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
        // In the form of the "Pace" part of Mythril.Tests/pacing_baseline.json.
        var pacePath = Path.Combine(root, "output", "pace_measures.json");
        File.WriteAllText(pacePath, JsonSerializer.Serialize(report.Pace.All.ToDictionary(m => m.Name, m => m.Value), _json));
        Console.WriteLine($"Written to {path} and {pacePath}");
        return report.Run.Unfinished.Count == 0 && report.UnlimitedLoop.Count == 0 ? 0 : 1;
    }
}
