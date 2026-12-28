using Bunit;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>The card that says what happened while the player was away.</summary>
[TestClass]
public class AwayCardTests : BunitTestBase
{
    private static string Id(string testId) => $"[data-testid='{testId}']";

    private Character Ash => ResourceManager.Characters[0];
    private Item Item(string name) => Content.Items.All.First(i => i.Name == name);

    private QuestData Quest(string name, int seconds, QuestType type, ItemQuantity[] costs, ItemQuantity[] rewards)
    {
        var quest = Content.Quests.All.First(q => q.Name == name);
        return new(quest, Content.QuestDetails.ByKey[quest] = new QuestDetail(seconds, costs, rewards, type));
    }

    [TestInitialize]
    public void GiveAshAutoQuest()
    {
        ResourceManager.UnlockAbility(SandboxContent.Recruit, SandboxContent.AutoQuestI);
        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == SandboxContent.Recruit), Ash, ResourceManager.UnlockedAbilities);
        ResourceManager.SetAutoQuestEnabled(Ash, true);
    }

    [TestMethod]
    public async Task LongAbsence_ShowsWhatEachHeroDid_UntilItIsClosed()
    {
        InventoryManager.Add(Item(SandboxContent.Gold), 5000);
        ResourceManager.StartQuest(Quest(SandboxContent.HuntBats, 30, QuestType.Recurring, [new(Item(SandboxContent.Gold), 10)],
            [new(Item(SandboxContent.Slime), 30), new(Item(SandboxContent.FireI), 1)]), Ash);
        ResourceManager.StartQuest(Quest(SandboxContent.Prologue, 5000, QuestType.Single, [], []), ResourceManager.Characters[1]);
        var screen = RenderComponent<WorldScreen>();
        await DashboardViewModel.CatchUpAsync((7 * 3600) + (42 * 60));

        screen.WaitForAssertion(() => Assert.AreEqual("Away 7 h 42 min, worked 1 h", screen.Find(Id("away-time")).TextContent));
        Assert.IsEmpty(DashboardViewModel.Notices.Spoken.Where(s => s.Message.Contains("away")), "The card says it all.");
        Assert.EndsWith("120 × Hunt Bats", screen.Find(Id("away-hero-protagonist")).TextContent.Trim());
        Assert.EndsWith("Prologue", screen.Find(Id("away-hero-wifu")).TextContent.Trim());
        Assert.EndsWith("Rested", screen.Find(Id("away-hero-himbo")).TextContent.Trim());
        string Good(string name) => screen.FindAll(Id("away-goods") + " li").Single(l => l.GetAttribute("title") == name).TextContent.Trim();
        Assert.EndsWith("+3,600", Good(SandboxContent.Slime));
        Assert.EndsWith("−1,190", Good(SandboxContent.Gold));
        Assert.EndsWith("30 full", Good(SandboxContent.FireI));
        Assert.Contains("Finished: Prologue", screen.Find(Id("away-card")).TextContent);
        Assert.IsTrue(screen.Find(Id("world-screen")).HasAttribute("inert"), "Nothing behind the card can be used.");

        screen.Find(Id("away-close")).Click();
        screen.WaitForAssertion(() => Assert.IsEmpty(screen.FindAll(Id("away-card"))));
        Assert.IsFalse(screen.Find(Id("world-screen")).HasAttribute("inert"));
    }

    [TestMethod]
    public async Task Escape_ClosesTheCard_BeforeAnythingElse()
    {
        ResourceManager.StartQuest(Quest(SandboxContent.HuntBats, 30, QuestType.Recurring, [], []), Ash);
        var screen = RenderComponent<WorldScreen>();
        screen.Find(Id("world-open-menu")).Click();
        await DashboardViewModel.CatchUpAsync(600);
        screen.WaitForAssertion(() => Assert.AreEqual("Away 10 min", screen.Find(Id("away-time")).TextContent));

        await screen.InvokeAsync(() => screen.Instance.PressKey("1"));
        await screen.InvokeAsync(() => screen.Instance.PressKey("Escape"));
        screen.WaitForAssertion(() => Assert.IsEmpty(screen.FindAll(Id("away-card"))));
        Assert.AreEqual("Menu", screen.Find("h2").TextContent);
    }

    [TestMethod]
    public async Task ANoteAboutTheGame_ComesBeforeTheCard()
    {
        var screen = RenderComponent<WorldScreen>();
        await screen.InvokeAsync(() => GameStore.Dispatch(new SetStateAction(GameStore.State with { HasSeenPaceNote = false, HasSeenSpellNote = false })));
        ResourceManager.StartQuest(Quest(SandboxContent.HuntBats, 30, QuestType.Recurring, [], []), Ash);
        await DashboardViewModel.CatchUpAsync(600);

        await screen.InvokeAsync(DashboardViewModel.ClosePaceNoteAsync);
        await screen.InvokeAsync(() => screen.Instance.PressKey("Escape"));
        Assert.IsEmpty(screen.FindAll(Id("away-card")));
        Assert.IsTrue(screen.Find(Id("world-screen")).HasAttribute("inert"), "Nothing behind the note can be used.");

        await screen.InvokeAsync(DashboardViewModel.CloseSpellNoteAsync);
        screen.WaitForAssertion(() => Assert.AreEqual("Away 10 min", screen.Find(Id("away-time")).TextContent));
    }

    [TestMethod]
    public async Task HeroStillAtWork_IsNotCalledIdle()
    {
        ResourceManager.StartQuest(Quest(SandboxContent.HuntBats, 30, QuestType.Recurring, [], []), Ash);
        ResourceManager.StartQuest(Quest(SandboxContent.Prologue, 5000, QuestType.Single, [], []), ResourceManager.Characters[1]);
        await DashboardViewModel.CatchUpAsync(600);
        var card = RenderComponent<AwayCard>(p => p.Add(c => c.Report, DashboardViewModel.Away!));
        Assert.EndsWith("Still on Prologue", card.Find(Id("away-hero-wifu")).TextContent.Trim());
    }
}
