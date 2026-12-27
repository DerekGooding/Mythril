using Bunit;
using Microsoft.JSInterop;
using Moq;
using Mythril.Blazor.Services;
using Mythril.Blazor.ViewModels;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>The checklist of what a pinned quest or ability needs.</summary>
[TestClass]
public class PinnedGoalTests : BunitTestBase
{
    private Item Gold => Content.Items.All.First(i => i.Name == SandboxContent.Gold);
    private Character Ash => ResourceManager.Characters[0];
    private Character Rowan => ResourceManager.Characters[1];
    private PinnedGoal Pinned => ResourceManager.GetPinnedGoals().Single();

    private QuestData Quest(string name, int gold = 0, bool isParty = false, params (string Stat, int Value)[] stats)
    {
        var quest = Content.Quests.All.First(q => q.Name == name);
        var detail = new QuestDetail(10, gold > 0 ? [new(Gold, gold)] : [], [], QuestType.Single, SandboxContent.Strength, stats.ToDictionary(s => s.Stat, s => s.Value), IsParty: isParty);
        Content.QuestDetails.ByKey[quest] = detail;
        return new QuestData(quest, detail);
    }

    private void Raise(Character hero, string stat, int by) => GameStore.Dispatch(new AddStatBoostAction(hero.Name, stat, by));

    private int ReadyNotices => DashboardViewModel.Notices.Spoken.Count(s => s.Message.StartsWith("You have all that"));

    [TestMethod]
    public void Needs_AreMetOneByOne()
    {
        ResourceManager.ToggleGoalPin(Quest(SandboxContent.Prologue, 20, stats: (SandboxContent.Strength, 25)));
        InventoryManager.Add(Gold, 19);
        Assert.IsFalse(Pinned.Needs[0].IsMet);

        InventoryManager.Add(Gold, 1);
        Assert.IsTrue(Pinned.Needs[0].IsMet);
        Assert.IsFalse(Pinned.IsReady);

        Raise(Rowan, SandboxContent.Strength, 15);
        Assert.IsTrue(Pinned.IsReady);
        Assert.AreEqual(Rowan, Pinned.Needs[1].Hero);
    }

    [TestMethod]
    public void TwoStatsOfTwoHeroes_DontMakeAQuestForOneReady()
    {
        var quest = Quest(SandboxContent.Prologue, stats: [(SandboxContent.Strength, 25), (SandboxContent.Magic, 25)]);
        ResourceManager.ToggleGoalPin(quest);
        Raise(Ash, SandboxContent.Strength, 20);
        Raise(Rowan, SandboxContent.Magic, 15);

        Assert.IsFalse(Pinned.IsReady);
        Assert.IsFalse(ResourceManager.Characters.Any(c => ResourceManager.MeetsRequirements(quest, c)));
        Assert.AreEqual(1, Pinned.Needs.Select(n => n.Hero).Distinct().Count());

        Raise(Ash, SandboxContent.Magic, 15);
        Assert.IsTrue(Pinned.IsReady);
        Assert.IsTrue(ResourceManager.MeetsRequirements(quest, Ash));
    }

    [TestMethod]
    public void PartyQuest_ListsWhoCoversWhat()
    {
        ResourceManager.ToggleGoalPin(Quest(SandboxContent.Prologue, stats: [(SandboxContent.Strength, 40), (SandboxContent.Magic, 40), (SandboxContent.Speed, 40)], isParty: true));
        Raise(Ash, SandboxContent.Strength, 30);
        Raise(Rowan, SandboxContent.Magic, 30);

        Assert.AreEqual(2, Pinned.Needs.Count(n => n.IsMet));
        Assert.AreEqual(Rowan, Pinned.Needs.Single(n => n.Name == SandboxContent.Magic).Hero);
    }

    [TestMethod]
    public async Task StartedQuest_IsUnderWay_AndItsPinGoesWhenItIsDone()
    {
        var quest = Quest(SandboxContent.Prologue, 20);
        InventoryManager.Add(Gold, 20);
        ResourceManager.ToggleGoalPin(quest);
        ResourceManager.StartQuest(quest, Ash);
        Assert.IsTrue(Pinned.IsUnderWay);
        Assert.IsFalse(Pinned.IsReady);

        ResourceManager.Tick(100);
        await ResourceManager.CompleteFinishedTasksAsync();
        ResourceManager.Tick(100);
        await ResourceManager.CompleteFinishedTasksAsync();
        Assert.IsEmpty(GameStore.State.PinnedGoals);
    }

    [TestMethod]
    public void LearnedAbility_LosesItsPin()
    {
        var unlock = Cadences.All.First(c => c.Name == SandboxContent.Student).Abilities[1];
        ResourceManager.ToggleGoalPin(unlock);
        Assert.AreEqual(unlock.Name, Pinned.Task.Name);

        ResourceManager.UnlockAbility(SandboxContent.Student, unlock.Name);
        Assert.IsEmpty(GameStore.State.PinnedGoals);
    }

