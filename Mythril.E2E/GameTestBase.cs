using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>Opens the game in a browser context of its own and collects the errors it reports.</summary>
public abstract class GameTestBase
{
    private readonly List<string> _errors = [];
    private IBrowserContext? _context;

    [TestCleanup]
    public async Task CloseAsync()
    {
        if (_context != null) await _context.CloseAsync();
    }

    /// <param name="query">What to add to the address, such as a query string.</param>
    /// <param name="readyTestId">The element that shows that the game can be played.</param>
    /// <param name="save">The saved game to start from, as JSON, or null for a new game.</param>
    protected async Task<IPage> OpenAsync(string query, string readyTestId, int width, int height, bool mobile, string? save = null)
    {
        var page = await NewPageAsync(new()
        {
            ViewportSize = new() { Width = width, Height = height },
            IsMobile = mobile,
            HasTouch = mobile,
        });
        if (save != null)
        {
            await page.AddInitScriptAsync(
                $"localStorage.getItem('mythril_save_v3') ?? localStorage.setItem('mythril_save_v3', JSON.stringify({save}));");
        }

        await page.GotoAsync(GameHost.Url + query);
        await WaitUntilVisibleAsync(page, readyTestId);
        return page;
    }

    /// <summary>Opens an empty page whose errors are collected.</summary>
    protected async Task<IPage> NewPageAsync(BrowserNewContextOptions options)
    {
        _context = await GameHost.Browser.NewContextAsync(options);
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
        return page;
    }

    protected static Task WaitUntilVisibleAsync(IPage page, string testId) =>
        Assertions.Expect(page.GetByTestId(testId)).ToBeVisibleAsync(new() { Timeout = 30_000 });

    protected async Task AssertHealthyAsync(IPage page)
    {
        await Assertions.Expect(page.Locator("#blazor-error-ui")).ToBeHiddenAsync();
        Assert.IsEmpty(_errors, string.Join(Environment.NewLine, _errors));
    }
}
