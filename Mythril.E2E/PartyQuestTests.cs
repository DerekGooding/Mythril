using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>A quest for all three heroes, given to them by tap and by drag.</summary>
[TestClass]
public class PartyQuestTests : WorldTestBase
{
    private const string Boosts = """
        "CharacterStatBoosts": { "Protagonist": { "Strength": 130 }, "Wifu": { "Vitality": 120 }, "Himbo": { "Magic": 110, "Speed": 95 } }
        """;

    private static string Save(string place) => $$"""
        { "CompletedQuests": ["Prologue", "Help Around the Village", "Rekindling the Spark", "Power the Forge", "Defeat the Crystal Warden", "Set the Four Notes"], "HasSeenPaceNote": true,
          "MagicCapacity": 100, "Inventory": { "Fire I": 100, "Ice I": 100, "Earth I": 100, "Water I": 100 }, {{Boosts}},
          "CharacterLocations": { "Protagonist": "{{place}}", "Wifu": "{{place}}", "Himbo": "{{place}}" }, "LastSaveTime": "{{DateTime.Now:O}}" }
        """;

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task HeroesJoinOneByOne_AndTheQuestStartsWithTheThird(bool phone)
    {
        var page = await OpenAsync("", "world-screen", phone ? 390 : 1366, phone ? 844 : 768, phone, Save("Mythril Sanctum"));
        Task ShootAsync(string name) => page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"party-{name}-{(phone ? "phone" : "desktop")}.png") });
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-list-mythril-sanctum"), phone);

        var quest = page.GetByTestId("world-quest-defeat-the-mythril-construct");
        await PressAsync(quest, phone);
        await Assertions.Expect(quest.GetByTestId("party-strength")).ToContainTextAsync("100 Strength: Ash");
        await ShootAsync("picked");
        await PressAsync(page.GetByTestId("world-party-protagonist"), phone);
        await Assertions.Expect(page.GetByTestId("world-party-protagonist")).ToContainTextAsync("Waiting");
        await Assertions.Expect(page.GetByTestId("world-hint")).ToContainTextAsync("Who else joins");

        // Put the quest back, and give it to the second hero by drag.
        await PressAsync(quest, phone);
        await DragAsync(page, page.GetByTestId("world-grip-defeat-the-mythril-construct"), page.GetByTestId("world-party-wifu"), phone);
        await Assertions.Expect(quest.GetByTestId("party-vitality")).ToContainTextAsync("waiting there");
        await ShootAsync("waiting");

        await PressAsync(page.GetByTestId("world-party-protagonist"), phone);
        await Assertions.Expect(page.GetByTestId("world-wait")).ToHaveTextAsync("waiting for Wren");
        await ShootAsync("hero");
        await PressAsync(page.GetByTestId("world-back"), phone);

        await PressAsync(quest, phone);
        await PressAsync(page.GetByTestId("world-party-himbo"), phone);
        await Assertions.Expect(quest).ToBeDisabledAsync();
        await Assertions.Expect(quest.GetByTestId("party-magic")).ToContainTextAsync("at work");
        await page.WaitForTimeoutAsync(1500);
        await ShootAsync("started");
        await AssertHealthyAsync(page);
    }
}
