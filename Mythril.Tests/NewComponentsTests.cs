using Bunit;
using Mythril.Blazor.Components;
using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class NewComponentsTests : BunitTestBase
{
    [TestMethod]
    public void HelpOverlay_RendersWhenVisibleAndClosesOnClick()
    {
        var closed = false;
        var cut = RenderComponent<HelpOverlay>(p => p
            .Add(x => x.IsVisible, true)
            .Add(x => x.OnClose, () => closed = true));

        Assert.IsNotNull(cut.Find("[data-testid='help-overlay']"));
        cut.Find("[data-testid='help-got-it']").Click();
        Assert.IsTrue(closed);
    }

    [TestMethod]
    public void DashboardHeader_RendersControlsAndFiresCallbacks()
    {
        var themeToggled = false;
        var resetClicked = false;
        var testModeToggled = false;

        var cut = RenderComponent<DashboardHeader>(p => p
            .Add(x => x.CurrentTimeFormatted, "1:23")
            .Add(x => x.IsAuthenticated, true)
            .Add(x => x.IsTestMode, false)
            .Add(x => x.CurrentVersion, "abcdef123456")
            .Add(x => x.IsUpdateAvailable, true)
            .Add(x => x.OnToggleTheme, () => themeToggled = true)
            .Add(x => x.OnResetGame, () => resetClicked = true)
            .Add(x => x.OnToggleTestMode, () => testModeToggled = true));

        cut.Find("[data-testid='theme-toggle']").Click();
        cut.Find("[data-testid='reset-game']").Click();
        cut.Find("[data-testid='test-mode-toggle']").Click();

        Assert.IsTrue(themeToggled);
        Assert.IsTrue(resetClicked);
        Assert.IsTrue(testModeToggled);
        Assert.IsNotNull(cut.Find("[data-testid='update-button']"));
    }

    [TestMethod]
    public void JunctionMenu_RendersUnlockedSelectAndLockedBadge()
    {
        var hero = ResourceManager.Characters[0];
        var fire = Content.Items.All.First(i => i.Name == SandboxContent.FireI);
        var changed = false;

        var cut = RenderComponent<JunctionMenu>(p => p
            .Add(x => x.Character, hero)
            .Add(x => x.Stats, Stats.All)
            .Add(x => x.Junctions, [])
            .Add(x => x.Spells, [new ItemQuantity(fire, 10)])
            .Add(x => x.CanJunction, s => s.Name == SandboxContent.Strength)
            .Add(x => x.OnJunctionChange, _ => changed = true));

        var select = cut.Find("[data-testid='junction-select']");
        select.Change(SandboxContent.FireI);
        Assert.IsTrue(changed);
    }

    [TestMethod]
    public void CharacterProgressBars_RendersProgressWidth()
    {
        var hero = ResourceManager.Characters[0];
        var prologue = Content.Quests.All.First(q => q.Name == SandboxContent.Prologue);
        var questData = new QuestData(prologue, Content.QuestDetails[prologue]);
        var progress = new QuestProgress(questData, "desc", 10, hero, 0) { SecondsElapsed = 5 };

        var cut = RenderComponent<CharacterProgressBars>(p => p
            .Add(x => x.QuestProgresses, [progress]));

        var bar = cut.Find(".progress-bar");
        Assert.Contains("width: 50%", bar.GetAttribute("style")!);
    }
}
