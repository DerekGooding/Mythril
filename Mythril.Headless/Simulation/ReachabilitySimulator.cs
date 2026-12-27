using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using Mythril.Data;

namespace Mythril.Headless.Simulation;

public sealed record ReachabilityResult(bool Passed, int ReachableQuests, double RoutedCompletionMinutes);

public partial class ReachabilitySimulator(
    Items items,
    Quests quests,
    QuestDetails questDetails,
    QuestUnlocks questUnlocks,
    QuestToCadenceUnlocks questToCadenceUnlocks,
    Cadences cadences,
    Locations locations,
    ItemRefinements refinements,
    StatAugments statAugments,
    Stats stats)
{
    private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public ReachabilityResult Run()
    {
        var lattice = new LatticeSimulator(items, quests, questDetails, questUnlocks, questToCadenceUnlocks, cadences, locations, refinements, statAugments, stats);
        var flowSim = new FlowSimulator(items, quests, questDetails, refinements);

        var seed = new SimulationSeed(
            [],
            stats.All.ToImmutableDictionary(s => s.Name, _ => 25),
            ["Recruit"],
            []
        );

        Console.WriteLine("Starting Lattice Simulation...");
        var finalState = lattice.Solve(seed);
        Console.WriteLine("Lattice Simulation Complete.");

        Console.WriteLine("Starting Quantitative Flow Analysis...");
        var (flowState, flows) = flowSim.SolveWithFlows(finalState, seed);
        var infiniteLoops = flowSim.DetectInfiniteLoops(flowState, flows);
        Console.WriteLine("Flow Analysis Complete.");

        var routed = new RoutedSimulator(items, quests, questDetails, questUnlocks, questToCadenceUnlocks, cadences, locations, refinements, statAugments, stats);
        routed.Run(seed);

        return GenerateIntegratedReport(finalState, flowState, infiniteLoops, routed);
    }

    private ReachabilityResult GenerateIntegratedReport(GameState state, QuantitativeFlowState flow, List<string> infiniteLoops, RoutedSimulator routed)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Game Content Health Report");
        sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine();

        sb.AppendLine("## Reachability Analysis");
        var unreachableQuests = quests.All.Where(q => state.QuestTime[q.Name] == double.PositiveInfinity).Select(q => q.Name).ToList();
        var reachableCount = quests.All.Length - unreachableQuests.Count;
        sb.AppendLine($"Total Quests Completed: {reachableCount}");

        if (unreachableQuests.Count != 0)
        {
            sb.AppendLine("### Unreachable Quests");
            foreach (var q in unreachableQuests) sb.AppendLine($"- {q}");
        }
        else
        {
            sb.AppendLine("All quests reachable.");
        }

        var maxQuestTime = state.QuestTime.Values.Where(t => t < double.PositiveInfinity).DefaultIfEmpty(0).Max();
        sb.AppendLine($"Estimated End-Game Time: {maxQuestTime / 60.0:F1}m");
        sb.AppendLine($"Routed Completion Time: {routed.LastRunTime / 60.0:F1}m");
        if (!routed.EndGameReached) sb.AppendLine("WARNING: Path-routed simulation failed to reach End Game.");

        var unreachableResources = items.All.Where(i => state.ResourceTime[i.Name] == double.PositiveInfinity).Select(i => i.Name).ToList();
        if (unreachableResources.Count != 0)
        {
            sb.AppendLine("\n### Unreachable Resources");
            foreach (var r in unreachableResources) sb.AppendLine($"- {r}");
        }

        sb.AppendLine("\n## Economic Sustainability");
        if (!flow.SustainableActivities.IsEmpty)
        {
            sb.AppendLine("### Sustainable Recurring Activities");
            foreach (var a in flow.SustainableActivities) sb.AppendLine($"- {a}");
        }
        if (!flow.UnsustainableActivities.IsEmpty)
        {
            sb.AppendLine("\n### Unsustainable Activities (Reachable but starving)");
            foreach (var a in flow.UnsustainableActivities) sb.AppendLine($"- {a}");
        }

        sb.AppendLine("\n## Feedback Loops");
        if (infiniteLoops.Count == 0)
        {
            sb.AppendLine("No unbounded growth loops detected.");
        }
        else
        {
            foreach (var loop in infiniteLoops) sb.AppendLine($"- Infinite loop detected involving: {loop}");
        }

        sb.AppendLine("\n## Maximum Achievable Stats");
        foreach (var stat in stats.All)
        {
            sb.AppendLine($"- **{stat.Name}**: {state.StatMax[stat.Name]}");
        }

        Directory.CreateDirectory("output");
        File.WriteAllText(Path.Combine("output", "simulation_report.md"), sb.ToString());

        var reportData = new
        {
            TotalQuests = quests.All.Length,
            ReachableQuests = reachableCount,
            UnreachableQuests = unreachableQuests,
            UnreachableResources = unreachableResources,
            InfiniteLoops = infiniteLoops,
            QuestTime = state.QuestTime.ToDictionary(k => k.Key, v => double.IsInfinity(v.Value) ? -1.0 : v.Value),
            ResourceTime = state.ResourceTime.ToDictionary(k => k.Key, v => double.IsInfinity(v.Value) ? -1.0 : v.Value),
            StatMax = state.StatMax,
            SustainableActivities = flow.SustainableActivities,
            UnsustainableActivities = flow.UnsustainableActivities,
            ResourceNet = flow.ResourceNet.Where(r => !double.IsInfinity(r.Value) && Math.Abs(r.Value) > 0.0001).ToDictionary(k => k.Key, v => v.Value),
            EstimatedEndGameTimeMinutes = Math.Round(maxQuestTime / 60.0, 2),
            RoutedCompletionTime = routed.LastRunTime,
            RoutedCompletionTimeMinutes = Math.Round(routed.LastRunTime / 60.0, 2),
            EndGameReached = routed.EndGameReached
        };
        File.WriteAllText(Path.Combine("output", "simulation_report.json"), JsonSerializer.Serialize(reportData, _jsonOptions));

        Console.WriteLine(sb.ToString());

        var passed = unreachableQuests.Count == 0 && infiniteLoops.Count == 0 && routed.EndGameReached;
        Console.WriteLine(passed
            ? "SIMULATION PASSED: All content reachable with zero infinite loops."
            : $"[FAIL] reachability: unreachable={unreachableQuests.Count}, loops={infiniteLoops.Count}, endGame={routed.EndGameReached}");
        return new ReachabilityResult(passed, reachableCount, routed.LastRunTime / 60.0);
    }
}
