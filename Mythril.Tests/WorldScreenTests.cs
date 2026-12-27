using Bunit;
using Microsoft.JSInterop;
using Moq;
using Mythril.Blazor.Components;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class WorldScreenTests : BunitTestBase
{
    private Character Hero => ResourceManager.Characters[0];

    private QuestData QuestTask(string questName)
    {
        var quest = Content.Quests.All.First(q => q.Name == questName);
        return new QuestData(quest, Content.QuestDetails[quest]);
    }

    [TestMethod]
    public void SnapshotKey_IgnoresProgressButNotTaskChanges()
    {
        var idle = WorldSnapshot.Create(ResourceManager, null).Key;
        ResourceManager.StartQuest(QuestTask(SandboxContent.Prologue), Hero);
        var started = WorldSnapshot.Create(ResourceManager, null).Key;
        ResourceManager.Tick(1);
        var later = WorldSnapshot.Create(ResourceManager, null).Key;
        ResourceManager.Tick(4);
        var finished = WorldSnapshot.Create(ResourceManager, null).Key;

        Assert.AreNotEqual(idle, started);
        Assert.AreEqual(started, later);
        Assert.AreNotEqual(later, finished);
    }

    [TestMethod]
    public void Snapshot_HasTheCadencesThatDecideAnOutfit()
    {
        var before = WorldSnapshot.Create(ResourceManager, null);
        Assert.IsEmpty(before.Heroes[0].Cadences);

        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == SandboxContent.Weaver), Hero, ResourceManager.UnlockedAbilities);

        var after = WorldSnapshot.Create(ResourceManager, null);
        CollectionAssert.AreEqual(new[] { SandboxContent.Weaver }, after.Heroes[0].Cadences);
        Assert.AreNotEqual(before.Key, after.Key, "The hero changes clothes at once.");
    }

    [TestMethod]
    public void Snapshot_ShowsTheJourneyBeforeOtherTasks()
    {
        ResourceManager.UnlockAbility(SandboxContent.Weaver, SandboxContent.LogisticsI);
        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == SandboxContent.Weaver), Hero, ResourceManager.UnlockedAbilities);
        ResourceManager.StartQuest(QuestTask(SandboxContent.HuntGoblins), Hero);
        ResourceManager.StartQuest(QuestTask(SandboxContent.ChopWood), Hero);

        var hero = WorldSnapshot.Create(ResourceManager, null).Heroes[0];

        Assert.AreEqual("Forest", hero.Task!.To);
        Assert.AreEqual(SandboxContent.ChopWood, hero.Task.Name);
        Assert.AreEqual("Walking to Forest", hero.Status);
    }

    [TestMethod]
    public void Place_HasItsColoursOnceItsStoryIsDone()
    {
        var place = ResourceManager.UsableLocations.First(l => l.AllQuests.Any(q => q.Name == SandboxContent.Prologue));
        var story = QuestTask(SandboxContent.Prologue).Quest;
        bool IsRestored() => WorldSnapshot.Create(ResourceManager, place.Name).IsRestored;
        Assert.IsTrue(IsRestored(), "A place without a story is always in colour.");

        Content.QuestDetails.ByKey[story] = Content.QuestDetails[story] with { Story = "It begins." };
        var before = WorldSnapshot.Create(ResourceManager, place.Name);
        Assert.IsFalse(before.IsRestored);
        Assert.IsTrue(WorldSnapshot.Create(ResourceManager, null).IsRestored, "The map is always in colour.");

        Content.QuestDetails.ByKey[story] = Content.QuestDetails[story] with { Type = QuestType.Recurring };
        Assert.IsTrue(IsRestored(), "Only one-time quests can finish a story.");
        Content.QuestDetails.ByKey[story] = Content.QuestDetails[story] with { Type = QuestType.Single };

        GameStore.Dispatch(new CompleteQuestAction(story));
        Assert.IsTrue(IsRestored());
        Assert.AreNotEqual(before.Key, WorldSnapshot.Create(ResourceManager, place.Name).Key);
    }

    [TestMethod]
    public async Task Screen_RendersOnlyWhenATaskChanges_AndStopsItsCanvas()
    {
        var canvas = new Mock<IJSObjectReference>();
        JSRuntimeMock.Setup(j => j.InvokeAsync<IJSObjectReference>("import", It.IsAny<object?[]>())).ReturnsAsync(canvas.Object);
        ResourceManager.StartQuest(QuestTask(SandboxContent.Prologue), Hero);
        var screen = RenderComponent<WorldScreen>();
        var renders = screen.RenderCount;

        for (var i = 0; i < 4; i++) await DashboardViewModel.TickOnceAsync(1);
        Assert.AreEqual(renders, screen.RenderCount);
        await DashboardViewModel.TickOnceAsync(1);
        Assert.AreEqual(renders + 1, screen.RenderCount, "The task finished.");

        await screen.Instance.DisposeAsync();
        Assert.IsTrue(canvas.Invocations.Any(i => i.Arguments[0] is "stop"));
    }

    [TestMethod]
    public async Task FinishedQuest_SaysWhatItBroughtAndOpened()
    {
        ResourceManager.StartQuest(QuestTask(SandboxContent.Prologue), Hero);
        for (var i = 0; i < 20 && ResourceManager.ActiveQuests.Count > 0; i++) await DashboardViewModel.TickOnceAsync(1);

        var opened = ResourceManager.UsableLocations.Where(l => l.Quests.Any()).Select(l => l.Name).ToList();
        var message = Answer!;
        Assert.StartsWith("Completed: Prologue", message);
        foreach (var name in opened.Where(n => n != "Starting Area")) Assert.Contains($"new location {name}", message);
        foreach (var (item, amount) in GameStore.State.Inventory.Where(i => i.Value > 0)) Assert.Contains($"+{amount} {item}", message);
    }

    [TestMethod]
    public void Location_WithoutAnyQuestYet_StaysClosed_AndIsNotAnnounced()
    {
        var location = ResourceManager.UsableLocations.First(l => l.Quests.Any());
        Assert.Contains(location.Name, WorldSnapshot.Create(ResourceManager, null).Unlocked);
        Assert.IsTrue(ResourceManager.HasAnyUnseenLocation);
        foreach (var usable in ResourceManager.UsableLocations.Where(l => l.Quests.Any())) ResourceManager.MarkLocationAsSeen(usable);
        Assert.IsFalse(ResourceManager.HasAnyUnseenLocation);
    }

    private string? Answer => SnackbarService.TryDequeue(out var message) ? message.Message : null;

    [TestMethod]
    public void Assign_ThatCannotStart_SaysWhy()
    {
        ResourceManager.StartQuest(QuestTask(SandboxContent.Prologue), Hero);
        var other = ResourceManager.Characters[1];
        var recipe = Content.Refinements.ByKey.First();
        var refinement = new RefinementData(recipe.Key, recipe.Value.Recipes.First().Key, recipe.Value.Recipes.First().Value);

        DashboardViewModel.Assign(QuestTask(SandboxContent.Prologue), other);
        Assert.AreEqual("Prologue is already in progress.", Answer);
        DashboardViewModel.Assign(QuestTask(SandboxContent.ChopWood), Hero);
        Assert.AreEqual($"{ResourceManager.GetHeroName(Hero)} is busy.", Answer);
        DashboardViewModel.Assign(QuestTask(SandboxContent.RekindlingTheSpark), other);
        Assert.AreEqual("Rekindling the Spark needs 10 Iron Ore.", Answer);
        DashboardViewModel.Assign(refinement, other);
        Assert.AreEqual($"{ResourceManager.GetHeroName(other)} needs a cadence with {recipe.Key.Name}.", Answer);

        Assert.HasCount(1, ResourceManager.ActiveQuests);
    }

    [TestMethod]
    public void CancelTask_RefundsOnce_AndNotAfterTheTaskFinished()
    {
        InventoryManager.Add(Content.Items.All.First(i => i.Name == SandboxContent.Gold), 100);
        int Gold() => InventoryManager.GetQuantity(Content.Items.All.First(i => i.Name == SandboxContent.Gold));
        DashboardViewModel.Assign(QuestTask(SandboxContent.BuyPotion), Hero);
        var task = ResourceManager.ActiveQuests.Single();
        Assert.AreEqual(0, Gold());

        DashboardViewModel.CancelTask(task);
        DashboardViewModel.CancelTask(task);
        Assert.AreEqual(100, Gold());
        Assert.IsEmpty(ResourceManager.ActiveQuests);

        DashboardViewModel.Assign(QuestTask(SandboxContent.BuyPotion), Hero);
        ResourceManager.Tick(1);
        DashboardViewModel.CancelTask(ResourceManager.ActiveQuests.Single());
        Assert.HasCount(1, ResourceManager.ActiveQuests);
        Assert.AreEqual(0, Gold());
    }

    [TestMethod]
    public void Junction_NeedsACadenceThatJunctionsTheStat()
    {
        var fire = Content.Items.All.First(i => i.Name == SandboxContent.FireI);
        InventoryManager.Add(fire, 10);

        DashboardViewModel.Junction(Hero, SandboxContent.Strength, fire);
        Assert.AreEqual($"{ResourceManager.GetHeroName(Hero)} needs a cadence that junctions Strength.", Answer);
        Assert.IsEmpty(JunctionManager.Junctions);

        ResourceManager.UnlockAbility(SandboxContent.Recruit, SandboxContent.JStr);
        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == SandboxContent.Recruit), Hero, ResourceManager.UnlockedAbilities);
        DashboardViewModel.Junction(Hero, SandboxContent.Strength, fire);
        Assert.HasCount(1, JunctionManager.Junctions);
    }

    [TestMethod]
    public void OldScreen_PinsWithControlClick_AndShowsNoPickButtons()
    {
        var item = RenderComponent<InventoryItem>(p => p.Add(x => x.Item, new ItemQuantity(Content.Items.All[0], 1)));
        item.Find(".inventory-item").Click();
        Assert.IsFalse(InventoryManager.IsPinned(Content.Items.All[0].Name));
        item.Find(".inventory-item").Click(ctrlKey: true);
        Assert.IsTrue(InventoryManager.IsPinned(Content.Items.All[0].Name));

        var cadences = RenderComponent<CadencePanel>(p => p.Add(x => x.UnlockedCadences, Cadences.All));
        Assert.IsEmpty(cadences.FindAll("[data-world-grip]"));
        Assert.IsNotEmpty(cadences.FindAll("[draggable='true']"));
    }

    [TestMethod]
    public void Home_ShowsTheWorld_UnlessTheOldScreenIsAskedFor()
    {
        var home = RenderComponent<Mythril.Blazor.Pages.Home>();
        Assert.IsNotEmpty(home.FindAll("[data-testid='world-screen']"));

        home = RenderOldScreen();
        Assert.IsEmpty(home.FindAll("[data-testid='world-screen']"));
        Assert.IsNotEmpty(home.FindAll("[data-testid='locations-tab']"));
    }
}
