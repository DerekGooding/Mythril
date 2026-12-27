using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>An ability that costs something the player has never come across shows as "???".</summary>
[TestClass]
public class UnknownAbilityTests : WorldTestBase
{
    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Ability_ShowsItself_WhenTheLastItemIsFound(bool phone)
    {
        var page = await OpenAsync("", "world-hero-himbo", phone ? 390 : 1366, phone ? 844 : 768, phone, $$"""
            { "CompletedQuests": ["Prologue", "Tutorial Section", "Visit Starting Town", "Learn about Greenwood Forest"], "UnlockedLocations": ["Village", "Greenwood Forest"],
              "UnlockedCadences": ["Student"], "HasSeenPaceNote": true, "SeenContent": ["hero-names"], "CharacterLocations": { "Protagonist": "Greenwood Forest" },
              "Inventory": { "Gold": 100 }, "LastSaveTime": "{{SaveTime}}",
              "ActiveQuests": [{ "ItemName": "Chop Wood", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": 45, "DurationSeconds": 60, "StartTime": "2026-12-26T12:00:00", "Description": "" }] }
            """);
        await PressAsync(page.GetByTestId("world-open-cadences"), phone);
        await PressAsync(page.GetByTestId("cadence-toggle-student"), phone);
        var secrets = page.GetByTestId("ability-unknown");
        await Assertions.Expect(secrets.First).ToContainTextAsync("You haven't found everything it needs.");
        await Assertions.Expect(page.GetByText("Refine Fire")).ToHaveCountAsync(0);
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"unknown-{(phone ? "phone" : "desktop")}.png") });

        // Ash comes home with the first logs.
        await Assertions.Expect(page.GetByTestId("ability-known").Filter(new() { HasText = "Refine Fire" })).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await Assertions.Expect(page.GetByTestId("pick-student-refine-fire")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }
}
