using Microsoft.Extensions.DependencyInjection;
using Mythril.Data;

namespace Mythril.Tests;

public sealed record TestEngine(
    GameContent Content,
    GameStore Store,
    InventoryManager Inventory,
    JunctionManager Junction,
    PathfindingService Pathfinding,
    ResourceManager Resources);

public static class TestEngineFactory
{
    public static TestEngine Create(GameContent? content = null)
    {
        var c = content ?? SandboxContent.Create();
        var store = new GameStore(c);
        var inventory = new InventoryManager(store, c);
        var junction = new JunctionManager(store, inventory, c);
        var pathfinding = new PathfindingService(c);
        var resources = new ResourceManager(store, c, junction, inventory, pathfinding);
        resources.Initialize();
        return new TestEngine(c, store, inventory, junction, pathfinding, resources);
    }

    public static void RegisterContent(IServiceCollection services, GameContent content)
    {
        services.AddSingleton(content);
        services.AddSingleton(content.Items);
        services.AddSingleton(content.Quests);
        services.AddSingleton(content.Cadences);
        services.AddSingleton(content.Locations);
        services.AddSingleton(content.QuestDetails);
        services.AddSingleton(content.QuestUnlocks);
        services.AddSingleton(content.Abilities);
        services.AddSingleton(content.QuestToCadenceUnlocks);
        services.AddSingleton(content.Stats);
        services.AddSingleton(content.StatAugments);
        services.AddSingleton(content.AbilityAugments);
        services.AddSingleton(content.Refinements);
    }
}
