using System.Text.Json;
using Bunit;
using Microsoft.JSInterop;
using Moq;
using Mythril.Blazor.Services;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>Quests that take all three heroes at once.</summary>
[TestClass]
public class PartyQuestTests : BunitTestBase
{
    private const int TravelSeconds = 20;

    private QuestData Party { get; set; } = null!;
    private Character Ash => ResourceManager.Characters[0];
    private Character Rowan => ResourceManager.Characters[1];
    private Character Wren => ResourceManager.Characters[2];
    private Item Gold => Content.Items.All.First(i => i.Name == SandboxContent.Gold);
    private Item Fire => Content.Items.All.First(i => i.Name == SandboxContent.FireI);

    [TestInitialize]
    public void AddParty()
    {
        SetParty(new ItemQuantity(Gold, 100));
        var start = Content.Locations.All.First(l => l.Name == "Starting Area");
        Content.Locations.Load([start, new Location("Forest", [Party.Quest])]);
        Content.TravelRoutes.Load([new TravelRoute("Starting Area", "Forest", TravelSeconds)]);
        InventoryManager.Add(Gold, 100);
        Raise(Ash, SandboxContent.Strength, 30);
        Raise(Rowan, SandboxContent.Magic, 30);
        Raise(Wren, SandboxContent.Speed, 30);
    }

    private void SetParty(ItemQuantity cost)
    {
        var quest = Content.Quests.All.First(q => q.Name == SandboxContent.HuntGoblins);
        var detail = new QuestDetail(100, [cost], [new(Content.Items.All.First(i => i.Name == SandboxContent.Slime), 5)], QuestType.Single,
            SandboxContent.Strength, new() { [SandboxContent.Strength] = 40, [SandboxContent.Magic] = 40, [SandboxContent.Speed] = 40 }, IsParty: true);
        Content.QuestDetails.ByKey[quest] = detail;
        Party = new QuestData(quest, detail);
    }

    private void Raise(Character hero, string stat, int by) => GameStore.Dispatch(new AddStatBoostAction(hero.Name, stat, by));

    private async Task PassAsync(double seconds)
    {
        ResourceManager.Tick(seconds);
        await ResourceManager.CompleteFinishedTasksAsync();
    }

    /// <summary>Sends everyone and lets them arrive.</summary>
    private async Task GatherAsync()
    {
        foreach (var hero in ResourceManager.Characters) ResourceManager.StartQuest(Party, hero);
        await PassAsync(TravelSeconds + 1);
    }

    private string Presence => string.Join(" ", ResourceManager.Characters.Select(c => ResourceManager.GetPartyPresence(Party, c)));

    [TestMethod]
    public async Task HeroesWalkThereAndWait_AndItStartsWithTheThird()
    {
        ResourceManager.StartQuest(Party, Ash);
        Assert.AreEqual("Travelling Absent Absent", Presence);
        await PassAsync(TravelSeconds + 1);
        ResourceManager.StartQuest(Party, Rowan);
        Assert.AreEqual("Waiting Travelling Absent", Presence);
        Assert.AreEqual("waiting for Rowan and Wren", ResourceManager.DescribeWait(ResourceManager.ActiveQuests.First(q => q.IsWaiting)));
        await PassAsync(500);
        Assert.AreEqual("Waiting Waiting Absent", Presence, "Waiting takes no time off the quest.");
        Assert.AreEqual(100, InventoryManager.GetQuantity(Gold), "The party pays when it starts.");

        ResourceManager.StartQuest(Party, Wren);
        await PassAsync(TravelSeconds + 1);
        Assert.AreEqual("Working Working Working", Presence);
        Assert.AreEqual(0, InventoryManager.GetQuantity(Gold));

        await PassAsync(ResourceManager.ActiveQuests[0].DurationSeconds + 1);
        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.IsTrue(ResourceManager.IsCompleted(Party.Name));
        Assert.AreEqual(5, InventoryManager.GetQuantity(Party.Rewards[0].Item), "The reward comes once.");
        CollectionAssert.AreEqual(new[] { "Forest", "Forest", "Forest" }, ResourceManager.Characters.Select(ResourceManager.GetCharacterLocation).ToArray());
    }

