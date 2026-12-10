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

    [TestMethod]
    public async Task ToggleTestMode_ResetAndVersionClicks_Work()
    {
        DashboardViewModel.ToggleTestMode();
        Assert.IsTrue(ResourceManager.IsTestMode);

        await DashboardViewModel.OnVersionClickAsync();
        await DashboardViewModel.OnVersionClickAsync();
        await DashboardViewModel.OnVersionClickAsync();
        Assert.IsTrue(AuthService.IsAuthenticated);

        await DashboardViewModel.ResetGameAsync();
        Assert.IsFalse(ResourceManager.IsTestMode);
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
