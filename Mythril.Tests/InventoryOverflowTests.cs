using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class InventoryOverflowTests
{
    private GameContent _content = null!;
    private ResourceManager? _resourceManager;
    private Items? _items;
    private InventoryManager? _inventory;
    private GameStore? _gameStore;

    [TestInitialize]
    public void Setup()
    {
        var engine = TestEngineFactory.Create();
        _content = engine.Content;
        _items = _content.Items;
        _gameStore = engine.Store;
        _inventory = engine.Inventory;
        _resourceManager = engine.Resources;
    }

    [TestMethod]
    public void InventoryManager_Add_ReturnsOverflow_WhenCapacityReached()
    {
        var fireMagic = _items!.All.First(i => i.Name == SandboxContent.FireI);
        _gameStore!.Dispatch(new SetMagicCapacityAction(30));

        var overflow = 0;
        _gameStore.OnItemOverflow += (name, qty) =>
        {
            if (name == fireMagic.Name) overflow = qty;
        };

        // 1. Add up to 25 (No overflow)
        _inventory!.Add(fireMagic, 25);
        Assert.AreEqual(0, overflow);
        Assert.AreEqual(25, _inventory.GetQuantity(fireMagic));

        // 2. Add 10 more (Overflow 5)
        _inventory.Add(fireMagic, 10);
        Assert.AreEqual(5, overflow);
        Assert.AreEqual(30, _inventory.GetQuantity(fireMagic));
    }

    [TestMethod]
    public async Task ReceiveRewards_TriggersOverflowEvent_ForQuests()
    {
        var quest = _content.Quests.All.First(q => q.Name == SandboxContent.Prologue);

        string? overflowItem = null;
        var overflowQty = 0;
        _resourceManager!.OnItemOverflow += (name, qty) =>
        {
            overflowItem = name;
            overflowQty = qty;
        };

        var spell = _items!.All.First(i => i.Name == SandboxContent.FireI);
        var customDetail = new QuestDetail(1, [], [new ItemQuantity(spell, 50)], QuestType.Single);
        var customQuestData = new QuestData(quest, customDetail);

        _gameStore!.Dispatch(new SetMagicCapacityAction(30));
        await _resourceManager.ReceiveRewards(customQuestData);

        Assert.AreEqual(SandboxContent.FireI, overflowItem);
        Assert.AreEqual(20, overflowQty); // 50 - 30 = 20
    }

    [TestMethod]
    public async Task ReceiveRewards_TriggersOverflowEvent_ForRefinements()
    {
        var basicGem = _items!.All.First(i => i.Name == SandboxContent.BasicGem);
        var student = _content.Cadences.All.First(c => c.Name == SandboxContent.Student);

        // Find the specific ability object from the cadence content
        var ability = student.Abilities.First(a => a.Ability.Name == SandboxContent.RefineFire).Ability;
        var recipe = _content.Refinements.ByKey[ability].Recipes[basicGem];
        // Recipe produces 5x Fire I

        var refinement = new RefinementData(ability, basicGem, recipe, SandboxContent.Magic);

        string? overflowItem = null;
        _resourceManager!.OnItemOverflow += (name, qty) => overflowItem = name;

        _gameStore!.Dispatch(new SetMagicCapacityAction(2)); // Very low capacity
        await _resourceManager.ReceiveRewards(refinement);

        Assert.AreEqual(SandboxContent.FireI, overflowItem);
    }
}