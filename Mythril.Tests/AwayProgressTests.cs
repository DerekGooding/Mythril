using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using Mythril.Blazor.Services;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>The time that the game clock missed is played when the player comes back.</summary>
[TestClass]
public class AwayProgressTests : BunitTestBase
{
    private Character Ash => ResourceManager.Characters[0];
    private Character Rowan => ResourceManager.Characters[1];
    private Item Gold => Content.Items.All.First(i => i.Name == SandboxContent.Gold);
    private Item Slime => Content.Items.All.First(i => i.Name == SandboxContent.Slime);
    private AwayProgress Away { get; set; } = null!;

    [TestInitialize]
    public void GiveAshAutoQuest()
    {
        Away = new AwayProgress(ResourceManager);
        ResourceManager.UnlockAbility(SandboxContent.Recruit, SandboxContent.AutoQuestI);
        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == SandboxContent.Recruit), Ash, ResourceManager.UnlockedAbilities);
        ResourceManager.SetAutoQuestEnabled(Ash, true);
    }

    private QuestData Quest(string name, int seconds, QuestType type, int cost = 0)
    {
        var quest = Content.Quests.All.First(q => q.Name == name);
        Content.QuestDetails.ByKey[quest] = new QuestDetail(seconds, cost > 0 ? [new(Gold, cost)] : [], [new(Slime, 3)], type);
        var data = new QuestData(quest, Content.QuestDetails[quest]);
        Assert.AreEqual(seconds, ResourceManager.GetTaskDurationSeconds(data, Ash));
        return data;
    }

    private QuestData Hunt(int cost = 0) => Quest(SandboxContent.HuntBats, 30, QuestType.Recurring, cost);

    [TestMethod]
    [DataRow(1, DisplayName = "In one piece")]
    [DataRow(10, DisplayName = "In ten pieces")]
    public async Task TenMinutes_OfAThirtySecondQuest_AreTwentyRuns(int pieces)
    {
        ResourceManager.StartQuest(Hunt(), Ash);
        for (var i = 0; i < pieces; i++) await Away.PlayAsync(600.0 / pieces);

        Assert.AreEqual(60, InventoryManager.GetQuantity(Slime));
        Assert.AreEqual(600, ResourceManager.CurrentTime, 0.01);
        var report = Away.GetReport();
        Assert.AreEqual((600.0, 20), (Math.Round(report.Seconds, 2), report.Finished.Single().Runs));
        Assert.AreEqual(new ItemQuantity(Slime, 60), report.Gained.Single());
        Assert.IsFalse(report.HasRepeatingWorkStopped);
    }

    [TestMethod]
    public async Task Costs_AreStillPaid()
    {
        InventoryManager.Add(Gold, 100);
        ResourceManager.StartQuest(Hunt(cost: 30), Ash);
        await Away.PlayAsync(600);

        Assert.AreEqual(9, InventoryManager.GetQuantity(Slime));
        Assert.AreEqual(10, InventoryManager.GetQuantity(Gold));
    }

    [TestMethod]
    public async Task Magic_StillHasALimit_AndTheRestIsReported()
    {
        var fire = Content.Items.All.First(i => i.Name == SandboxContent.FireI);
        var quest = Content.Quests.All.First(q => q.Name == SandboxContent.HuntBats);
        Content.QuestDetails.ByKey[quest] = new QuestDetail(30, [], [new(fire, 20)], QuestType.Recurring);
        ResourceManager.StartQuest(new QuestData(quest, Content.QuestDetails[quest]), Ash);
        await Away.PlayAsync(90);

        Assert.AreEqual(30, InventoryManager.GetQuantity(fire));
        Assert.AreEqual(new ItemQuantity(fire, 30), Away.GetReport().Lost.Single());
    }

    [TestMethod]
    public async Task RepeatingWork_StopsAfterAnHour_AndGoesOnWhenThePlayerIsBack()
    {
        ResourceManager.StartQuest(Hunt(), Ash);
        await Away.PlayAsync(5 * 3600);
        Assert.AreEqual(360, InventoryManager.GetQuantity(Slime));
        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.IsTrue(Away.GetReport().HasRepeatingWorkStopped);

        // A browser lets a page in the background run for a moment now and then. That is still the same absence.
        ResourceManager.Tick(0.1);
        Away.Tick(0.1);
        await Away.PlayAsync(60);
        Assert.IsEmpty(ResourceManager.ActiveQuests);

        for (var i = 0; i < 30; i++)
        {
            Away.Tick(0.1);
            ResourceManager.Tick(0.1);
        }
        Assert.AreEqual(SandboxContent.HuntBats, ResourceManager.ActiveQuests.Single().Name);
    }

    [TestMethod]
    public async Task OneTimeQuest_FinishesOnce_HoweverLongItTakes_AndItsHeroWaits()
    {
        ResourceManager.StartQuest(Quest(SandboxContent.Prologue, 5000, QuestType.Single), Rowan);
        await Away.PlayAsync(4000);
        Assert.AreEqual(4000, ResourceManager.ActiveQuests.Single().SecondsElapsed, 0.01);

        await Away.PlayAsync(4000);
        Assert.IsTrue(ResourceManager.IsCompleted(SandboxContent.Prologue));
        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.AreEqual(3, InventoryManager.GetQuantity(Slime));
        Assert.AreEqual(1, Away.GetReport().Finished.Single().Runs);
    }

    [TestMethod]
    public async Task LongAbsence_IsOneReport_AndAShortOneTheUsualMessages()
    {
        DashboardViewModel.Assign(Hunt(), Ash);
        await DashboardViewModel.CatchUpAsync(31);
        Assert.IsNull(DashboardViewModel.Away);
        Assert.IsTrue(SnackbarService.TryDequeue(out _));
        while (SnackbarService.TryDequeue(out _)) { }

        await DashboardViewModel.CatchUpAsync(300);
        SnackbarService.TryDequeue(out var summary);
        Assert.AreEqual("You were away for 6 min. Finished: 11x Hunt Bats.", summary!.Message);
        Assert.IsFalse(SnackbarService.TryDequeue(out _));
        Assert.AreEqual(11, DashboardViewModel.Away!.Finished.Single().Runs);
        DashboardViewModel.CloseAway();
        Assert.IsNull(DashboardViewModel.Away);
    }

    [TestMethod]
    public async Task ClosedGame_PlaysTheTimeSinceItWasSaved()
    {
        string? stored = null;
        JSRuntimeMock.Setup(j => j.InvokeAsync<IJSVoidResult>("localStorage.setItem", It.IsAny<object?[]>()))
            .Callback<string, object?[]>((_, args) => stored = args[1]?.ToString()).ReturnsAsync(Mock.Of<IJSVoidResult>());
        JSRuntimeMock.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>())).ReturnsAsync(() => stored!);
        ResourceManager.StartQuest(Hunt(), Ash);
        await DashboardViewModel.SaveAsync();
        var save = System.Text.Json.JsonSerializer.Deserialize<SaveData>(stored!)!;
        save.LastSaveTime = DateTime.Now.AddSeconds(-615);
        stored = System.Text.Json.JsonSerializer.Serialize(save);

        await DashboardViewModel.InitializeAsync();
        await DashboardViewModel.DisposeAsync();

        Assert.AreEqual(60, InventoryManager.GetQuantity(Slime));
        Assert.AreEqual(20, DashboardViewModel.Away!.Finished.Single().Runs);
        Assert.Contains($"\"{Slime.Name}\":60", stored!, "What was played is saved at once.");
    }
}
