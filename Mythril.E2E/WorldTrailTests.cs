using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>The breadcrumb and the back button of the panels.</summary>
[TestClass]
public class WorldTrailTests : WorldTestBase
{
    [TestMethod]
    [DataRow(1366, 768, false, DisplayName = "Desktop")]
    [DataRow(390, 844, true, DisplayName = "Phone")]
    [DataRow(360, 740, true, DisplayName = "Small phone")]
    public async Task Breadcrumb_ShowsTheWay_AndLeadsBack(int width, int height, bool phone)
    {
        var page = await OpenWorldAsync(width, height, phone);
        var crumbs = page.GetByTestId("world-crumbs").GetByRole(AriaRole.Listitem);
        var back = page.GetByTestId("world-back");

        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-list-greenwood-forest"), phone);
        await PressAsync(page.GetByTestId("world-party-wifu"), phone);
        await Assertions.Expect(crumbs).ToHaveTextAsync(["Map", "Locations", Forest, "Rowan"]);
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"crumbs-{width}.png") });
        Assert.IsTrue(await page.GetByTestId("world-crumbs").GetByRole(AriaRole.Heading).EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth"), "The title is cut off.");
        foreach (var crumb in new[] { "map", "locations", "greenwood-forest" })
        {
            var box = (await page.GetByTestId("world-crumb-" + crumb).BoundingBoxAsync())!;
            Assert.IsGreaterThanOrEqualTo(44, Math.Min(box.Width, box.Height), $"The crumb {crumb} is too small to tap.");
        }

        await PressAsync(page.GetByTestId("world-party-himbo"), phone);
        await Assertions.Expect(crumbs).ToHaveTextAsync(["Map", "Locations", Forest, "Wren"]);
        await PressAsync(back, phone);
        await Assertions.Expect(crumbs).ToHaveTextAsync(["Map", "Locations", Forest]);
        await Assertions.Expect(page.GetByTestId("world-quest-chop-wood")).ToBeVisibleAsync();
        await PressAsync(back, phone);
        await Assertions.Expect(crumbs).ToHaveTextAsync(["Map", "Locations"]);
        await PressAsync(back, phone);
        await Assertions.Expect(page.GetByTestId("world-panel")).ToHaveCountAsync(0);

        await PressAsync(page.GetByTestId("world-location-greenwood-forest"), phone);
        await PressAsync(page.GetByTestId("world-party-wifu"), phone);
        await PressAsync(page.GetByTestId("world-crumb-greenwood-forest"), phone);
        await Assertions.Expect(crumbs).ToHaveTextAsync(["Map", Forest]);
        await PressAsync(page.GetByTestId("world-crumb-map"), phone);
        await Assertions.Expect(page.GetByTestId("world-panel")).ToHaveCountAsync(0);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task OnAPhoneHeldSideways_BackIsEnough()
    {
        var page = await OpenWorldAsync(667, 375, phone: true);
        await PressAsync(page.GetByTestId("world-open-menu"), phone: true);
        await PressAsync(page.GetByTestId("world-journal"), phone: true);
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, "crumbs-journal-667.png") });
        await PressAsync(page.GetByTestId("world-back"), phone: true);
        await Assertions.Expect(page.GetByTestId("world-journal")).ToBeVisibleAsync();
        await PressAsync(page.GetByTestId("world-open-cadences"), phone: true);
        await PressAsync(page.GetByTestId("world-party-wifu"), phone: true);
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, "crumbs-667.png") });
        await page.Keyboard.PressAsync("Escape");
        await ExpectTitleAsync(page, "Cadences");
        Assert.IsTrue(await page.GetByTestId("world-crumbs").GetByRole(AriaRole.Heading).EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth"), "The title is cut off.");
        await AssertHealthyAsync(page);
    }

    private static Task ExpectTitleAsync(IPage page, string title) =>
        Assertions.Expect(page.GetByTestId("world-panel").GetByRole(AriaRole.Heading, new() { Level = 2 })).ToHaveTextAsync(title);
}
