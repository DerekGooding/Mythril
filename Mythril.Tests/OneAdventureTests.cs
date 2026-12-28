using Bunit;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using Mythril.Blazor.Services;
using QuestDetails = Mythril.Blazor.World.QuestDetails;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>A hero can be on one quest that can only be done once. Other slots are for work that repeats.</summary>
[TestClass]
public class OneAdventureTests : BunitTestBase
{
    private Character Ash => ResourceManager.Characters[0];
    private Character Rowan => ResourceManager.Characters[1];
    private IEnumerable<string> WorkOf(Character hero) => ResourceManager.ActiveQuests.Where(q => q.Character.Name == hero.Name).Select(q => q.Name).Order();

    [TestInitialize]
    public void GiveAshThreeSlots()
    {
        ResourceManager.UnlockAbility(SandboxContent.Scholar, SandboxContent.LogisticsII);
        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == SandboxContent.Scholar), Ash, ResourceManager.UnlockedAbilities);
        Assert.AreEqual(3, ResourceManager.GetTaskLimit(Ash));
    }

    private QuestData Quest(string name, QuestType type, bool isParty = false)
    {
        var quest = Content.Quests.All.First(q => q.Name == name);
        Content.QuestDetails.ByKey[quest] = new QuestDetail(100, [], [], type, IsParty: isParty,
            RequiredStats: isParty ? new() { [SandboxContent.Strength] = 5, [SandboxContent.Magic] = 5, [SandboxContent.Speed] = 5 } : null);
        return new QuestData(quest, Content.QuestDetails[quest]);
    }

    private QuestData First => Quest(SandboxContent.Prologue, QuestType.Single);
    private QuestData Second => Quest(SandboxContent.Tutorial, QuestType.Unlock);

    [TestMethod]
    public void SecondAdventure_WaitsForAnotherHero_AndTheMessageSaysWhy()
    {
        DashboardViewModel.Assign(First, Ash);
        DashboardViewModel.Assign(Second, Ash);

        Assert.AreEqual(First.Name, WorkOf(Ash).Single());
        SnackbarService.TryDequeue(out var refusal);
        Assert.Contains($"Ash has to finish {First.Name} first.", refusal!.Message);

        DashboardViewModel.Assign(Second, Rowan);
        Assert.AreEqual(Second.Name, WorkOf(Rowan).Single());
    }

    [TestMethod]
    public void WorkThatRepeats_GoesOnBesideAnAdventure()
    {
        ResourceManager.StartQuest(Quest(SandboxContent.HuntBats, QuestType.Recurring), Ash);
        ResourceManager.StartQuest(First, Ash);
        ResourceManager.StartQuest(Quest(SandboxContent.ChopWood, QuestType.Recurring), Ash);
        Assert.HasCount(3, WorkOf(Ash).ToList());
    }

    [TestMethod]
    public void WayToAnAdventure_AndWaitingForAParty_CountToo()
    {
        Content.Locations.Load([new Location("Starting Area", []), new Location("Forest", [First.Quest])]);
        Content.TravelRoutes.Load([new TravelRoute("Starting Area", "Forest", 20)]);
        ResourceManager.StartQuest(First, Ash);
        Assert.IsInstanceOfType<TravelTask>(ResourceManager.ActiveQuests.Single().Item);
        ResourceManager.StartQuest(Second, Ash);
        Assert.HasCount(1, WorkOf(Ash).ToList());

        ResourceManager.StartQuest(Quest(SandboxContent.HuntGoblins, QuestType.Single, isParty: true), Rowan);
        Assert.IsNotNull(ResourceManager.GetAdventure(Rowan));
        Assert.IsFalse(ResourceManager.IsFreeFor(Second, Rowan));
    }

    [TestMethod]
    public void Card_SaysWhenEveryHeroIsAway()
    {
        ResourceManager.StartQuest(First, Ash);
        ResourceManager.StartQuest(Quest(SandboxContent.HuntGoblins, QuestType.Single), Rowan);
        IRenderedComponent<QuestDetails> Card() => RenderComponent<QuestDetails>(p => p.Add(d => d.Quest, Second));
        Assert.IsEmpty(Card().FindAll("[data-testid='quest-heroes-away']"));

        ResourceManager.StartQuest(Quest(SandboxContent.ChopWood, QuestType.Single), ResourceManager.Characters[2]);
        Assert.HasCount(1, Card().FindAll("[data-testid='quest-heroes-away']"));
    }

    [TestMethod]
    public async Task OldSave_WithTwoAdventuresOfOneHero_FinishesBoth()
    {
        Content.Locations.Load([new Location("Starting Area", [First.Quest]), new Location("Forest", [Second.Quest])]);
        Content.TravelRoutes.Load([new TravelRoute("Starting Area", "Forest", 20)]);
        var onTheWay = new TravelTask("Starting Area", "Forest", 20, Second);
        GameStore.Dispatch(new StartQuestAction(new QuestProgress(First, "", 100, Ash, 0)));
        GameStore.Dispatch(new StartQuestAction(new QuestProgress(onTheWay, "", 20, Ash, 1)));

        string? stored = null;
        JSRuntimeMock.Setup(j => j.InvokeAsync<IJSVoidResult>("localStorage.setItem", It.IsAny<object?[]>()))
            .Callback<string, object?[]>((_, args) => stored = args[1]?.ToString()).ReturnsAsync(Mock.Of<IJSVoidResult>());
        JSRuntimeMock.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>())).ReturnsAsync(() => stored!);
        PersistenceService Persistence() => new(JSRuntimeMock.Object, ResourceManager, GameStore, Content);
        await Persistence().SaveAsync();
        GameStore.Dispatch(new SetStateAction(GameState.Initial));
        await Persistence().LoadAsync();
        Assert.HasCount(2, ResourceManager.ActiveQuests);

        for (var i = 0; i < 10; i++)
        {
            ResourceManager.Tick(50);
            await ResourceManager.CompleteFinishedTasksAsync();
        }
        Assert.IsTrue(ResourceManager.IsCompleted(First.Name));
        Assert.IsTrue(ResourceManager.IsCompleted(Second.Name));
    }
}
