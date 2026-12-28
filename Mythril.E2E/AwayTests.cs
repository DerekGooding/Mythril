using System.Text.Json;
using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>Heroes go on working while the device sleeps.</summary>
[TestClass]
public class AwayTests : WorldTestBase
{
    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task TenMinutesAsleep_MoveTheQuestsByTenMinutes(bool phone)
    {
        var page = await NewPageAsync(new()
        {
            ViewportSize = new() { Width = phone ? 390 : 1366, Height = phone ? 844 : 768 },
            IsMobile = phone,
            HasTouch = phone,
            ServiceWorkers = ServiceWorkerPolicy.Block,
        });
        await page.Clock.InstallAsync();
        await page.AddInitScriptAsync("localStorage.getItem('mythril_save_v3') ?? localStorage.setItem('mythril_save_v3', JSON.stringify(" + $$"""
            { "CompletedQuests": ["Prologue", "Help Around the Village", "Learn about Greenwood Forest"], "UnlockedLocations": ["Village", "Greenwood Forest"],
              "UnlockedCadences": ["Recruit"], "UnlockedAbilities": ["Recruit:AutoQuest I"], "AssignedCadences": [{ "CadenceName": "Recruit", "CharacterName": "Wifu" }],
              "AutoQuestEnabled": { "Wifu": true }, "CharacterLocations": { "Protagonist": "{{Forest}}", "Wifu": "{{Forest}}" },
              "HasSeenPaceNote": true, "SeenContent": ["hero-names"], "LastSaveTime": "{{SaveTime}}",
              "ActiveQuests": [
                { "ItemName": "Map the Whispering Paths", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": 0, "DurationSeconds": 1800, "StartTime": "2026-12-26T12:00:00", "Description": "" },
                { "ItemName": "Chop Wood", "ItemType": "Quest", "CharacterName": "Wifu", "SecondsElapsed": 0, "DurationSeconds": 58, "StartTime": "2026-12-26T12:00:01", "Description": "" }] }
            """ + "));");
        await page.GotoAsync(GameHost.Url);
        await WaitUntilVisibleAsync(page, "world-hero-wifu");

        await page.Clock.FastForwardAsync("10:00");
        var card = page.GetByTestId("away-card");
        await Assertions.Expect(page.GetByTestId("away-time")).ToHaveTextAsync("Away 10 min");
        await Assertions.Expect(page.GetByTestId("away-hero-wifu")).ToContainTextAsync("× Chop Wood");
        await Assertions.Expect(page.GetByTestId("away-hero-protagonist")).ToContainTextAsync("Still on Map the Whispering Paths");
        await Assertions.Expect(page.GetByTestId("away-close")).ToBeFocusedAsync();
        await Assertions.Expect(page.GetByTestId("notice-banner")).ToHaveCountAsync(0);
        await page.WaitForFunctionAsync("() => [...document.querySelectorAll('[data-figure]')].every(c => c.getContext('2d').getImageData(0, 0, c.width, c.height).data.some(v => v))");
        var box = (await card.BoundingBoxAsync())!;
        Assert.IsTrue(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= page.ViewportSize!.Width && box.Y + box.Height <= page.ViewportSize.Height, "The card fits the screen.");
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"away-{(phone ? "phone" : "desktop")}.png") });
        await PressAsync(page.GetByTestId("away-close"), phone);
        await Assertions.Expect(card).ToHaveCountAsync(0);
        await PressAsync(page.GetByTestId("world-open-menu"), phone);

        await page.EvaluateAsync("() => dispatchEvent(new Event('pagehide'))");
        var save = JsonDocument.Parse(await page.EvaluateAsync<string>("() => localStorage.getItem('mythril_save_v3')")).RootElement;
        var walk = save.GetProperty("ActiveQuests").EnumerateArray().Single(q => q.GetProperty("ItemName").GetString() == "Map the Whispering Paths");
        var seconds = walk.GetProperty("SecondsElapsed").GetDouble();
        Assert.IsTrue(seconds is >= 600 and < 700, $"The quest moved by {seconds} seconds.");
        Assert.IsGreaterThanOrEqualTo(100, save.GetProperty("Inventory").GetProperty("Log").GetInt32());
        await AssertHealthyAsync(page);
    }
}
