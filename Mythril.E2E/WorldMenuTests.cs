using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>The menu of the world screen, its keyboard shortcuts and its notices.</summary>
[TestClass]
public class WorldMenuTests : WorldTestBase
{
    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Menu_OpensHelpAndFeedback(bool phone)
    {
        var page = await OpenWorldAsync(phone);
        await PressAsync(page.GetByTestId("world-open-menu"), phone);
        await Assertions.Expect(page.GetByTestId("world-play-time")).ToContainTextAsync(":");
        await PressAsync(page.GetByTestId("world-help"), phone);
        var help = page.GetByTestId("help-overlay");
        await Assertions.Expect(help).ToHaveCSSAsync("position", "fixed");
        await PressAsync(page.GetByTestId("help-got-it"), phone);
        await Assertions.Expect(help).ToHaveCountAsync(0);

        await PressAsync(page.GetByTestId("world-feedback"), phone);
        await page.GetByTestId("feedback-title").FillAsync("The bats");
        await page.GetByTestId("feedback-description").FillAsync("They are too loud.");
        await page.GetByTestId("feedback-description").BlurAsync();
        await Assertions.Expect(page.GetByText("Submit to GitHub")).ToHaveAttributeAsync("href", new System.Text.RegularExpressions.Regex("^https://github.com/.*bats"));
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task PlacesOfActTwo_AreInTheListAndCanBeWorkedIn(bool phone)
    {
        var page = await OpenAsync("", "world-screen", phone ? 390 : 1366, phone ? 844 : 768, phone, $$"""
            { "CompletedQuests": ["Prologue", "Help Around the Village", "Learn about the Mines", "Rekindling the Spark", "Open the Foundry Gates", "Raise the Conduit Line", "Swim to the Belfry"],
              "HasSeenPaceNote": true, "CharacterStatBoosts": { "Protagonist": { "Strength": 100 } }, "CharacterLocations": { "Protagonist": "Forgotten Mines" }, "LastSaveTime": "{{DateTime.Now:O}}" }
            """);
        foreach (var (place, quest) in new[] { ("stormspire", "hunt-storm-kites"), ("drowned-belfry", "hunt-bell-crabs"), ("old-foundry", "hunt-slag-hounds") })
        {
            await PressAsync(page.GetByTestId("world-open-locations"), phone);
            await PressAsync(page.GetByTestId($"world-list-{place}"), phone);
            await Assertions.Expect(page.GetByTestId($"world-quest-{quest}")).ToBeVisibleAsync();
            await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"act2-{place}-{(phone ? "phone" : "desktop")}.png") });
        }

        await PressAsync(page.GetByTestId("world-quest-hunt-slag-hounds"), phone);
        await PressAsync(page.GetByTestId("world-party-protagonist"), phone);
        await Assertions.Expect(page.GetByTestId("world-party-protagonist")).ToContainTextAsync("Walking to Old Foundry");
        await Assertions.Expect(page.GetByTestId("world-party-protagonist")).ToContainTextAsync("Hunt Slag Hounds", new() { Timeout = 30_000 });
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task PlacesOfActThree_AreInTheListAndCanBeWorkedIn(bool phone)
    {
        var page = await OpenAsync("", "world-screen", phone ? 390 : 1366, phone ? 844 : 768, phone, $$"""
            { "CompletedQuests": ["Prologue", "Help Around the Village", "Rekindling the Spark", "Defeat the Mythril Construct", "Breach the Rift", "Cross the Fading Line", "Step Through"],
              "HasSeenPaceNote": true, "CharacterStatBoosts": { "Protagonist": { "Spirit": 100 } }, "CharacterLocations": { "Protagonist": "Void Rift" }, "LastSaveTime": "{{DateTime.Now:O}}" }
            """);
        foreach (var (place, quest) in new[] { ("the-far-shore", "hunt-echo-stags"), ("quiet-fields", "hunt-hollows") })
        {
            await PressAsync(page.GetByTestId("world-open-locations"), phone);
            await PressAsync(page.GetByTestId($"world-list-{place}"), phone);
            await Assertions.Expect(page.GetByTestId($"world-quest-{quest}")).ToBeVisibleAsync();
            await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"act3-{place}-{(phone ? "phone" : "desktop")}.png") });
        }

        await PressAsync(page.GetByTestId("world-quest-hunt-hollows"), phone);
        await PressAsync(page.GetByTestId("world-party-protagonist"), phone);
        await Assertions.Expect(page.GetByTestId("world-party-protagonist")).ToContainTextAsync("Hunt Hollows", new() { Timeout = 30_000 });
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task ResetGame_AsksFirst(bool phone)
    {
        var page = await OpenWorldAsync(phone);
        var forest = page.GetByTestId("world-location-greenwood-forest");
        await Assertions.Expect(forest).ToBeEnabledAsync();
        var accept = false;
        page.Dialog += async (_, dialog) => await (accept ? dialog.AcceptAsync() : dialog.DismissAsync());

        await PressAsync(page.GetByTestId("world-open-menu"), phone);
        await PressAsync(page.GetByTestId("reset-game"), phone);
        await Assertions.Expect(forest).ToBeEnabledAsync();

        accept = true;
        await PressAsync(page.GetByTestId("reset-game"), phone);
        await Assertions.Expect(page.GetByTestId("notice-banner")).ToHaveTextAsync("A new game begins");
        await Assertions.Expect(page.GetByTestId("world-panel")).ToHaveCountAsync(0);
        await Assertions.Expect(forest).ToHaveCountAsync(0);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Version_UnlocksTestModeOnTheThirdPress(bool phone)
    {
        var page = await OpenWorldAsync(phone);
        await PressAsync(page.GetByTestId("world-open-menu"), phone);
        var version = page.GetByTestId("world-version");
        await Assertions.Expect(version).ToHaveTextAsync("Version e2e");
        for (var i = 0; i < 3; i++)
        {
            await Assertions.Expect(page.GetByTestId("test-mode-toggle")).ToHaveCountAsync(0);
            await PressAsync(version, phone);
        }

        await PressAsync(page.GetByTestId("test-mode-toggle"), phone);
        await Assertions.Expect(page.GetByTestId("test-mode-toggle")).ToHaveTextAsync("Test mode: on");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task NewVersion_IsAnnouncedAndLoaded(bool phone)
    {
        var page = await NewPageAsync(new()
        {
            ViewportSize = new() { Width = phone ? 390 : 1366, Height = phone ? 844 : 768 },
            IsMobile = phone,
            HasTouch = phone,
            ServiceWorkers = ServiceWorkerPolicy.Block, // The test can't answer the requests of a service worker.
        });
        var version = "one";
        await page.RouteAsync("**/version.json*", route => route.FulfillAsync(new() { Json = new { version, timestamp = DateTime.UtcNow } }));
        await page.Clock.InstallAsync();
        await page.GotoAsync(GameHost.Url);
        await WaitUntilVisibleAsync(page, "world-screen");
        await PressAsync(page.GetByTestId("world-open-menu"), phone);
        await Assertions.Expect(page.GetByTestId("world-version")).ToHaveTextAsync("Version one");
        var notice = page.GetByTestId("world-update");
        await Assertions.Expect(notice).ToHaveCountAsync(0);

        version = "two";
        await page.Clock.FastForwardAsync("05:01");
        await PressAsync(notice, phone);
        await Assertions.Expect(notice).ToHaveCountAsync(0, new() { Timeout = 30_000 });
        await PressAsync(page.GetByTestId("world-open-menu"), phone);
        await Assertions.Expect(page.GetByTestId("world-version")).ToHaveTextAsync("Version two");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task OldScreen_CanBeOpenedAndLeft_WithTheSameGame(bool phone)
    {
        // This address is from when the new screen was a prototype.
        var page = await OpenAsync("?world=1", "world-screen", phone ? 390 : 1366, phone ? 844 : 768, phone);
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-list-village"), phone);
        await PressAsync(page.GetByTestId("world-quest-prologue"), phone);
        await PressAsync(page.GetByTestId("world-party-wifu"), phone);
        await Assertions.Expect(page.GetByText("Completed: Prologue")).ToBeVisibleAsync(new() { Timeout = 20_000 });

        await PressAsync(page.GetByTestId("world-open-menu"), phone);
        await PressAsync(page.GetByTestId("world-old-screen"), phone);
        await Assertions.Expect(page.GetByTestId("expander-header-village")).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await Assertions.Expect(page.GetByTestId("inventory-item-gold").First).ToContainTextAsync("300");
        await PressAsync(page.GetByTestId("open-world"), phone);
        await Assertions.Expect(page.GetByTestId("world-screen")).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await PressAsync(page.GetByTestId("world-location-village"), phone);
        await Assertions.Expect(page.GetByTestId("world-quest-help-around-the-village")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task LightTheme_StaysOnTheOldScreen()
    {
        var page = await NewPageAsync(new());
        await page.AddInitScriptAsync("localStorage.setItem('theme', 'light-theme')");
        await page.GotoAsync(GameHost.Url + "?world=0");
        await Assertions.Expect(page.Locator("#theme")).ToHaveAttributeAsync("href", "css/light-theme.css");
        await page.GotoAsync(GameHost.Url);
        await Assertions.Expect(page.Locator("#theme")).ToHaveAttributeAsync("href", "css/dark-theme.css");
    }

    [TestMethod]
    public async Task Keys_OpenThePanels_ButNotWhileTyping()
    {
        var page = await OpenWorldAsync(phone: false);
        var title = page.GetByTestId("world-panel").GetByRole(AriaRole.Heading, new() { Level = 2 });
        foreach (var (key, panel) in new[] { ("1", "Locations"), ("2", "Cadences"), ("3", "Workshop") })
        {
            await page.Keyboard.PressAsync(key);
            await Assertions.Expect(title).ToHaveTextAsync(panel);
        }

        await page.Keyboard.PressAsync("?");
        await Assertions.Expect(page.GetByTestId("help-overlay")).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.GetByTestId("help-overlay")).ToHaveCountAsync(0);
        await Assertions.Expect(title).ToHaveTextAsync("Workshop");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(title).ToHaveCountAsync(0);

        await page.Keyboard.PressAsync("2");
        var search = page.GetByTestId("world-panel").GetByRole(AriaRole.Textbox);
        await search.ClickAsync();
        await page.Keyboard.TypeAsync("13?");
        await Assertions.Expect(search).ToHaveValueAsync("13?");
        await Assertions.Expect(title).ToHaveTextAsync("Cadences");
        await Assertions.Expect(page.GetByTestId("help-overlay")).ToHaveCountAsync(0);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Location_ShowsTheAurasThere(bool phone)
    {
        var page = await OpenWorldAsync(phone, """
            "UnlockedCadences": ["Mythril Weaver"], "UnlockedAbilities": ["Mythril Weaver:Essence Harvest"],
            "AssignedCadences": [{ "CadenceName": "Mythril Weaver", "CharacterName": "Wifu" }],
            """);
        await PressAsync(page.GetByTestId("world-location-village"), phone);
        await Assertions.Expect(page.GetByTestId("location-aura-badge")).ToContainTextAsync("Essence Harvest +25% Drops (Rowan)");
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-list-greenwood-forest"), phone);
        await Assertions.Expect(page.GetByTestId("world-quest-chop-wood")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("location-aura-badge")).ToHaveCountAsync(0);
        await AssertHealthyAsync(page);
    }
}
