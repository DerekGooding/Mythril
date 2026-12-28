using Bunit;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>A recipe goes on by itself, whoever makes it and in whichever slot.</summary>
[TestClass]
public class WorkshopRepeatTests : BunitTestBase
{
    private Character Ash => ResourceManager.Characters[0];
    private RefinementData Recipe { get; set; }
    private Item Input => Recipe.InputItem;
    private Item Output => Recipe.Recipe.OutputItem;

    [TestInitialize]
    public void GiveAshARecipe()
    {
        var (ability, (stat, recipes)) = Content.Refinements.ByKey.First(r => r.Key.Name == SandboxContent.RefineFire);
        Recipe = new RefinementData(ability, recipes.First().Key, recipes.First().Value, stat);
        Give(SandboxContent.Apprentice, SandboxContent.RefineFire);
        Give(SandboxContent.Scholar, SandboxContent.LogisticsII);
        Assert.IsFalse(ResourceManager.IsAutoQuestEnabled(Ash));
        Assert.AreEqual(ItemType.Spell, Output.ItemType);
    }

    private void Give(string cadence, string ability)
    {
        ResourceManager.UnlockAbility(cadence, ability);
        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == cadence), Ash, ResourceManager.UnlockedAbilities);
    }

    private async Task PassAsync(double seconds)
    {
        for (var i = 0; i < seconds * 2; i++)
        {
            ResourceManager.Tick(0.5);
            await ResourceManager.CompleteFinishedTasksAsync();
        }
    }

    private int Seconds => ResourceManager.GetTaskDurationSeconds(Recipe, Ash);

    [TestMethod]
    [DataRow(0)]
    [DataRow(2)]
    public async Task Recipe_RepeatsWithoutAutoQuest_WaitsForItsInput_AndStartsAgain(int slot)
    {
        InventoryManager.Add(Input, 2 * Recipe.Recipe.InputQuantity);
        ResourceManager.StartQuest(Recipe, Ash, targetSlot: slot);
        await PassAsync(3 * Seconds);
        Assert.AreEqual(2 * Recipe.Recipe.OutputQuantity, InventoryManager.GetQuantity(Output));
        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.AreEqual(Recipe.Name, ResourceManager.GetWaitingRepeat(Ash, slot)!.Name);
        Assert.AreEqual($"waiting for {Recipe.Recipe.InputQuantity} {Input.Name}", ResourceManager.DescribeWait(Recipe, Ash));

        InventoryManager.Add(Input, Recipe.Recipe.InputQuantity);
        ResourceManager.Tick(0.5);
        Assert.AreEqual(slot, ResourceManager.ActiveQuests.Single().SlotIndex);
        Assert.IsNull(ResourceManager.GetWaitingRepeat(Ash, slot));
    }

    [TestMethod]
    public async Task FullStack_MakesItWait_UntilThereIsRoom()
    {
        InventoryManager.Add(Input, 100 * Recipe.Recipe.InputQuantity);
        InventoryManager.Add(Output, InventoryManager.MagicCapacity - 1);
        ResourceManager.StartQuest(Recipe, Ash);
        await PassAsync(2 * Seconds);
        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.AreEqual($"waiting for room for {Output.Name}", ResourceManager.DescribeWait(Recipe, Ash));

        InventoryManager.Remove(Output, 5);
        ResourceManager.Tick(0.5);
        Assert.HasCount(1, ResourceManager.ActiveQuests);
    }

    [TestMethod]
    public async Task Player_CanStopIt_WhileItRunsAndWhileItWaits()
    {
        InventoryManager.Add(Input, 2 * Recipe.Recipe.InputQuantity);
        ResourceManager.StartQuest(Recipe, Ash);
        ResourceManager.CancelQuest(ResourceManager.ActiveQuests.Single());
        await PassAsync(1);
        Assert.IsEmpty(ResourceManager.ActiveQuests);

        ResourceManager.StartQuest(Recipe, Ash);
        await PassAsync(3 * Seconds);
        var panel = RenderComponent<HeroPanel>(p => p.Add(h => h.Hero, Ash).AddCascadingValue(new WorldPick(() => { })));
        Assert.Contains(Recipe.Name, panel.Find("[data-testid='world-waiting-0']").TextContent);
        panel.Find("[data-testid='world-stop-0']").Click();
        Assert.IsNull(ResourceManager.GetWaitingRepeat(Ash, 0));
        InventoryManager.Add(Input, 100);
        await PassAsync(1);
        Assert.IsEmpty(ResourceManager.ActiveQuests);
    }

    [TestMethod]
    public async Task EquippedMagic_IsOnlySpentAfterThePlayerStartsIt()
    {
        var spell = Output;
        var input = Input;
        Content.Refinements.ByKey[Recipe.Ability] = (Recipe.PrimaryStat, new Dictionary<Item, Recipe> { [spell] = new(5, input, 1) });
        Recipe = new RefinementData(Recipe.Ability, spell, new Recipe(5, input, 1), Recipe.PrimaryStat);
        Give(SandboxContent.Recruit, SandboxContent.JStr);
        InventoryManager.Add(spell, 20);
        ResourceManager.StartQuest(Recipe, Ash);
        JunctionManager.JunctionMagic(Ash, Content.Stats.All.First(s => s.Name == SandboxContent.Strength), spell, ResourceManager.UnlockedAbilities);
        await PassAsync(6 * Seconds);
        Assert.AreEqual(0, InventoryManager.GetQuantity(spell), "The player started it, so it goes on.");

        InventoryManager.Add(spell, 20);
        await PassAsync(5);
        Assert.AreEqual(20, InventoryManager.GetQuantity(spell));
        Assert.Contains($"{spell.Name} is equipped", ResourceManager.DescribeWait(Recipe, Ash));

        ResourceManager.StartQuest(Recipe, Ash);
        Assert.AreEqual(15, InventoryManager.GetQuantity(spell));
    }

    [TestMethod]
    public async Task Quests_StillNeedAutoQuest()
    {
        var quest = Content.Quests.All.First(q => q.Name == SandboxContent.HuntBats);
        Content.QuestDetails.ByKey[quest] = new QuestDetail(5, [], [], QuestType.Recurring);
        ResourceManager.StartQuest(new QuestData(quest, Content.QuestDetails[quest]), Ash);
        await PassAsync(10);
        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.IsNull(ResourceManager.GetWaitingRepeat(Ash, 0));
    }
}
