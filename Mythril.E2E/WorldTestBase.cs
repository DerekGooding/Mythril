using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>Opens the world screen, and taps and drags on it by finger or by mouse.</summary>
public abstract class WorldTestBase : GameTestBase
{
    protected const string Forest = "Greenwood Forest";

    /// <summary>
    /// When the saves in these tests were made. The game gives heroes the time since then, which on a slow computer would
    /// include loading the page. It ignores a time in the future.
    /// </summary>
    protected const string SaveTime = "2100-01-01T00:00:00";

    protected Task<IPage> OpenWorldAsync(bool phone, string extra = "", string items = "") =>
        OpenWorldAsync(phone ? 390 : 1366, phone ? 844 : 768, phone, extra, items);

    protected async Task<IPage> OpenWorldAsync(int width, int height, bool phone, string extra = "", string items = "")
    {
        var page = await OpenAsync("", "world-screen", width, height, phone, $$"""
            { "CompletedQuests": ["Prologue", "Help Around the Village", "Learn about Greenwood Forest"], "UnlockedLocations": ["Village", "Greenwood Forest"],
              {{extra}} "HasSeenPaceNote": true, "Inventory": { "Gold": 100{{items}} }, "LastSaveTime": "{{SaveTime}}" }
            """);
        // The heroes are hidden until the art is there and they have their places.
        await Assertions.Expect(page.GetByTestId("world-hero-wifu")).ToBeVisibleAsync();
        return page;
    }

    protected static Task PressAsync(ILocator target, bool phone) => phone ? target.TapAsync() : target.ClickAsync();

    protected static async Task<(float X, float Y)> CentreAsync(ILocator target)
    {
        var box = (await target.BoundingBoxAsync())!;
        return (box.X + box.Width / 2, box.Y + box.Height / 2);
    }

    /// <summary>Drags something by its grip, with a finger on a phone and the mouse otherwise.</summary>
    protected static async Task DragAsync(IPage page, ILocator from, ILocator to, bool phone, Func<Task>? beforeDrop = null)
    {
        var (startX, startY) = await CentreAsync(from);
        var (endX, endY) = await CentreAsync(to);
        if (!phone)
        {
            await page.Mouse.MoveAsync(startX, startY);
            await page.Mouse.DownAsync();
            await page.Mouse.MoveAsync(endX, endY, new() { Steps = 8 });
            if (beforeDrop is not null) await beforeDrop();
            await page.Mouse.UpAsync();
            return;
        }

        var cdp = await page.Context.NewCDPSessionAsync(page);
        Task TouchAsync(string type, params object[] points) =>
            cdp.SendAsync("Input.dispatchTouchEvent", new() { ["type"] = type, ["touchPoints"] = points });
        await TouchAsync("touchStart", new { x = startX, y = startY });
        for (var i = 1; i <= 8; i++)
        {
            await TouchAsync("touchMove", new { x = startX + (endX - startX) * i / 8, y = startY + (endY - startY) * i / 8 });
        }
        if (beforeDrop is not null) await beforeDrop();
        // A finger that is lifted while it still moves is a fling, and Chromium ignores a tap right after one.
        await page.WaitForTimeoutAsync(200);
        await TouchAsync("touchMove", new { x = endX, y = endY });
        await TouchAsync("touchEnd");
    }
}
