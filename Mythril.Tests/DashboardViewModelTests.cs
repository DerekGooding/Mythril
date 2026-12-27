using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class DashboardViewModelTests : BunitTestBase
{
    [TestMethod]
    public void HandleKeyDown_SwitchesTabsAndTogglesHelp()
    {
        DashboardViewModel.HandleKeyDown("2");
        Assert.AreEqual("cadence", ResourceManager.ActiveTab);

        DashboardViewModel.HandleKeyDown("3");
        Assert.AreEqual("workshop", ResourceManager.ActiveTab);

        DashboardViewModel.HandleKeyDown("1");
        Assert.AreEqual("hand", ResourceManager.ActiveTab);

        Assert.IsFalse(DashboardViewModel.ShowHelp);
        DashboardViewModel.HandleKeyDown("?");
        Assert.IsTrue(DashboardViewModel.ShowHelp);

        DashboardViewModel.CloseHelp();
        Assert.IsFalse(DashboardViewModel.ShowHelp);
    }

    [TestMethod]
    public void SelectTab_ClearsUnseenFlags()
    {
        ResourceManager.HasUnseenCadence = true;
        DashboardViewModel.SelectTab("cadence");
        Assert.IsFalse(ResourceManager.HasUnseenCadence);

        ResourceManager.HasUnseenWorkshop = true;
        DashboardViewModel.SelectTab("workshop");
        Assert.IsFalse(ResourceManager.HasUnseenWorkshop);
    }

    [TestMethod]
    public void HandleDrop_AssignsCadenceAndStartsQuest()
    {
        var hero = ResourceManager.Characters[0];
        var recruit = Cadences.All.First(c => c.Name == SandboxContent.Recruit);
        DashboardViewModel.HandleDrop(recruit, hero);
        Assert.Contains(recruit, JunctionManager.CurrentlyAssigned(hero));

        var prologue = Content.Quests.All.First(q => q.Name == SandboxContent.Prologue);
        var questData = new QuestData(prologue, Content.QuestDetails[prologue]);
        DashboardViewModel.HandleDrop(questData, hero);
        Assert.HasCount(1, ResourceManager.ActiveQuests);

        DashboardViewModel.UnassignCadence(recruit);
        Assert.IsFalse(JunctionManager.CurrentlyAssigned(hero).Any());
    }

    [TestMethod]
    public async Task TickOnceAndCompleteTask_UpdatesStateAndNotifies()
    {
        var hero = ResourceManager.Characters[0];
        var prologue = Content.Quests.All.First(q => q.Name == SandboxContent.Prologue);
        var questData = new QuestData(prologue, Content.QuestDetails[prologue]);
        ResourceManager.StartQuest(questData, hero);

        var notified = false;
        DashboardViewModel.OnChanged += () => notified = true;

        await DashboardViewModel.TickOnceAsync(1.5);
        Assert.IsTrue(notified);
        Assert.AreEqual(1.5, ResourceManager.ActiveQuests[0].SecondsElapsed);

        await DashboardViewModel.CompleteTaskAsync(ResourceManager.ActiveQuests[0]);
        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.IsTrue(ResourceManager.IsCompleted(SandboxContent.Prologue));
    }

    // Home renders the party panel twice (mobile and desktop), and each one reports the completion.
    [TestMethod]
    public async Task CompleteTask_ReportedTwice_PaysRewardsOnce()
    {
        var quest = Content.Quests.All.First(q => Content.QuestDetails[q] is { Requirements.Length: 0, Rewards.Length: > 0 });
        var questData = new QuestData(quest, Content.QuestDetails[quest]);
        var reward = questData.Rewards[0];
        var before = InventoryManager.GetQuantity(reward.Item);
        ResourceManager.StartQuest(questData, ResourceManager.Characters[0]);
        var progress = ResourceManager.ActiveQuests[0];

        await DashboardViewModel.CompleteTaskAsync(progress);
        await DashboardViewModel.CompleteTaskAsync(progress);

        Assert.AreEqual(before + reward.Quantity, InventoryManager.GetQuantity(reward.Item));
    }

    [TestMethod]
    public async Task ToggleTestMode_ResetAndVersionClicks_Work()
    {
        DashboardViewModel.ToggleTestMode();
        Assert.IsTrue(ResourceManager.IsTestMode);

        await DashboardViewModel.OnVersionClickAsync();
        await DashboardViewModel.OnVersionClickAsync();
        await DashboardViewModel.OnVersionClickAsync();
        Assert.IsTrue(AuthService.IsAuthenticated);

        SnackbarService.Show("Stale 1", "info");
        SnackbarService.Show("Stale 2", "warning");

        await DashboardViewModel.ResetGameAsync();
        Assert.IsFalse(ResourceManager.IsTestMode);

        Assert.IsTrue(SnackbarService.TryDequeue(out var first));
        Assert.AreEqual("Game Reset", first.Message);
        Assert.IsFalse(SnackbarService.TryDequeue(out _), "Backlogged snackbars should be cleared on reset.");
    }

    [TestMethod]
    public void HiddenCadenceRules_MatchesThresholds()
    {
        var eligible = HiddenCadenceRules.GetEligibleCadences(stat => stat is "Strength" or "Speed" ? 100 : 10).ToList();
        Assert.Contains("Geologist", eligible);
        Assert.Contains("Tide-Caller", eligible);
        Assert.Contains("Slayer", eligible);
        Assert.DoesNotContain("Scholar", eligible);
    }
}
