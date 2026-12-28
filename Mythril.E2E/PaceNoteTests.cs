using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>The notes about the progression redesign and the spell tiers, each shown once to players whose save is older.</summary>
[TestClass]
public class PaceNoteTests
{
    private IBrowserContext? _context;

    [TestCleanup]
    public async Task CloseAsync()
    {
        if (_context != null) await _context.CloseAsync();
    }

    private static string ReadOldSave(string file = "mid-game.json")
    {
        var root = AppDomain.CurrentDomain.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "Mythril.sln"))) root = Path.GetDirectoryName(root)!;
        return File.ReadAllText(Path.Combine(root, "Mythril.Tests", "Saves", file));
    }

    [TestMethod]
    [DataRow("?world=0", "locations-tab", 375, 667, true, DisplayName = "Old screen, phone")]
    [DataRow("?world=0", "locations-tab", 667, 375, true, DisplayName = "Old screen, phone, landscape")]
    [DataRow("?world=0", "locations-tab", 1366, 768, false, DisplayName = "Old screen, laptop")]
    [DataRow("", "world-screen", 375, 667, true, DisplayName = "World screen, phone")]
    [DataRow("", "world-screen", 1366, 768, false, DisplayName = "World screen, laptop")]
    public async Task OldSave_ShowsTheNoteOnce(string query, string screen, int width, int height, bool mobile)
    {
        _context = await GameHost.Browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = width, Height = height },
            IsMobile = mobile,
            HasTouch = mobile,
        });
        await _context.AddInitScriptAsync(
            $"localStorage.getItem('mythril_save_v3') ?? localStorage.setItem('mythril_save_v3', JSON.stringify({ReadOldSave()}));");
        var page = await _context.NewPageAsync();
        await page.GotoAsync(GameHost.Url + query);

        var note = page.GetByTestId("pace-note");
        var close = page.GetByTestId("pace-note-close");
        await Assertions.Expect(note).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await Assertions.Expect(close).ToBeInViewportAsync(new() { Ratio = 1 });
        if (mobile) await close.TapAsync();
        else await close.ClickAsync();
        await Assertions.Expect(note).ToBeHiddenAsync();

        await page.ReloadAsync();
        await Assertions.Expect(page.GetByTestId(screen)).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await Assertions.Expect(note).ToBeHiddenAsync();
    }

    [TestMethod]
    [DataRow(375, 667, DisplayName = "Phone")]
    [DataRow(667, 375, DisplayName = "Phone, landscape")]
    [DataRow(1366, 768, DisplayName = "Laptop")]
    public async Task OldSaveWithStrongSpells_ShowsTheSpellNoteAfterTheOther_Once(int width, int height)
    {
        _context = await GameHost.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = height } });
        await _context.AddInitScriptAsync(
            $"localStorage.getItem('mythril_save_v3') ?? localStorage.setItem('mythril_save_v3', JSON.stringify({ReadOldSave("end-game.json")}));");
        var page = await _context.NewPageAsync();
        await page.GotoAsync(GameHost.Url);

        var note = page.GetByTestId("spell-note");
        await Assertions.Expect(page.GetByTestId("pace-note")).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await Assertions.Expect(note).ToBeHiddenAsync();
        await page.GetByTestId("pace-note-close").ClickAsync();
        await Assertions.Expect(note).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("spell-note-close")).ToBeInViewportAsync(new() { Ratio = 1 });
        await page.GetByTestId("spell-note-close").ClickAsync();
        await Assertions.Expect(note).ToBeHiddenAsync();

        await page.ReloadAsync();
        await Assertions.Expect(page.GetByTestId("world-screen")).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await Assertions.Expect(note).ToBeHiddenAsync();
    }

    [TestMethod]
    public async Task NewGame_ShowsNoNote()
    {
        _context = await GameHost.Browser.NewContextAsync();
        var page = await _context.NewPageAsync();
        await page.GotoAsync(GameHost.Url);
        await Assertions.Expect(page.GetByTestId("world-screen")).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await Assertions.Expect(page.GetByTestId("pace-note")).ToBeHiddenAsync();
        await Assertions.Expect(page.GetByTestId("spell-note")).ToBeHiddenAsync();
    }
}