    [TestMethod]
    public async Task Ready_IsToldOnceForEachPin()
    {
        DashboardViewModel.Notices.Clear();
        SnackbarService.GiveTo(DashboardViewModel.Notices.Add);
        DashboardViewModel.TogglePin(Quest(SandboxContent.Prologue, 20));
        await DashboardViewModel.TickOnceAsync(0.1);
        Assert.AreEqual(0, ReadyNotices);

        InventoryManager.Add(Gold, 20);
        await DashboardViewModel.TickOnceAsync(0.1);
        Assert.AreEqual(1, ReadyNotices);
        Assert.AreEqual(SandboxContent.Prologue, DashboardViewModel.Notices.Banner!.Notice.Text);

        // Repeated tasks can spend and earn the same item all the time.
        InventoryManager.Remove(Gold, 5);
        await DashboardViewModel.TickOnceAsync(0.1);
        InventoryManager.Add(Gold, 5);
        await DashboardViewModel.TickOnceAsync(0.1);
        Assert.AreEqual(1, ReadyNotices);
    }

    [TestMethod]
    public async Task WhatIsReadyWhenItIsPinned_IsNoNews()
    {
        DashboardViewModel.Notices.Clear();
        SnackbarService.GiveTo(DashboardViewModel.Notices.Add);
        InventoryManager.Add(Gold, 20);
        DashboardViewModel.TogglePin(Quest(SandboxContent.Prologue, 20));
        await DashboardViewModel.TickOnceAsync(0.1);
        Assert.AreEqual(0, ReadyNotices);
    }

    [TestMethod]
    public void OneMorePinThanFits_IsRefused()
    {
        string[] quests = [SandboxContent.Prologue, SandboxContent.Tutorial, SandboxContent.ChopWood, SandboxContent.HuntBats];
        Assert.AreSequenceEqual(new[] { true, true, true, false }, quests.Select(q => ResourceManager.ToggleGoalPin(Quest(q, 5))));
        Assert.HasCount(ResourceManager.MostPinnedGoals, GameStore.State.PinnedGoals);
    }

    [TestMethod]
    public async Task Pins_AreSaved_AndUnknownOnesAreLeftOut()
    {
        string? stored = null;
        JSRuntimeMock.Setup(j => j.InvokeAsync<Microsoft.JSInterop.Infrastructure.IJSVoidResult>("localStorage.setItem", It.IsAny<object?[]>()))
            .Callback<string, object?[]>((_, args) => stored = args[1]?.ToString()).ReturnsAsync(Mock.Of<Microsoft.JSInterop.Infrastructure.IJSVoidResult>());
        JSRuntimeMock.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>())).ReturnsAsync(() => stored!);
        PersistenceService Persistence() => new(JSRuntimeMock.Object, ResourceManager, GameStore, Content);
        ResourceManager.ToggleGoalPin(Quest(SandboxContent.Prologue, 20));
        GameStore.Dispatch(new ToggleGoalPinAction("quest:No such quest"));

        await Persistence().SaveAsync();
        GameStore.Dispatch(new SetStateAction(GameState.Initial));
        await Persistence().LoadAsync();

        Assert.AreEqual(SandboxContent.Prologue, Pinned.Task.Name);

        stored = stored!.Replace("\"PinnedGoals\"", "\"NotYetKnown\"");
        await Persistence().LoadAsync();
        Assert.IsEmpty(ResourceManager.GetPinnedGoals(), "A save from before there were pins.");
    }

    [TestMethod]
    public void Checklist_TicksWhatIsThere_AndCanBeFoldedAndUnpinned()
    {
        ResourceManager.ToggleGoalPin(Quest(SandboxContent.Prologue, 20, stats: (SandboxContent.Strength, 5)));
        var list = RenderComponent<PinnedGoals>(p => p.Add(l => l.Goals, ResourceManager.GetPinnedGoals()));
        Assert.AreEqual("1/2", list.Find("[data-testid='pinned-state-prologue']").TextContent);
        Assert.HasCount(1, list.FindAll(".met"));
        StringAssert.Contains(list.Find("[data-testid='pinned-need']").TextContent, "0/20 Gold");

        list.Find("[data-testid='pins-fold']").Click();
        Assert.IsNotEmpty(list.FindAll(".pins.folded"));

        list.Find("[data-testid='unpin-prologue']").Click();
        Assert.IsEmpty(ResourceManager.GetPinnedGoals());
    }

    [TestMethod]
    public void PinButton_IsOnlyOnWhatNeedsSomething()
    {
        Assert.IsEmpty(RenderComponent<PinButton>(p => p.Add(b => b.Goal, Quest(SandboxContent.Prologue))).FindAll("button"));

        var button = RenderComponent<PinButton>(p => p.Add(b => b.Goal, Quest(SandboxContent.Tutorial, 5))).Find("button");
        button.Click();
        Assert.IsTrue(ResourceManager.GetPinnedGoals().Any(g => g.Task.Name == SandboxContent.Tutorial));
    }
}
