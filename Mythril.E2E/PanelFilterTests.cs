using Microsoft.Playwright;

namespace Mythril.E2E;

[TestClass]
public class PanelFilterTests : WorldTestBase
{
    [TestMethod]
    [DataRow(1366, 768, false, DisplayName = "Desktop")]
    [DataRow(390, 844, true, DisplayName = "Phone")]
    [DataRow(667, 375, true, DisplayName = "Phone held sideways")]
    public async Task Filters_StayWhenThePlayerLeaves_AndAfterAReload(int width, int height, bool phone)
    {
        var page = await OpenWorldAsync(width, height, phone, """
            "UnlockedCadences": ["Recruit", "Student"], "UnlockedAbilities": ["Student:Refine Fire"],
            "AssignedCadences": [{ "CadenceName": "Student", "CharacterName": "Wifu" }],
            """, """, "Basic Gem": 5""");
        // The panel that each filter is in.
        var filters = new[]
        {
            ("cadences", "hide-done-abilities"), ("workshop", "workshop-afford-toggle"), ("workshop", "workshop-filter-magic"), ("inventory", "inventory-tab-all"),
        };
        foreach (var (panel, filter) in filters)
        {
            await OpenPanelAsync(panel);
            await Assertions.Expect(page.GetByTestId(filter)).ToHaveAttributeAsync("aria-pressed", "false");
            await PressAsync(page.GetByTestId(filter), phone);
            await Assertions.Expect(page.GetByTestId(filter)).ToHaveAttributeAsync("aria-pressed", "true");
            await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"filters-{panel}-{width}.png") });
        }
        await ExpectAllOnAsync();

        await page.ReloadAsync();
        await Assertions.Expect(page.GetByTestId("world-hero-wifu")).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await ExpectAllOnAsync();
        await AssertHealthyAsync(page);

        async Task ExpectAllOnAsync()
        {
            foreach (var (panel, filter) in filters)
            {
                await OpenPanelAsync(panel);
                await Assertions.Expect(page.GetByTestId(filter)).ToHaveAttributeAsync("aria-pressed", "true");
            }
        }

        // A tab that is open already would close.
        async Task OpenPanelAsync(string panel)
        {
            var tab = page.GetByTestId("world-open-" + panel);
            if (await tab.GetAttributeAsync("aria-pressed") == "false") await PressAsync(tab, phone);
        }
    }
}