    [TestMethod]
    public void EachHeroCoversTheStatTheyAreBestAt_AndTheSlowestDecidesTheTime()
    {
        Raise(Ash, SandboxContent.Magic, 200);
        Raise(Rowan, SandboxContent.Speed, 100);
        Raise(Wren, SandboxContent.Strength, 60);

        var roles = ResourceManager.GetPartyRoles(Party);

        Assert.AreEqual("Magic Speed Strength", string.Join(" ", roles.Select(r => r.Stat)));
        Assert.IsTrue(roles.All(r => r.IsCovered));
        Assert.AreEqual(TaskScaling.GetQuestSeconds(100, 70), ResourceManager.GetTaskDurationSeconds(Party, Ash));
    }

    [TestMethod]
    public void OneStrongHero_CannotCoverTwoStats()
    {
        Raise(Ash, SandboxContent.Magic, 200);
        Raise(Rowan, SandboxContent.Magic, -30);

        Assert.AreEqual(1, ResourceManager.GetPartyRoles(Party).Count(r => !r.IsCovered));
        ResourceManager.StartQuest(Party, Rowan);
        Assert.IsEmpty(ResourceManager.ActiveQuests, "Rowan covers nothing.");
        DashboardViewModel.Assign(Party, Rowan);
        Assert.IsTrue(SnackbarService.TryDequeue(out var message));
        Assert.AreEqual($"Rowan can't cover any stat that {Party.Name} still needs.", message!.Message);
    }

    [TestMethod]
    public void BusyHero_IsRefused_AndTheOthersKeepTheirPlaces()
    {
        var other = Content.Quests.All.First(q => q.Name == SandboxContent.HuntBats);
        ResourceManager.StartQuest(new QuestData(other, Content.QuestDetails[other]), Rowan);
        DashboardViewModel.Assign(Party, Ash);
        DashboardViewModel.Assign(Party, Rowan);
        DashboardViewModel.Assign(Party, Ash);

        Assert.AreEqual("Travelling Absent Absent", Presence);
        Assert.HasCount(2, ResourceManager.ActiveQuests);
        Assert.IsTrue(SnackbarService.TryDequeue(out var busy));
        Assert.AreEqual("Rowan is busy.", busy!.Message);
        Assert.IsTrue(SnackbarService.TryDequeue(out var joined));
        Assert.AreEqual("Ash has joined already.", joined!.Message);
    }

    [TestMethod]
    public async Task Leaving_WhileTheOthersWait_OnlyFreesThatHero()
    {
        ResourceManager.StartQuest(Party, Ash);
        ResourceManager.StartQuest(Party, Rowan);
        await PassAsync(TravelSeconds + 1);

        ResourceManager.CancelQuest(ResourceManager.ActiveQuests.First(q => q.Character.Name == Ash.Name));

        Assert.AreEqual("Absent Waiting Absent", Presence);
        Assert.AreEqual(100, InventoryManager.GetQuantity(Gold), "Nothing was paid, so nothing comes back.");
    }

    [TestMethod]
    public async Task Stopping_AfterTheStart_StopsEveryone_AndPaysBackOnce()
    {
        await GatherAsync();
        ResourceManager.CancelQuest(ResourceManager.ActiveQuests.First(q => q.Character.Name == Wren.Name));

        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.AreEqual(100, InventoryManager.GetQuantity(Gold));
        Assert.IsTrue(ResourceManager.HasRoomInParty(Party), "They can try again.");
    }

    [TestMethod]
    public async Task WeakerWaitingHero_Stays_AndTheQuestStartsWhenEveryStatIsCoveredAgain()
    {
        ResourceManager.StartQuest(Party, Ash);
        ResourceManager.StartQuest(Party, Rowan);
        ResourceManager.StartQuest(Party, Wren);
        Raise(Rowan, SandboxContent.Magic, -1);
        ResourceManager.ReevaluateActiveQuests(Rowan);
        await PassAsync(TravelSeconds + 1);

        Assert.AreEqual("Waiting Waiting Waiting", Presence);
        Assert.AreEqual("waiting for 40 Magic", ResourceManager.DescribeWait(ResourceManager.ActiveQuests[0]));

        Raise(Rowan, SandboxContent.Magic, 1);
        await PassAsync(0.1);
        Assert.AreEqual("Working Working Working", Presence);
    }

