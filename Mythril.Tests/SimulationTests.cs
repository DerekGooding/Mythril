using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

[TestClass]
public class SimulationTests
{
    private GameContent _content = null!;

    [TestInitialize]
    public void Setup() => _content = SandboxContent.Create();

    [TestMethod]
    public void RoutedSimulator_Step_Works()
    {
        var simulator = new RoutedSimulator(
            _content.Items, _content.Quests, _content.QuestDetails, _content.QuestUnlocks,
            _content.QuestToCadenceUnlocks, _content.Cadences, _content.Locations,
            _content.Refinements, _content.StatAugments, _content.Stats)
        {
            EndQuest = SandboxContent.BuyPotion
        };

        simulator.Run();

        Assert.IsTrue(simulator.EndGameReached, "End Game node (Buy Potion) should be reached in Sandbox.");
    }
}
