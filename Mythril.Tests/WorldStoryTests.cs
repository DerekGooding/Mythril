using Bunit;
using Microsoft.JSInterop;
using Moq;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>The story, the names of the heroes and surge quests on the world screen.</summary>
[TestClass]
public class WorldStoryTests : BunitTestBase
{
    private IRenderedComponent<WorldScreen> Render()
    {
        JSRuntimeMock.Setup(j => j.InvokeAsync<IJSObjectReference>("import", It.IsAny<object?[]>())).ReturnsAsync(Mock.Of<IJSObjectReference>());
        return RenderComponent<WorldScreen>();
    }

    private static string Id(string testId) => $"[data-testid='{testId}']";

    [TestInitialize]
    public void AddStory() => Content.Story.Load([new Act("The Test", ["It begins."], ["It ends."], null, SandboxContent.Prologue)]);

    [TestMethod]
    public void Story_ShowsItsPictureWhileThereIsOne_AndGoesToTheJournal()
    {
        DashboardViewModel.Story.Restart();
        var screen = Render();
        Assert.Contains("It begins.", screen.Find(Id("story-card")).TextContent);
        Assert.AreEqual("assets/story/the_test_opening.png", screen.Find(Id("story-card") + " img").GetAttribute("src"));
        Assert.IsEmpty(screen.FindAll(Id("names-offer")), "One thing at a time.");

        screen.Find(Id("story-card") + " img").TriggerEvent("onerror", new Microsoft.AspNetCore.Components.Web.ErrorEventArgs());
        Assert.IsEmpty(screen.FindAll(Id("story-card") + " img"));
        Assert.Contains("It begins.", screen.Find(Id("story-card")).TextContent);

        screen.Find(Id("story-close")).Click();
        screen.WaitForAssertion(() => Assert.IsEmpty(screen.FindAll(Id("story-card"))));

        screen.Find(Id("world-open-menu")).Click();
        screen.Find(Id("world-journal")).Click();
        screen.Find(Id("journal-story")).Click();
        Assert.Contains("It begins.", screen.Find(Id("journal")).TextContent);
        Assert.AreEqual("Journal", screen.Find("h2").TextContent);
    }

    [TestMethod]
    public void Menu_SaysThatTheJournalHasSomethingNew_UntilItIsOpened()
    {
        var screen = Render();
        Assert.HasCount(1, screen.FindAll(Id("world-open-menu") + " .world-dot"));
        screen.Find(Id("world-open-menu")).Click();
        Assert.AreEqual("Journal (new)", screen.Find(Id("world-journal")).TextContent.Trim());

        screen.Find(Id("world-journal")).Click();

        Assert.IsFalse(ResourceManager.HasUnseenStory);
        Assert.IsEmpty(screen.FindAll(Id("world-open-menu") + " .world-dot"));
    }

    [TestMethod]
    public void NewGame_OffersToNameTheHeroes_Once()
    {
        var screen = Render();
        Assert.Contains("Ash, Rowan, Wren", screen.Find(Id("names-offer")).TextContent);
        screen.Find(Id("names-offer-open")).Click();
        screen.Find(Id("hero-name-wifu")).Input("Ash");
        screen.Find(Id("hero-names")).Submit();
        Assert.HasCount(1, screen.FindAll(Id("hero-names")), "Two heroes can't share a name, so the form stays.");

        screen.Find(Id("hero-name-wifu")).Input("Juniper");
        screen.Find(Id("hero-names")).Submit();

        screen.WaitForAssertion(() => Assert.IsEmpty(screen.FindAll(Id("names-offer"))));
        Assert.AreEqual("Juniper", screen.Find(Id("world-hero-wifu") + " .world-name").TextContent.Trim());
        Assert.IsFalse(DashboardViewModel.OffersNames);
    }

    [TestMethod]
    public void NamesOffer_EndsAfterTheFirstMinutes()
    {
        Assert.IsTrue(DashboardViewModel.OffersNames);
        ResourceManager.Tick(600);
        Assert.IsFalse(DashboardViewModel.OffersNames);
    }

    [TestMethod]
    public void HeroPanel_RenamesTheHero()
    {
        var screen = Render();
        screen.Find(Id("world-hero-himbo")).Click();
        Assert.AreEqual("Wren", screen.Find("h2").TextContent);
        screen.Find(Id("world-rename")).Click();
        Assert.IsEmpty(screen.FindAll(Id("hero-name-wifu")));
        screen.Find(Id("hero-name-himbo")).Input("Tom");
        screen.Find(Id("hero-names")).Submit();

        screen.WaitForAssertion(() => Assert.AreEqual("Tom", screen.Find("h2").TextContent));
        Assert.IsEmpty(screen.FindAll(Id("hero-names")));
    }

    [TestMethod]
    public async Task SurgeQuest_ShowsItsCharges_AndTheTimeToTheNext()
    {
        var quest = Content.Quests.All.First(q => q.Name == SandboxContent.Prologue);
        var detail = Content.QuestDetails[quest] with { Type = QuestType.Surge };
        Content.QuestDetails.ByKey[quest] = detail;
        var details = RenderComponent<Mythril.Blazor.World.QuestDetails>(p => p.Add(x => x.Quest, new QuestData(quest, detail)));
        Assert.AreEqual("⚡ 3 of 3 charges", details.Find(Id("surge-charges")).TextContent.Trim());

        GameStore.Dispatch(new SpendSurgeAction(quest.Name, 2));
        ResourceManager.Tick(10);
        details.Render();
        Assert.AreEqual("⚡ 1 of 3 charges · next in 9:50", details.Find(Id("surge-charges")).TextContent.Trim());

        // On the map nothing shows the charges, so a screen that only waits for them doesn't have to be drawn again.
        var screen = Render();
        var renders = screen.RenderCount;
        for (var i = 0; i < 3; i++) await DashboardViewModel.TickOnceAsync(1);
        Assert.AreEqual(renders, screen.RenderCount);
    }
}
