using Bunit;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>The screen at the end of the story.</summary>
[TestClass]
public class EndingTests : BunitTestBase
{
    private static string Id(string testId) => $"[data-testid='{testId}']";

    private Quest Last => Content.Quests.All.First(q => q.Name == SandboxContent.Prologue);

    /// <summary>Ash finishes the last quest of the story while the player watches.</summary>
    private async Task<IRenderedComponent<WorldScreen>> FinishAsync()
    {
        Content.Story.Load([new Act("The Test", ["It begins."], ["It ends well."], null, SandboxContent.Prologue, HasSong: true)]);
        DashboardViewModel.Story.Restart();
        DashboardViewModel.CloseStory();
        ResourceManager.StartQuest(new QuestData(Last, Content.QuestDetails[Last]), ResourceManager.Characters[0]);
        var screen = RenderComponent<WorldScreen>();
        for (var i = 0; i < 20 && !ResourceManager.IsCompleted(SandboxContent.Prologue); i++) await DashboardViewModel.TickOnceAsync(1);
        while (DashboardViewModel.Story.Current is { HasSong: false }) DashboardViewModel.CloseStory();
        screen.WaitForAssertion(() => Assert.HasCount(1, screen.FindAll(Id("end-card"))));
        return screen;
    }

    [TestMethod]
    public async Task Ending_StaysUntilItIsClosed_AndTheMenuOpensItAgain()
    {
        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == SandboxContent.Slayer), ResourceManager.Characters[0], ResourceManager.UnlockedAbilities);
        ResourceManager.Tick((7 * 3600) + (12 * 60));
        GameStore.Dispatch(new AddStatBoostAction(ResourceManager.Characters[0].Name, SandboxContent.Strength, 50));
        var screen = await FinishAsync();
        for (var i = 0; i < 100; i++) await DashboardViewModel.TickOnceAsync(1);

        var card = screen.Find(Id("end-card"));
        Assert.Contains("It ends well.", card.TextContent);
        Assert.IsEmpty(screen.FindAll(Id("story-card")), "It is told once.");
        Assert.IsTrue(screen.Find(Id("world-screen")).HasAttribute("inert"));
        Assert.AreEqual("Play time 7 h 12 min", screen.Find(Id("end-time")).TextContent);
        Assert.AreEqual($"Quests 1 of {Content.Quests.All.Length}", screen.Find(Id("end-quests")).TextContent);
        var ash = screen.Find(Id("end-hero-protagonist"));
        Assert.AreEqual(SandboxContent.Slayer, ash.QuerySelector("small")!.TextContent);
        Assert.AreEqual("Strength60", ash.QuerySelector(".best")!.TextContent);

        screen.Find(Id("end-close")).Click();
        screen.WaitForAssertion(() => Assert.IsEmpty(screen.FindAll(Id("end-card"))));
        screen.Find(Id("world-open-menu")).Click();
        screen.Find(Id("world-ending")).Click();
        screen.WaitForAssertion(() => Assert.HasCount(1, screen.FindAll(Id("end-card"))));
        await screen.InvokeAsync(() => screen.Instance.PressKey("Escape"));
        screen.WaitForAssertion(() => Assert.IsEmpty(screen.FindAll(Id("end-card"))));
        Assert.AreEqual("Menu", screen.Find("h2").TextContent);
    }

    [TestMethod]
    public async Task Ending_LeadsToTheJournal()
    {
        var screen = await FinishAsync();
        screen.Find(Id("end-journal")).Click();
        Assert.IsEmpty(screen.FindAll(Id("end-card")));
        Assert.Contains("It ends well.", screen.Find(Id("journal")).TextContent);
    }

    [TestMethod]
    public void Menu_KeepsTheEndingASecret()
    {
        var screen = RenderComponent<WorldScreen>();
        screen.Find(Id("world-open-menu")).Click();
        Assert.IsEmpty(screen.FindAll(Id("world-ending")));
    }
}
