using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>What the map of the world shows, and how the player moves it.</summary>
[TestClass]
public class WorldMapTests : WorldTestBase
{
    /// <summary>One-time quests that open every place.</summary>
    private const string Everything = """
        "Prologue", "Tutorial Section", "Gather Moonberries", "Defeat Treant Guardian", "Learn about the Mines", "Power the Forge", "Hunt Sand-Sharks",
        "Locate the Hidden Oasis", "Ancient Inscriptions", "Recover the Ancient Tome", "Rekindling the Spark", "Defeat the Mythril Construct",
        "Open the Foundry Gates", "Raise the Conduit Line", "Swim to the Belfry", "Cross the Fading Line", "Step Through"
        """;

    private Task<IPage> OpenMapAsync(bool phone, string completed = Everything, string extra = "") =>
        OpenAsync("", "world-screen", phone ? 390 : 1366, phone ? 844 : 768, phone, $$"""
            { "CompletedQuests": [{{completed}}], "HasSeenPaceNote": true, "Inventory": { "Gold": 100 }, {{extra}} "LastSaveTime": "{{SaveTime}}" }
            """);

    private static string At(string protagonist, string wifu, string himbo) =>
        $$"""
        "CharacterLocations": { "Protagonist": "{{protagonist}}", "Wifu": "{{wifu}}", "Himbo": "{{himbo}}" },
        """;

