using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>The screen at the end of the story.</summary>
[TestClass]
public class EndingTests : WorldTestBase
{
    [TestMethod]
    [DataRow(1366, 768, false, DisplayName = "Desktop")]
    [DataRow(390, 844, true, DisplayName = "Phone")]
    public async Task LastQuest_BringsTheEnding_WhichStaysAndComesBack(int width, int height, bool phone)
    {
        var page = await OpenAsync("", "world-hero-himbo", width, height, phone, $$"""
            { "CompletedQuests": ["Prologue", "Help Around the Village", "Learn about Greenwood Forest", "Defeat the Void Sovereign", "Speak the Founders' Names"],
              "UnlockedLocations": ["Village", "Greenwood Forest"], "HasSeenPaceNote": true, "SeenContent": ["hero-names"], "CurrentTime": 25920, "LastSaveTime": "{{SaveTime}}",
              "UnlockedCadences": ["Slayer", "Tide-Caller", "The Sentinel"], "AssignedCadences": [{ "CadenceName": "Slayer", "CharacterName": "Protagonist" },
                { "CadenceName": "Tide-Caller", "CharacterName": "Wifu" }, { "CadenceName": "The Sentinel", "CharacterName": "Himbo" }],
              "CharacterLocations": { "Protagonist": "Mythril Sanctum" }, "CharacterStatBoosts": { "Protagonist": { "Magic": 245 } },
              "ActiveQuests": [{ "ItemName": "Tune the Great Forge", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": 5, "DurationSeconds": 10,
                "StartTime": "2026-12-26T12:00:00", "Description": "" }] }
            """);
        await Assertions.Expect(page.GetByTestId("story-card")).ToContainTextAsync("A sixth note is sounding", new() { Timeout = 30_000 });
        await PressAsync(page.GetByTestId("story-close"), phone);

        var card = page.GetByTestId("end-card");
        await Assertions.Expect(card).ToContainTextAsync("Five notes, and then a sixth that nobody had heard before.");
        await Assertions.Expect(page.GetByTestId("end-time")).ToContainTextAsync("7 h 12 min");
        await Assertions.Expect(page.GetByTestId("end-hero-wifu")).ToContainTextAsync("Tide-Caller");
        await page.WaitForFunctionAsync("() => [...document.querySelectorAll('.ending canvas')].every(c => c.getContext('2d').getImageData(0, 0, c.width, c.height).data.some(v => v))");
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"ending-{width}.png") });
        Assert.IsTrue(await card.EvaluateAsync<bool>("card => card.scrollHeight <= card.clientHeight && card.scrollWidth <= card.clientWidth"), "All of it fits the screen.");

        await PressAsync(page.GetByTestId("end-journal"), phone);
        await Assertions.Expect(card).ToHaveCountAsync(0);
        await Assertions.Expect(page.GetByTestId("journal")).ToContainTextAsync("someone starts to hum");
        await PressAsync(page.GetByTestId("world-back"), phone);
        await PressAsync(page.GetByTestId("world-ending"), phone);
        await PressAsync(page.GetByTestId("end-close"), phone);
        await Assertions.Expect(page.GetByTestId("world-ending")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }
}
