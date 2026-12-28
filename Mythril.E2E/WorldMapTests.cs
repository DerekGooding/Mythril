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
        var page = await OpenMapAsync(phone, "\"Prologue\"", """
            "ActiveQuests": [{ "ItemName": "Tutorial Section", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": -5, "DurationSeconds": 3,
                "StartTime": "2026-12-26T12:00:00", "Description": "" }],
            """);
        var hero = page.GetByTestId("world-hero-protagonist");
        await Assertions.Expect(hero).ToBeVisibleAsync();
        await page.WaitForTimeoutAsync(500);
        var before = await CentreAsync(hero);
        Assert.DoesNotContain(Forest, await page.Locator(".world").InnerHTMLAsync(), "The page names a place that isn't found yet.");
        if (!phone) Assert.AreEqual(0, await CountColoursAtForestAsync(page), "The mist should hide the forest.");

        var forest = page.GetByTestId("world-location-greenwood-forest");
        await Assertions.Expect(forest).ToBeVisibleAsync(new() { Timeout = 20_000 });
        await Assertions.Expect(forest).ToBeInViewportAsync(new() { Ratio = 0.9f });

        // Then the map goes back to the hero.
        await page.WaitForTimeoutAsync(6000);
        await Assertions.Expect(hero).ToBeInViewportAsync(new() { Ratio = 0.9f });
        if (phone) Assert.AreEqual(before.X, (await CentreAsync(hero)).X, 45);
        else Assert.IsGreaterThan(10, await CountColoursAtForestAsync(page), "The mist should have lifted.");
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
                Assert.IsTrue(box.Y >= 0 && box.Y + box.Height <= panel.Y && box.X + box.Width / 2 is > 0 and < 390, $"{hero}: {box.X}, {box.Y}, {box.Width}x{box.Height}");
            }
        }

        await AssertHealthyAsync(page);
    }
}