    private static async Task SwipeAsync(IPage page, float x, float y, float right, float down, bool phone)
    {
        if (!phone)
        {
            await page.Mouse.MoveAsync(x, y);
            await page.Mouse.DownAsync();
            await page.Mouse.MoveAsync(x + right, y + down, new() { Steps = 8 });
            await page.Mouse.UpAsync();
            return;
        }

        var cdp = await page.Context.NewCDPSessionAsync(page);
        Task TouchAsync(string type, params object[] points) => cdp.SendAsync("Input.dispatchTouchEvent", new() { ["type"] = type, ["touchPoints"] = points });
        await TouchAsync("touchStart", new { x, y });
        for (var i = 1; i <= 8; i++) await TouchAsync("touchMove", new { x = x + right * i / 8, y = y + down * i / 8 });
        await page.WaitForTimeoutAsync(200);
        await TouchAsync("touchEnd");
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Dragging_MovesTheMap_AndStopsAtTheKnownLand(bool phone)
    {
        var page = await OpenMapAsync(phone, extra: At("Ancient Ruins", "Village", "Village"));
        var hero = page.GetByTestId("world-hero-protagonist");
        await Assertions.Expect(hero).ToBeVisibleAsync();
        await page.WaitForTimeoutAsync(500);
        var (x, y) = await CentreAsync(hero);

        // The drag starts on the hero, and must not open their panel.
        await SwipeAsync(page, x, y, 0, -120, phone);
        await page.WaitForTimeoutAsync(300);
        Assert.AreEqual(y - 120, (await CentreAsync(hero)).Y, 3);
        await Assertions.Expect(page.GetByTestId("world-panel")).ToHaveCountAsync(0);

        // Nothing is north of the Far Shore, however long the player pulls.
        for (var i = 0; i < 6; i++) await SwipeAsync(page, page.ViewportSize!.Width / 2, 150, 0, 400, phone);
        await page.WaitForTimeoutAsync(300);
        var shore = await CentreAsync(page.GetByTestId("world-location-the-far-shore"));
        Assert.IsLessThan(300, shore.Y);
        Assert.IsGreaterThan(0, shore.Y);

        // Tapping the hero in the list of a panel leads back to them.
        await PressAsync(page.GetByTestId("world-open-inventory"), phone);
        await PressAsync(page.GetByTestId("world-party-protagonist"), phone);
        await page.WaitForTimeoutAsync(1500);
        await Assertions.Expect(hero).ToBeInViewportAsync(new() { Ratio = 0.9f });
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Keyboard_ReachesEveryPlaceAndHero_WhereverTheMapIs(bool phone)
    {
        var page = await OpenMapAsync(phone, extra: At("Quiet Fields", "Drowned Belfry", "Stormspire"));
        await Assertions.Expect(page.GetByTestId("world-hero-wifu")).ToBeVisibleAsync();
        await page.WaitForTimeoutAsync(500);
        var seen = new HashSet<string>();
        for (var i = 0; i < 40 && seen.Count < 20; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            var focused = page.Locator(".world-stage .world-hotspot:focus");
            if (await focused.CountAsync() == 0) continue;
            await page.WaitForTimeoutAsync(900);
            await Assertions.Expect(focused).ToBeInViewportAsync(new() { Ratio = 0.5f });
            seen.Add((await focused.GetAttributeAsync("data-testid"))!);
        }

        Assert.HasCount(20, seen, string.Join(", ", seen));
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.GetByTestId("world-panel")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }

    /// <summary>How many colours around the clearing of the forest aren't those of the mist.</summary>
    private static async Task<int> CountColoursAtForestAsync(IPage page)
    {
        var (x, y) = await CentreAsync(page.GetByTestId("world-location-village"));
        return await page.EvaluateAsync<int>(
            """
            ([x, y]) => {
                const canvas = document.querySelector('.world-stage canvas');
                const data = canvas.getContext('2d').getImageData(x - 40, y - 40, 80, 80).data;
                const colours = new Set();
                for (let i = 0; i < data.length; i += 4) colours.add((data[i] << 16 | data[i + 1] << 8 | data[i + 2]).toString(16));
                return [...colours].filter(c => !['2e2b42', '26233a', '3a3857', '353250', '6b6b8a', '565579', '47466b'].includes(c)).length;
            }
            """, new[] { x - (330 - 152) * 2, y - 40 });
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task NewPlace_ComesOutOfTheMist_AndIsShownOnce(bool phone)
    {
        var page = await OpenMapAsync(phone, "\"Prologue\", \"Tutorial Section\"", """
            "ActiveQuests": [{ "ItemName": "Learn about Greenwood Forest", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": -5, "DurationSeconds": 3,
                "StartTime": "2026-12-26T12:00:00", "Description": "" }],
            """);
        var hero = page.GetByTestId("world-hero-protagonist");
        await Assertions.Expect(hero).ToBeVisibleAsync();
        await page.WaitForTimeoutAsync(500);
        Assert.DoesNotContain(Forest, (await page.Locator(".world").InnerHTMLAsync()).Replace("Learn about " + Forest, ""), "The page names a place that isn't found yet.");
        if (!phone) Assert.AreEqual(0, await CountColoursAtForestAsync(page), "The mist should hide the forest.");

        var forest = page.GetByTestId("world-location-greenwood-forest");
        await Assertions.Expect(forest).ToBeVisibleAsync(new() { Timeout = 20_000 });
        await Assertions.Expect(forest).ToBeInViewportAsync(new() { Ratio = 0.9f });

        // Then the map goes back to the hero, who can stand nearer to the middle now that more land is known.
        await page.WaitForTimeoutAsync(6000);
        await Assertions.Expect(hero).ToBeInViewportAsync(new() { Ratio = 0.9f });
        if (phone) Assert.AreEqual(195, (await CentreAsync(hero)).X, 45);
        else Assert.IsGreaterThan(4, await CountColoursAtForestAsync(page), "The mist should have lifted.");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task PlacesOfTheSave_AreNotShownAsNew()
    {
        var page = await OpenMapAsync(phone: true, "\"Prologue\", \"Tutorial Section\", \"Learn about the Mines\"");
        await Assertions.Expect(page.GetByTestId("world-location-forgotten-mines")).ToBeVisibleAsync();
        await page.WaitForTimeoutAsync(1000);
        await Assertions.Expect(page.GetByTestId("world-hero-protagonist")).Not.ToHaveAttributeAsync("data-away", new Regex("."));
        await Assertions.Expect(page.GetByTestId("world-hero-protagonist")).ToBeInViewportAsync(new() { Ratio = 0.9f });
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task OnAPhone_TheStripAboveAPanel_ShowsTheChosenHerosPlace()
    {
        var page = await OpenMapAsync(phone: true, extra: At("Quiet Fields", "Drowned Belfry", "Stormspire"));
        await PressAsync(page.GetByTestId("world-open-inventory"), phone: true);
        foreach (var (hero, place) in new[] { ("wifu", "drowned-belfry"), ("himbo", "stormspire"), ("protagonist", "quiet-fields") })
        {
            await PressAsync(page.GetByTestId("world-party-" + hero), phone: true);
            await page.WaitForTimeoutAsync(1500);
            var panel = (await page.GetByTestId("world-panel").BoundingBoxAsync())!;
            foreach (var thing in new[] { page.Locator($".world-stage [data-testid='world-hero-{hero}']"), page.GetByTestId("world-location-" + place) })
            {
                var box = (await thing.BoundingBoxAsync())!;
                Assert.AreEqual(195, box.X + box.Width / 2, 60, $"{hero} and their place should be in the middle of the strip.");
                Assert.IsTrue(box.Y >= 0 && box.Y + box.Height <= panel.Y && box.X + box.Width / 2 is > 0 and < 390, $"{hero}: {box.X}, {box.Y}, {box.Width}x{box.Height}");
            }
        }

        await AssertHealthyAsync(page);
    }

    /// <summary>Which markers cover something that the player must be able to read or tap.</summary>
    private static Task<string[]> CoveredByMarkersAsync(IPage page) => page.EvaluateAsync<string[]>(
        """
        () => {
            const seen = e => getComputedStyle(e).visibility === 'visible' && e.getBoundingClientRect().width > 0;
            const all = [...document.querySelectorAll('.world-notices > *, .world-overview, .notices > *, .world-stage [data-world-hero], .world-place > span')].filter(seen);
            const stage = document.querySelector('.world-stage').getBoundingClientRect();
            return [...document.querySelectorAll('[data-away]')].flatMap(marker => {
                const a = marker.getBoundingClientRect();
                const outside = a.left < stage.left || a.top < stage.top || a.right > stage.right || a.bottom > stage.bottom;
                return [...(outside ? [marker.dataset.worldHero + ' is outside'] : []), ...all.filter(e => e !== marker).filter(e => {
                    const b = e.getBoundingClientRect();
                    return a.left < b.right && b.left < a.right && a.top < b.bottom && b.top < a.bottom;
                }).map(e => marker.dataset.worldHero + ' covers ' + (e.className + ' ' + e.textContent).slice(0, 60))];
            });
        }
        """);

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Marker_LeadsToAHeroOutOfView_AndCoversNothing(bool phone)
    {
        var page = await OpenMapAsync(phone, extra: At("Quiet Fields", "Drowned Belfry", "Tidal Caverns") + """ "PinnedGoals": ["quest:Chop Wood", "quest:Hunt Goblins", "quest:Hunt Bats"], """);
        var rowan = page.Locator(".world-stage [data-world-hero='Wifu']");
        await Assertions.Expect(rowan).ToHaveAttributeAsync("data-away", new Regex("down"));
        await Assertions.Expect(rowan.Locator(".world-seek")).ToContainTextAsync("Drowned Belfry");
        await Assertions.Expect(rowan.Locator(".world-name")).ToBeHiddenAsync();
        Assert.IsGreaterThanOrEqualTo(48, (await rowan.BoundingBoxAsync())!.Height);
        Assert.IsEmpty(await CoveredByMarkersAsync(page));

        await PressDirectlyAsync(rowan, phone);
        await Assertions.Expect(rowan).Not.ToHaveAttributeAsync("data-away", new Regex("."));
        await page.WaitForTimeoutAsync(1000);
        await Assertions.Expect(rowan).ToBeInViewportAsync(new() { Ratio = 0.9f });
        await Assertions.Expect(page.GetByTestId("world-panel")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".world-stage [data-world-hero='Protagonist']")).ToHaveAttributeAsync("data-away", new Regex("up"));
        Assert.IsEmpty(await CoveredByMarkersAsync(page));

        // The second tap is on the hero.
        await PressDirectlyAsync(rowan, phone);
        await Assertions.Expect(page.GetByTestId("world-panel")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }

    /// <summary>Without moving the map first.</summary>
    private static Task PressDirectlyAsync(ILocator target, bool phone) => phone ? target.TapAsync() : target.ClickAsync();

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Overview_ShowsTheWholeKnownWorldAtOnce(bool phone)
    {
        var page = await OpenMapAsync(phone, extra: At("Quiet Fields", "Village", "Village"));
        var overview = page.GetByTestId("world-overview");
        await Assertions.Expect(overview).ToHaveAttributeAsync("aria-pressed", "false");
        await PressAsync(overview, phone);
        await Assertions.Expect(overview).ToHaveAttributeAsync("aria-pressed", "true");
        await page.WaitForTimeoutAsync(300);

        var things = page.Locator(".world-stage :is([data-world-place], [data-world-hero])");
        Assert.AreEqual(20, await things.CountAsync());
        foreach (var thing in await things.AllAsync()) await Assertions.Expect(thing).ToBeInViewportAsync(new() { Ratio = 0.95f });
        foreach (var name in await page.Locator(".world-stage .world-place > span").AllAsync()) await Assertions.Expect(name).ToBeInViewportAsync(new() { Ratio = 0.99f });
        var (x1, y1) = await CentreAsync(page.Locator(".world-stage [data-world-hero='Wifu']"));
        var (x2, y2) = await CentreAsync(page.Locator(".world-stage [data-world-hero='Himbo']"));
        Assert.IsGreaterThan(38, Math.Abs(x1 - x2) + Math.Abs(y1 - y2), "The faces cover each other.");

        // A face leads to the hero, and a place opens as on the map.
        await PressDirectlyAsync(page.Locator(".world-stage [data-world-hero='Himbo']"), phone);
        await Assertions.Expect(overview).ToHaveAttributeAsync("aria-pressed", "false");
        await Assertions.Expect(page.GetByTestId("world-panel")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".world-stage [data-world-hero='Himbo']")).ToBeInViewportAsync(new() { Ratio = 0.9f });
        await PressAsync(overview, phone);
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(overview).ToHaveAttributeAsync("aria-pressed", "false");
        await PressAsync(overview, phone);
        await PressDirectlyAsync(page.GetByTestId("world-location-stormspire"), phone);
        await Assertions.Expect(page.GetByTestId("world-panel")).ToContainTextAsync("Stormspire");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Overview_IsOfferedOnlyWhenTheLandIsLargerThanTheScreen(bool phone)
    {
        var page = await OpenMapAsync(phone, "\"Prologue\"");
        await Assertions.Expect(page.GetByTestId("world-hero-wifu")).ToBeVisibleAsync();
        await page.WaitForTimeoutAsync(500);
        await Assertions.Expect(page.GetByTestId("world-overview")).ToBeHiddenAsync();
        Assert.AreEqual(0, await page.Locator("[data-away]").CountAsync());
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task ReducedMotion_MovesTheMapAtOnce()
    {
        var page = await OpenMapAsync(phone: false, extra: At("Quiet Fields", "Village", "Drowned Belfry"));
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        var himbo = page.Locator(".world-stage [data-world-hero='Himbo']");
        await Assertions.Expect(himbo).ToHaveAttributeAsync("data-away", new Regex("down"));
        await himbo.ClickAsync();
        await page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");
        var before = await CentreAsync(himbo);
        await page.WaitForTimeoutAsync(500);
        Assert.AreEqual(before, await CentreAsync(himbo));
        await Assertions.Expect(himbo).ToBeInViewportAsync(new() { Ratio = 0.9f });
        await AssertHealthyAsync(page);
    }
}
