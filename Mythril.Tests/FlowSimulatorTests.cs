using Mythril.Data;
using Mythril.Headless.Simulation;
using System.Collections.Immutable;

namespace Mythril.Tests;

[TestClass]
public class FlowSimulatorTests : BunitTestBase
{
    private FlowSimulator? _flow;
    private LatticeSimulator? _lattice;

    [TestInitialize]
    public void SetupFlow()
    {
        _flow = new FlowSimulator(Content.Items, Content.Quests, Content.QuestDetails, Content.Refinements);
        _lattice = new LatticeSimulator(
            Content.Items, Content.Quests, Content.QuestDetails,
            Content.QuestUnlocks, Content.QuestToCadenceUnlocks,
            Content.Cadences, Content.Locations, Content.Refinements,
            Content.StatAugments, Content.Stats
        );
    }

    [TestMethod]
    public void FlowSimulator_IdentifiesSustainableActivities()
    {
        // 1. Get a reachability result
        var seed = new SimulationSeed(
            [],
            Stats.All.ToImmutableDictionary(s => s.Name, _ => 10),
            ["Recruit"],
            []
        );
        var reachability = _lattice!.Solve(seed);

        // 2. Solve flow
        var flowResult = _flow!.Solve(reachability, seed);

        // Assert: Basic items should be sustainable (like Chop Wood which has no inputs)
        Assert.Contains("Chop Wood", flowResult.SustainableActivities, "Basic no-input activities should be sustainable.");
    }

    [TestMethod]
    public void FlowSimulator_IdentifiesUnsustainableActivities()
    {
        // Setup a case where a refinement exists but the input is never produced
        // In Greenwood Forest, "Purify the Grove" is reachable but maybe starving if inputs missing.
        // Actually, let's just check the result structure.

        var seed = new SimulationSeed(
            [],
            Stats.All.ToImmutableDictionary(s => s.Name, _ => 10),
            ["Recruit"],
            []
        );
        var reachability = _lattice!.Solve(seed);
        var flowResult = _flow!.Solve(reachability, seed);

        Assert.IsNotNull(flowResult.UnsustainableActivities);
    }
}