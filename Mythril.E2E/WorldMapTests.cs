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
