using Microsoft.Playwright;

namespace Mythril.E2E;

[TestClass]
public class GameTests
{
    private readonly List<string> _errors = [];
    private IBrowserContext? _context;

    public TestContext TestContext { get; set; } = null!;

    [TestCleanup]
    public async Task CloseAsync()
    {
        if (_context != null) await _context.CloseAsync();
    }

    private async Task<IPage> OpenGameAsync(int width, int height, bool mobile = false)
    {
        _context = await GameHost.Browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = width, Height = height },
            IsMobile = mobile,
            HasTouch = mobile,
        });
        var page = await _context.NewPageAsync();
        page.PageError += (_, error) => _errors.Add(error);
        page.Console += (_, message) =>
        {
            // Fonts and scripts from public CDNs can fail without the game being at fault.
            if (message.Type == "error" && (message.Location.StartsWith(GameHost.Url) || !message.Location.StartsWith("http")))
            {
                _errors.Add(message.Text);
            }
        };
        await page.GotoAsync(GameHost.Url);
        await WaitUntilPlayableAsync(page);
        return page;
    }

    private static Task WaitUntilPlayableAsync(IPage page) =>
        Assertions.Expect(page.GetByTestId("expander-header-village")).ToBeVisibleAsync(new() { Timeout = 30_000 });

    private async Task AssertHealthyAsync(IPage page)
    {
        await Assertions.Expect(page.Locator("#blazor-error-ui")).ToBeHiddenAsync();
        Assert.IsEmpty(_errors, string.Join(Environment.NewLine, _errors));
    }

    [TestMethod]
    [DataRow(375, 667, true, DisplayName = "iPhone SE")]
    [DataRow(667, 375, true, DisplayName = "iPhone SE landscape")]
    [DataRow(412, 915, true, DisplayName = "Pixel 7")]
    [DataRow(915, 412, true, DisplayName = "Pixel 7 landscape")]
    [DataRow(820, 1180, false, DisplayName = "iPad Air")]
    [DataRow(1366, 768, false, DisplayName = "Laptop")]
    [DataRow(1920, 1080, false, DisplayName = "Desktop")]
    public async Task Layout_FitsTheScreen(int width, int height, bool mobile)
    {
        var page = await OpenGameAsync(width, height, mobile);

        var overflow = await page.EvaluateAsync<int>(
            "() => Math.max(document.body.scrollWidth, document.documentElement.scrollWidth) - document.documentElement.clientWidth");
        Assert.IsLessThanOrEqualTo(2, overflow, "The page scrolls sideways.");

        var column = await page.Locator(".main-tab-column").BoundingBoxAsync();
        var singleColumn = width <= 820;
        Assert.IsGreaterThanOrEqualTo(width * (singleColumn ? 0.95f : 0.6f), column!.Width, "The main column is squashed.");
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"layout-{width}x{height}.png") });
        if (singleColumn)
        {
            await Assertions.Expect(page.Locator(".party-column")).ToBeHiddenAsync();
            await page.GetByTestId("party-tab").ClickAsync();
            await Assertions.Expect(page.Locator("[data-testid=character-location-badge]:visible")).ToHaveCountAsync(3);
            await page.GetByTestId("locations-tab").ClickAsync();
            await WaitUntilPlayableAsync(page);
        }

        if (mobile)
        {
            var landscape = width > height;
            var small = await page.EvaluateAsync<string[]>(
                """
                ([minWidth, minHeight]) => [...document.querySelectorAll('button, a, [role="button"]')]
                    .map(e => ({ e, r: e.getBoundingClientRect() }))
                    .filter(({ r }) => r.width > 0 && r.height > 0 && (r.width < minWidth || r.height < minHeight))
                    .map(({ e, r }) => `${e.dataset.testid || e.innerText} ${Math.round(r.width)}x${Math.round(r.height)}`)
                """,
                landscape ? new[] { 24, 20 } : new[] { 28, 28 });
            Assert.IsEmpty(small, "Touch targets are too small: " + string.Join(", ", small));
        }

        await AssertHealthyAsync(page);
    }

    // "dotnet run" starts the game in the Development environment, which checks the service registrations. A published game doesn't.
    [TestMethod]
    public async Task Game_StartsInTheDevelopmentEnvironment()
    {
        const string Script = """<script src="_framework/blazor.webassembly.js"></script>""";
        _context = await GameHost.Browser.NewContextAsync(new() { ServiceWorkers = ServiceWorkerPolicy.Block });
        var page = await _context.NewPageAsync();
        await page.RouteAsync(GameHost.Url, async route =>
        {
            var html = await (await route.FetchAsync()).TextAsync();
            Assert.Contains(Script, html);
            await route.FulfillAsync(new()
            {
                ContentType = "text/html",
                Body = html.Replace(Script, """
                    <script src="_framework/blazor.webassembly.js" autostart="false"></script>
                    <script>Blazor.start({ environment: 'Development' });</script>
                    """),
            });
        });

        await page.GotoAsync(GameHost.Url);

        await WaitUntilPlayableAsync(page);
    }

    [TestMethod]
    public async Task Quest_CanBeCompleted_AndSurvivesAReload()
    {
        var page = await OpenGameAsync(1366, 768);
        var village = page.Locator(".hand-panel");
        var prologue = village.Locator(".card", new() { HasText = "Prologue" });
        var party = page.Locator(".party-column");

        await prologue.DragToAsync(party.Locator(".task-slot .drop-zone").First);
        await Assertions.Expect(party.GetByTestId("cancel-quest")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("snackbar-message").Filter(new() { HasText = "Completed: Prologue" }))
            .ToBeVisibleAsync(new() { Timeout = 20_000 });
        await Assertions.Expect(page.GetByTestId("inventory-item-gold").First).ToContainTextAsync("300");

        // The game autosaves every 300 ticks, about 30 seconds.
        await page.WaitForFunctionAsync(
            "() => JSON.parse(localStorage.getItem('mythril_save_v3') ?? '{}').CompletedQuests?.includes('Prologue')",
            null, new() { Timeout = 60_000 });

        await page.ReloadAsync();
        await WaitUntilPlayableAsync(page);
        await Assertions.Expect(page.GetByTestId("inventory-item-gold").First).ToContainTextAsync("300");
        await Assertions.Expect(village.Locator(".card", new() { HasText = "Tutorial Section" })).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }
}