    [TestMethod]
    public async Task SpentCost_KeepsThePartyWaiting_UntilItIsThereAgain()
    {
        foreach (var hero in ResourceManager.Characters) ResourceManager.StartQuest(Party, hero);
        InventoryManager.Remove(Gold, 1);
        await PassAsync(TravelSeconds + 1);
        Assert.AreEqual("waiting for 100 Gold", ResourceManager.DescribeWait(ResourceManager.ActiveQuests[0]));

        InventoryManager.Add(Gold, 1);
        await PassAsync(0.1);
        Assert.AreEqual("Working Working Working", Presence);
        Assert.AreEqual(0, InventoryManager.GetQuantity(Gold));
    }

    [TestMethod]
    public async Task LosingAStat_AfterTheStart_StopsEveryone()
    {
        await GatherAsync();
        QuestStopped? stopped = null;
        ResourceManager.OnQuestStopped += s => stopped = s;

        Raise(Rowan, SandboxContent.Magic, -1);
        ResourceManager.ReevaluateActiveQuests(Rowan);

        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.AreEqual(new QuestStopped(Rowan.Name, Party.Name, SandboxContent.Magic, 40), stopped);
    }

    [TestMethod]
    public async Task PayingWithAnEquippedSpell_DoesNotStopTheQuestItWasPaidFor()
    {
        SetParty(new ItemQuantity(Fire, 10));
        InventoryManager.Add(Fire, 10);
        GameStore.Dispatch(new JunctionMagicAction(Rowan, Content.Stats.All.First(s => s.Name == SandboxContent.Magic), Fire));
        await GatherAsync();

        Raise(Rowan, SandboxContent.Magic, -20);
        ResourceManager.ReevaluateActiveQuests(Rowan);
        Assert.AreEqual("Working Working Working", Presence);
    }

    [TestMethod]
    public async Task FinishedPartyQuest_IsReportedOnce_AndAutoQuestDoesNotRepeatIt()
    {
        var recruit = Content.Cadences.All.First(c => c.Name == SandboxContent.Recruit);
        GameStore.Dispatch(new UnlockAbilityAction($"{SandboxContent.Recruit}:{SandboxContent.AutoQuestI}"));
        JunctionManager.AssignCadence(recruit, Ash, ResourceManager.UnlockedAbilities);
        ResourceManager.SetAutoQuestEnabled(Ash, true);
        await GatherAsync();

        await DashboardViewModel.TickOnceAsync(200);
        await DashboardViewModel.TickOnceAsync(1);

        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.IsTrue(SnackbarService.TryDequeue(out var message));
        Assert.AreEqual($"Completed: {Party.Name} (+5 Slime)", message!.Message);
        Assert.IsFalse(SnackbarService.TryDequeue(out _));
    }

    [TestMethod]
    public async Task HalfGatheredParty_SurvivesSavingAndLoading()
    {
        ResourceManager.StartQuest(Party, Ash);
        await PassAsync(TravelSeconds + 1);
        ResourceManager.StartQuest(Party, Rowan);

        await SaveAndLoadAsync(save => save.LastSaveTime = DateTime.Now.AddHours(-1));
        Assert.AreEqual("Waiting Travelling Absent", Presence);
        await new AwayProgress(ResourceManager).PlayAsync(3600);
        Assert.AreEqual("Waiting Waiting Absent", Presence, "Rowan arrived while the game was closed.");

        ResourceManager.StartQuest(Party, Wren);
        await PassAsync(TravelSeconds + 1);
        await SaveAndLoadAsync();
        var details = RenderComponent<Mythril.Blazor.World.QuestDetails>(p => p.Add(d => d.Quest, Party));
        Assert.IsEmpty(details.FindAll(".missing"), "It is paid for.");
        Assert.AreEqual("Working Working Working", Presence);
        Assert.AreEqual(0, InventoryManager.GetQuantity(Gold));
    }

    // A hero used to do these alone, and to pay on departure.
    [TestMethod]
    public async Task HeroWhoWentAloneInAnOldSave_WaitsForTheOthers_AndGetsTheCostBack()
    {
        InventoryManager.Remove(Gold, 100);
        GameStore.Dispatch(new StartQuestAction(new QuestProgress(new TravelTask("Starting Area", "Forest", TravelSeconds, Party), "", TravelSeconds, Ash)));

        await SaveAndLoadAsync();
        Assert.AreEqual(100, InventoryManager.GetQuantity(Gold));
        await PassAsync(TravelSeconds + 1);
        Assert.AreEqual("Waiting Absent Absent", Presence);
    }

