using Bunit;
using Microsoft.JSInterop;
using Moq;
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
    [DataRow(SandboxContent.RekindlingTheSpark, null, DisplayName = "Not available")]
    [DataRow(SandboxContent.Prologue, "Prologue is already in progress.", DisplayName = "In progress")]
    public void AssignQuest_ThatCannotStart_SaysWhy(string quest, string? expected)
    {
        ResourceManager.StartQuest(QuestTask(SandboxContent.Prologue), Hero);

        DashboardViewModel.AssignQuest(quest, ResourceManager.Characters[1].Name);

        Assert.HasCount(1, ResourceManager.ActiveQuests);
        Assert.AreEqual(expected, SnackbarService.TryDequeue(out var message) ? message.Message : null);
    }

    [TestMethod]
    public void Home_ShowsTheWorldOnlyWhenAsked()
    {
        var home = RenderComponent<Mythril.Blazor.Pages.Home>();
        Assert.IsEmpty(home.FindAll("[data-testid='world-screen']"));
        Assert.IsNotEmpty(home.FindAll("[data-testid='locations-tab']"));
    }
}
