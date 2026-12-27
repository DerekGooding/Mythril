using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>The prototype of the new main screen, opened with ?world=1.</summary>
[TestClass]
public class WorldTests : GameTestBase
{
    private const string Chop = "world-quest-chop-wood";
    private const string Forest = "Greenwood Forest";

    private Task<IPage> OpenWorldAsync(bool phone, string extra = "") =>
        OpenAsync("?world=1", "world-screen", phone ? 390 : 1366, phone ? 844 : 768, phone, $$"""
            { "CompletedQuests": ["Prologue", "Tutorial Section", "Learn about Greenwood Forest"], "UnlockedLocations": ["Village", "Greenwood Forest"],
              {{extra}} "Inventory": { "Gold": 100 }, "LastSaveTime": "{{DateTime.Now:O}}" }
            """);

    private static Task PressAsync(ILocator target, bool phone) => phone ? target.TapAsync() : target.ClickAsync();

    private static async Task<(float X, float Y)> CentreAsync(ILocator target)
    {
        var box = (await target.BoundingBoxAsync())!;
        return (box.X + box.Width / 2, box.Y + box.Height / 2);
    }

    /// <summary>Drags a quest by its grip, with a finger on a phone and the mouse otherwise.</summary>
    private static async Task DragAsync(IPage page, ILocator from, ILocator to, bool phone)
    {
        var (startX, startY) = await CentreAsync(from);
        var (endX, endY) = await CentreAsync(to);
        if (!phone)
        {
            await page.Mouse.MoveAsync(startX, startY);
            await page.Mouse.DownAsync();
            await page.Mouse.MoveAsync(endX, endY, new() { Steps = 8 });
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
        await TouchAsync("touchEnd");
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Tapping_SendsAHero_WhoWalksThereAndArrives(bool phone)
    {
        var page = await OpenWorldAsync(phone);
        await PressAsync(page.GetByTestId("world-location-greenwood-forest"), phone);
        await PressAsync(page.GetByTestId(Chop), phone);
        await PressAsync(page.GetByTestId("world-party-protagonist"), phone);
        await Assertions.Expect(page.GetByTestId("world-party-protagonist")).ToContainTextAsync("Walking to " + Forest);

        await PressAsync(page.GetByTestId("world-back"), phone);
        var hero = page.GetByTestId("world-hero-protagonist");
        await Assertions.Expect(hero).ToBeVisibleAsync();
        var (startX, startY) = await CentreAsync(hero);
        await page.WaitForTimeoutAsync(2000);
        var (laterX, laterY) = await CentreAsync(hero);
        Assert.IsGreaterThan(startX + 5, laterX, "The hero should be walking right.");
        Assert.IsLessThan(startY, laterY, "The hero should be walking up.");

        await Assertions.Expect(hero).ToHaveAttributeAsync("data-location", Forest, new() { Timeout = 30_000 });
        await Assertions.Expect(hero).ToHaveAttributeAsync("title", "Protagonist: Chop Wood");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, "world-hero-wifu", DisplayName = "Desktop, onto the hero in the scene")]
    [DataRow(true, "world-hero-wifu", DisplayName = "Phone, onto the hero in the scene")]
    [DataRow(true, "world-party-wifu", DisplayName = "Phone, onto the party row")]
    public async Task Dragging_AssignsTheQuestToThatHeroOnly(bool phone, string target)
    {
        var page = await OpenWorldAsync(phone);
        await PressAsync(page.GetByTestId("world-location-village"), phone);
        var hero = page.GetByTestId(target);
        await Assertions.Expect(hero).ToBeVisibleAsync();

        await DragAsync(page, page.GetByTestId("world-grip-visit-starting-town"), hero, phone);

        await Assertions.Expect(page.GetByTestId("world-party-wifu")).ToContainTextAsync("Visit Starting Town");
        await Assertions.Expect(page.GetByTestId("world-party-protagonist")).ToContainTextAsync("Idle");
        await Assertions.Expect(page.GetByTestId("world-party-himbo")).ToContainTextAsync("Idle");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task ExistingSave_KeepsJourneysAndHeroesElsewhere(bool phone)
    {
        var page = await OpenWorldAsync(phone, $$"""
            "CharacterLocations": { "Himbo": "Crystal Peaks" },
            "ActiveQuests": [{ "ItemName": "Travel to {{Forest}}", "ItemType": "Travel", "CharacterName": "Wifu",
                "SecondsElapsed": 3, "DurationSeconds": 10, "StartTime": "2026-12-26T12:00:00", "Description": "",
                "OriginLocation": "Village", "DestinationLocation": "{{Forest}}", "PendingQuestName": "Chop Wood" }],
            """);

        await Assertions.Expect(page.GetByTestId("world-hero-himbo")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("world-hero-himbo")).ToHaveAttributeAsync("data-location", "Crystal Peaks");
        var wifu = page.GetByTestId("world-hero-wifu");
        await Assertions.Expect(wifu).ToHaveAttributeAsync("title", $"Wifu: Walking to {Forest}");
        await Assertions.Expect(wifu).ToHaveAttributeAsync("data-location", Forest, new() { Timeout = 30_000 });
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task Drawing_StopsWhileThePageIsHidden_AndSlowsForReducedMotion()
    {
        var page = await OpenWorldAsync(phone: false);
        await page.EvaluateAsync(
            """
            () => {
                window.draws = 0;
                const original = CanvasRenderingContext2D.prototype.drawImage;
                CanvasRenderingContext2D.prototype.drawImage = function (...args) { window.draws++; return original.apply(this, args); };
                window.setHidden = hidden => {
                    Object.defineProperty(document, 'hidden', { configurable: true, get: () => hidden });
                    document.dispatchEvent(new Event('visibilitychange'));
                };
            }
            """);
        await page.GetByTestId("world-location-greenwood-forest").ClickAsync();
        await page.GetByTestId(Chop).ClickAsync();
        await page.GetByTestId("world-party-protagonist").ClickAsync();
        await page.GetByTestId("world-back").ClickAsync();

        async Task<int> DrawsInTwoSecondsAsync()
        {
            await page.EvaluateAsync("() => { window.draws = 0; }");
            await page.WaitForTimeoutAsync(2000);
            return await page.EvaluateAsync<int>("() => window.draws");
        }

        Assert.IsGreaterThan(10, await DrawsInTwoSecondsAsync(), "A walking hero is animated.");
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        Assert.IsLessThanOrEqualTo(4, await DrawsInTwoSecondsAsync(), "With reduced motion, only the snapshots move the hero.");
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
        await page.EvaluateAsync("() => window.setHidden(true)");
        Assert.AreEqual(0, await DrawsInTwoSecondsAsync(), "Nothing is drawn while hidden.");
        await page.EvaluateAsync("() => window.setHidden(false)");
        Assert.IsGreaterThan(5, await DrawsInTwoSecondsAsync(), "Drawing resumes.");
        await AssertHealthyAsync(page);
    }
}