    [TestMethod]
    public async Task HeroWhoFoughtAloneInAnOldSave_MayFinish()
    {
        GameStore.Dispatch(new StartQuestAction(new QuestProgress(Party, "", 100, Ash)));

        await SaveAndLoadAsync();
        Assert.IsFalse(ResourceManager.HasRoomInParty(Party));
        ResourceManager.ReevaluateActiveQuests(Ash);
        await PassAsync(101);

        Assert.IsTrue(ResourceManager.IsCompleted(Party.Name));
        Assert.IsEmpty(ResourceManager.ActiveQuests);
    }

    private async Task SaveAndLoadAsync(Action<SaveData>? change = null)
    {
        var json = "";
        JSRuntimeMock.Setup(j => j.InvokeAsync<Microsoft.JSInterop.Infrastructure.IJSVoidResult>("localStorage.setItem", It.IsAny<object?[]>()))
            .Callback((string _, object?[] args) => json = (string)args[1]!).ReturnsAsync(Mock.Of<Microsoft.JSInterop.Infrastructure.IJSVoidResult>());
        var persistence = new PersistenceService(JSRuntimeMock.Object, ResourceManager, GameStore, Content);
        await persistence.SaveAsync();
        var save = JsonSerializer.Deserialize<SaveData>(json)!;
        change?.Invoke(save);
        JSRuntimeMock.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>())).ReturnsAsync(JsonSerializer.Serialize(save));
        ResourceManager.Initialize();
        await persistence.LoadAsync();
    }

    private static string Id(string testId) => $"[data-testid='{testId}']";

    [TestMethod]
    public void WorldScreen_KeepsThePartyQuestPicked_UntilEveryoneHasJoined()
    {
        JSRuntimeMock.Setup(j => j.InvokeAsync<IJSObjectReference>("import", It.IsAny<object?[]>())).ReturnsAsync(Mock.Of<IJSObjectReference>());
        var screen = RenderComponent<WorldScreen>();
        screen.Find(Id("world-open-locations")).Click();
        screen.Find(Id("world-list-forest")).Click();
        var quest = Id("world-quest-hunt-goblins");
        Assert.Contains("40 Strength: Ash", screen.Find(quest + " " + Id("party-status")).TextContent);

        screen.Find(quest).Click();
        Assert.Contains("Who joins", screen.Find(Id("world-hint")).TextContent);
        screen.Find(Id("world-party-protagonist")).Click();
        Assert.Contains("Who else joins", screen.Find(Id("world-hint")).TextContent);
        Assert.Contains("on the way", screen.Find(Id("party-strength")).TextContent);
        screen.Find(Id("world-party-wifu")).Click();
        Assert.IsFalse(screen.Find(quest).HasAttribute("disabled"));
        screen.Find(Id("world-party-himbo")).Click();

        Assert.IsTrue(screen.Find(quest).HasAttribute("disabled"), "There is no room left.");
        Assert.HasCount(3, ResourceManager.ActiveQuests);
        Assert.Contains("Pick a quest", screen.Find(Id("world-hint")).TextContent);
    }

    [TestMethod]
    public async Task WorldScreen_DroppingAPartyQuest_TakesOneHero()
    {
        JSRuntimeMock.Setup(j => j.InvokeAsync<IJSObjectReference>("import", It.IsAny<object?[]>())).ReturnsAsync(Mock.Of<IJSObjectReference>());
        var screen = RenderComponent<WorldScreen>();
        screen.Find(Id("world-open-locations")).Click();
        screen.Find(Id("world-list-forest")).Click();
        var key = screen.Find("[data-world-pick]").GetAttribute("data-world-pick")!;

        await screen.InvokeAsync(() => screen.Instance.Drop(key, Ash.Name, null));
        Assert.AreEqual("Travelling Absent Absent", Presence);
        Assert.Contains("Pick a quest", screen.Find(Id("world-hint")).TextContent);

        await screen.InvokeAsync(() => PassAsync(TravelSeconds + 1));
        await screen.InvokeAsync(() => DashboardViewModel.CloseStory());
        Assert.Contains("Waiting", screen.Find(Id("world-party-protagonist")).TextContent);
        screen.Find(Id("world-party-protagonist")).Click();
        Assert.AreEqual("waiting for Rowan and Wren", screen.Find(Id("world-wait")).TextContent);
    }
}
