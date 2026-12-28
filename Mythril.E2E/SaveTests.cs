using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>Nothing is lost when the player leaves, and an old game never replaces a newer one.</summary>
[TestClass]
public class SaveTests : WorldTestBase
{
    private const string ReadSave = "() => JSON.parse(localStorage.getItem('mythril_save_v3') ?? '{}')";

    private static async Task ReloadAsync(IPage page)
    {
        await page.ReloadAsync();
        await WaitUntilVisibleAsync(page, "world-hero-wifu");
    }

    private static async Task StartAsync(IPage page, bool phone, string location, string quest, string hero = "wifu")
    {
        // The place may be behind its own panel.
        if (await page.GetByTestId($"world-quest-{quest}").CountAsync() == 0) await PressAsync(page.GetByTestId($"world-location-{location}"), phone);
        await PressAsync(page.GetByTestId($"world-quest-{quest}"), phone);
        await PressAsync(page.GetByTestId($"world-party-{hero}"), phone);
        await Assertions.Expect(page.GetByTestId($"world-quest-{quest}")).ToContainTextAsync("In progress");
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task FinishedQuest_SurvivesAReloadRightAfterIt(bool phone)
    {
        var page = await OpenAsync("", "world-hero-wifu", phone ? 390 : 1366, phone ? 844 : 768, phone);
        await StartAsync(page, phone, "village", "prologue");
        await Assertions.Expect(page.GetByText("Completed: Prologue")).ToBeVisibleAsync(new() { Timeout = 20_000 });
        Assert.IsTrue(await page.EvaluateAsync<bool>($"() => ({ReadSave})().CompletedQuests?.includes('Prologue') ?? false"),
            "The quest wasn't saved when it finished.");

        await ReloadAsync(page);
        await PressAsync(page.GetByTestId("world-location-village"), phone);
        await Assertions.Expect(page.GetByTestId("world-quest-help-around-the-village")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("world-quest-prologue")).ToHaveCountAsync(0);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task StartedQuest_SurvivesAReload(bool phone)
    {
        var page = await OpenWorldAsync(phone);
        await StartAsync(page, phone, "greenwood-forest", "chop-wood");

        await ReloadAsync(page);
        await PressAsync(page.GetByTestId("world-location-greenwood-forest"), phone);
        await Assertions.Expect(page.GetByTestId("world-quest-chop-wood")).ToContainTextAsync("In progress");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task HidingThePage_SavesTheGame()
    {
        var page = await OpenWorldAsync(phone: false);
        await StartAsync(page, false, "greenwood-forest", "chop-wood");
        await page.EvaluateAsync(
            """
            () => {
                Object.defineProperty(document, 'hidden', { value: true });
                document.dispatchEvent(new Event('visibilitychange'));
            }
            """);
        Assert.AreEqual(1, await page.EvaluateAsync<int>($"() => ({ReadSave})().ActiveQuests?.length ?? 0"));
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task ResetGame_StaysReset(bool phone)
    {
        var page = await OpenWorldAsync(phone);
        page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await PressAsync(page.GetByTestId("world-open-menu"), phone);
        await PressAsync(page.GetByTestId("reset-game"), phone);
        await Assertions.Expect(page.GetByTestId("world-location-greenwood-forest")).ToHaveCountAsync(0);

        await ReloadAsync(page);
        await Assertions.Expect(page.GetByTestId("world-location-greenwood-forest")).ToHaveCountAsync(0);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow("", false, DisplayName = "Desktop")]
    [DataRow("", true, DisplayName = "Phone")]
    [DataRow("?world=0", false, DisplayName = "Old screen")]
    public async Task GameInTwoPages_IsPlayedInTheNewerOne(string firstQuery, bool phone)
    {
        var first = await OpenWorldAsync(phone);
        await StartAsync(first, phone, "greenwood-forest", "chop-wood");
        if (firstQuery != "")
        {
            await first.GotoAsync(GameHost.Url + firstQuery);
            await WaitUntilVisibleAsync(first, "locations-tab");
        }

        // The newer page has what the older one did last, although that one was never hidden.
        var second = await first.Context.NewPageAsync();
        await second.GotoAsync(GameHost.Url);
        await Assertions.Expect(first.GetByTestId("open-elsewhere")).ToBeVisibleAsync();
        await WaitUntilVisibleAsync(second, "world-hero-wifu");
        await PressAsync(second.GetByTestId("world-location-greenwood-forest"), phone);
        await Assertions.Expect(second.GetByTestId("world-quest-chop-wood")).ToContainTextAsync("In progress");

        // Closing the older page changes nothing.
        await StartAsync(second, phone, "greenwood-forest", "hunt-goblins", "himbo");
        await second.EvaluateAsync("() => dispatchEvent(new Event('pagehide'))");
        var saved = await second.EvaluateAsync<string>("() => localStorage.getItem('mythril_save_v3')");
        await first.EvaluateAsync("() => dispatchEvent(new Event('pagehide'))");
        Assert.AreEqual(saved, await second.EvaluateAsync<string>("() => localStorage.getItem('mythril_save_v3')"));

        // The older page can take the game back, with everything done in between.
        await PressAsync(first.GetByTestId("play-here"), phone);
        await Assertions.Expect(second.GetByTestId("open-elsewhere")).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await Assertions.Expect(first.GetByTestId("open-elsewhere")).ToHaveCountAsync(0, new() { Timeout = 30_000 });
        Assert.AreEqual(2, await first.EvaluateAsync<int>($"() => ({ReadSave})().ActiveQuests.length"));
        await AssertHealthyAsync(first);
    }

    [TestMethod]
    public async Task PageThatMissedTheNewerOne_DoesntReplaceItsSave()
    {
        var page = await OpenWorldAsync(phone: false);
        // The browser held this page back while the game went on in another one.
        await page.EvaluateAsync(
            $$"""
            () => {
                const save = ({{ReadSave}})();
                save.Inventory.Gold = 12345;
                localStorage.setItem('mythril_save_v3', JSON.stringify(save));
                dispatchEvent(new Event('pagehide'));
            }
            """);
        await Assertions.Expect(page.GetByTestId("open-elsewhere")).ToBeVisibleAsync();
        Assert.AreEqual(12345, await page.EvaluateAsync<int>($"() => ({ReadSave})().Inventory.Gold"));
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task PageThatTheBrowserBringsBack_LoadsTheNewerGame()
    {
        var page = await OpenWorldAsync(phone: false);
        // The game went on in another page, and then the player pressed Back.
        await page.EvaluateAsync(
            $$"""
            () => {
                const save = ({{ReadSave}})();
                save.CompletedQuests = [];
                save.UnlockedLocations = ['Village'];
                localStorage.setItem('mythril_save_v3', JSON.stringify(save));
                dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true }));
            }
            """);
        await Assertions.Expect(page.GetByTestId("world-location-greenwood-forest")).ToHaveCountAsync(0, new() { Timeout = 30_000 });
        await Assertions.Expect(page.GetByTestId("world-hero-wifu")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }
}
