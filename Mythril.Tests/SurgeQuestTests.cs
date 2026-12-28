using Moq;
using Mythril.Blazor.Services;
using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class SurgeQuestTests : BunitTestBase
{
    private QuestData Surge { get; set; } = null!;
    private Character Hero => ResourceManager.Characters[0];
    private SurgeCharges Charges => ResourceManager.GetSurge(Surge)!.Value;

    [TestInitialize]
    public void AddSurge()
    {
        var quest = Content.Quests.All.First(q => q.Name == SandboxContent.BuyPotion);
        var detail = Content.QuestDetails[quest] with { Type = QuestType.Surge, DurationSeconds = 10, RequiredStats = [] };
        Content.QuestDetails.ByKey[quest] = detail;
        Surge = new QuestData(quest, detail);
        InventoryManager.Add(Content.Items.All.First(i => i.Name == SandboxContent.Gold), 100_000);
    }

    private async Task RunAsync()
    {
        ResourceManager.StartQuest(Surge, Hero);
        await ResourceManager.ReceiveRewards(ResourceManager.ActiveQuests.Single());
    }

    [TestMethod]
    public async Task ThreeRuns_ThenAWait_AndChargesComeBackOneByOne()
    {
        Assert.AreEqual(new SurgeCharges(3, 0), Charges);
        for (var left = 2; left >= 0; left--)
        {
            await RunAsync();
            Assert.AreEqual(new SurgeCharges(left, 600), Charges);
        }

        ResourceManager.StartQuest(Surge, Hero);
        Assert.IsEmpty(ResourceManager.ActiveQuests, "There is no charge left.");

        ResourceManager.Tick(100);
        Assert.AreEqual(new SurgeCharges(0, 500), Charges);
        ResourceManager.Tick(500);
        Assert.AreEqual(new SurgeCharges(1, 600), Charges);
        ResourceManager.Tick(5000);
        Assert.AreEqual(new SurgeCharges(3, 0), Charges, "There are never more than three.");
        Assert.IsEmpty(GameStore.State.SurgeRecharge);
    }

    [TestMethod]
    public void WithoutCharges_ThePlayerIsToldWhenTheNextOneIsBack()
    {
        GameStore.Dispatch(new SpendSurgeAction(Surge.Name, 3));
        ResourceManager.Tick(347.5);

        DashboardViewModel.Assign(Surge, Hero);

        Assert.IsTrue(SnackbarService.TryDequeue(out var message));
        Assert.AreEqual($"{Surge.Name} has no charges left. The next one is back in 4:13.", message.Message);
    }

    [TestMethod]
    public void CancelledRun_GivesItsChargeBack()
    {
        ResourceManager.StartQuest(Surge, Hero);
        ResourceManager.Tick(5);
        ResourceManager.CancelQuest(ResourceManager.ActiveQuests.Single());
        Assert.AreEqual(new SurgeCharges(3, 0), Charges);
    }

    [TestMethod]
    public async Task WalkingThere_TakesOneCharge_NotTwo()
    {
        ResourceManager.SetCharacterLocation(Hero, "Forest");
        ResourceManager.StartQuest(Surge, Hero);
        var walk = ResourceManager.ActiveQuests.Single();
        Assert.IsInstanceOfType<TravelTask>(walk.Item);
        Assert.AreEqual(2, Charges.Charges);

        await ResourceManager.ReceiveRewards(walk);
        Assert.AreEqual(Surge.Name, ResourceManager.ActiveQuests.Single().Name);
        Assert.AreEqual(2, Charges.Charges);

        ResourceManager.CancelQuest(ResourceManager.ActiveQuests.Single());
        Assert.AreEqual(3, Charges.Charges);
    }

    [TestMethod]
    public async Task AutoQuest_LeavesTheOtherChargesToThePlayer()
    {
        var recruit = Cadences.All.First(c => c.Name == SandboxContent.Recruit);
        ResourceManager.UnlockAbility(SandboxContent.Recruit, SandboxContent.AutoQuestI);
        JunctionManager.AssignCadence(recruit, Hero, ResourceManager.UnlockedAbilities);
        ResourceManager.SetAutoQuestEnabled(Hero, true);

        await RunAsync();
        ResourceManager.Tick(1);

        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.AreEqual(2, Charges.Charges);
    }

    [TestMethod]
    public async Task ClosedGame_GivesChargesBackToo()
    {
        string? stored = null;
        JSRuntimeMock.Setup(j => j.InvokeAsync<Microsoft.JSInterop.Infrastructure.IJSVoidResult>("localStorage.setItem", It.IsAny<object?[]>()))
            .Callback<string, object?[]>((_, args) => stored = args[1]?.ToString())
            .ReturnsAsync(Mock.Of<Microsoft.JSInterop.Infrastructure.IJSVoidResult>());
        JSRuntimeMock.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>())).ReturnsAsync(() => stored!);
        var persistence = new PersistenceService(JSRuntimeMock.Object, ResourceManager, GameStore, Content);
        GameStore.Dispatch(new SpendSurgeAction(Surge.Name, 3));
        await persistence.SaveAsync();
        var save = System.Text.Json.JsonSerializer.Deserialize<SaveData>(stored!)!;
        save.LastSaveTime = DateTime.Now.AddMinutes(-15);
        stored = System.Text.Json.JsonSerializer.Serialize(save);

        await persistence.LoadAsync();
        await new AwayProgress(ResourceManager).PlayAsync(persistence.SecondsAway);

        Assert.AreEqual(1, Charges.Charges);
        Assert.AreEqual(300, Charges.SecondsToNext, 30);
    }
}
