using Bunit;
using Mythril.Blazor.Components;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>A character's slots can start tasks in the same clock tick, so the start time alone does not identify a task.</summary>
[TestClass]
public class TaskIdentityTests : BunitTestBase
{
    private static readonly DateTime _sameTick = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Local);

    private Character Hero => ResourceManager.Characters[0];
    private int Quantity(string itemName) => InventoryManager.GetQuantity(Content.Items.All.First(i => i.Name == itemName));

    private QuestData QuestTask(string questName)
    {
        var quest = Content.Quests.All.First(q => q.Name == questName);
        return new QuestData(quest, Content.QuestDetails[quest]);
    }

    private QuestProgress StartInSlot(IGameTask task, int slot)
    {
        var progress = new QuestProgress(task, task.Description, 1, Hero, slot) { StartTime = _sameTick, SecondsElapsed = 1 };
        GameStore.Dispatch(new StartQuestAction(progress));
        return progress;
    }

    [TestMethod]
    public async Task TwoSlotsStartedInTheSameTick_EachPayOnce()
    {
        var potion = StartInSlot(QuestTask(SandboxContent.BuyPotion), 0);
        var wood = StartInSlot(QuestTask(SandboxContent.ChopWood), 1);

        await DashboardViewModel.CompleteTaskAsync(potion);
        Assert.AreEqual(1, ResourceManager.ActiveQuests.Single().SlotIndex);
        await DashboardViewModel.CompleteTaskAsync(potion);
        await DashboardViewModel.CompleteTaskAsync(wood);
        await DashboardViewModel.CompleteTaskAsync(wood);

        Assert.AreEqual(1, Quantity(SandboxContent.Potion));
        Assert.AreEqual(2, Quantity(SandboxContent.Wood));
        Assert.IsEmpty(ResourceManager.ActiveQuests);
    }

    [TestMethod]
    public void CancellingOneSlot_LeavesTheOtherStartedInTheSameTick()
    {
        var potion = StartInSlot(QuestTask(SandboxContent.BuyPotion), 0);
        StartInSlot(QuestTask(SandboxContent.ChopWood), 1);

        ResourceManager.CancelQuest(potion);

        Assert.AreEqual(SandboxContent.ChopWood, ResourceManager.ActiveQuests.Single().Name);
        Assert.AreEqual(100, Quantity(SandboxContent.Gold), "Only the cancelled task is refunded.");
    }

    [TestMethod]
    public async Task ArrivingInOneSlot_LeavesTheOtherStartedInTheSameTick()
    {
        var travel = StartInSlot(new TravelTask("Starting Area", "Forest", 1), 0);
        StartInSlot(QuestTask(SandboxContent.ChopWood), 1);

        await DashboardViewModel.CompleteTaskAsync(travel);

        Assert.AreEqual(SandboxContent.ChopWood, ResourceManager.ActiveQuests.Single().Name);
    }

    // The mobile and desktop panels both report a completion. By the time the second one does,
    // auto-quest may already have put the next run in the same slot.
    [TestMethod]
    public async Task ProgressCard_ReportsTheTaskThatFinished_NotItsReplacement()
    {
        var finished = StartInSlot(QuestTask(SandboxContent.ChopWood), 0);
        var next = finished with { StartTime = _sameTick.AddSeconds(5), SecondsElapsed = 0 };
        var reported = new TaskCompletionSource<QuestProgress>();

        var card = RenderComponent<QuestProgressCard>(p => p
            .Add(c => c.QuestProgress, finished)
            .Add(c => c.OnCompletionAnimationEnd, () => reported.TrySetResult(finished)));
        card.SetParametersAndRender(p => p
            .Add(c => c.QuestProgress, next)
            .Add(c => c.OnCompletionAnimationEnd, () => reported.TrySetResult(next)));

        Assert.AreEqual(finished.StartTime, (await reported.Task.WaitAsync(TimeSpan.FromSeconds(10))).StartTime);
    }

    [TestMethod]
    public async Task AutoQuest_OnTheRealPage_PaysOncePerRun()
    {
        ResourceManager.UnlockAbility(SandboxContent.Recruit, SandboxContent.AutoQuestI);
        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == SandboxContent.Recruit), Hero, ResourceManager.UnlockedAbilities);
        ResourceManager.SetAutoQuestEnabled(Hero, true);
        InventoryManager.Add(Content.Items.All.First(i => i.Name == SandboxContent.Gold), 500);
        ResourceManager.StartQuest(QuestTask(SandboxContent.BuyPotion), Hero);
        var home = RenderComponent<Mythril.Blazor.Pages.Home>();
        home.WaitForAssertion(() => Assert.IsGreaterThan(0, Quantity(SandboxContent.Potion)), TimeSpan.FromSeconds(10));
        // The next run needs over three seconds, so a second potion now would be a double payment.
        await Task.Delay(400);
        Assert.AreEqual(1, Quantity(SandboxContent.Potion));
    }
}
