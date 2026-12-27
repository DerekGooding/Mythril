using Microsoft.Playwright;

namespace Mythril.E2E;

[TestClass]
public class WorldBossTests : WorldTestBase
{
    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task ThreeHeroesAtTheSameBoss_LeaveTheMiddleFree(bool phone)
    {
        string[] heroes = ["protagonist", "wifu", "himbo"];
        var tasks = new[] { "Protagonist", "Wifu", "Himbo" }.Select((hero, i) => $$"""
            { "ItemName": "Defeat the Mythril Construct", "ItemType": "Quest", "CharacterName": "{{hero}}", "SecondsElapsed": 1, "DurationSeconds": 1800,
              "StartTime": "2026-12-26T12:00:0{{i}}", "Description": "" }
            """);
        var page = await OpenAsync("", "world-screen", phone ? 390 : 1366, phone ? 844 : 768, phone, $$"""
            { "CompletedQuests": ["Prologue", "Tutorial Section", "Rekindling the Spark", "Power the Forge", "Defeat the Crystal Warden", "Set the Four Notes"], "HasSeenPaceNote": true,
              "CharacterLocations": { "Protagonist": "Mythril Sanctum", "Wifu": "Mythril Sanctum", "Himbo": "Mythril Sanctum" }, "LastSaveTime": "{{DateTime.Now:O}}",
              "ActiveQuests": [{{string.Join(", ", tasks)}}] }
            """);
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-list-mythril-sanctum"), phone);

        // The art and the scene may take a moment, so wait for the last hero to stand to the right of the boss.
        await page.WaitForFunctionAsync(
            """
            () => {
                const stage = document.querySelector('.world-stage').getBoundingClientRect();
                const middle = stage.x + stage.width / 2, gap = stage.width * 0.08;
                const box = hero => document.querySelector(`[data-testid="world-hero-${hero}"]`).getBoundingClientRect();
                const names = [...document.querySelectorAll('.world-stage .world-name')].map(n => n.getBoundingClientRect());
                return ['protagonist', 'wifu'].every(h => box(h).x + box(h).width / 2 < middle - gap)
                    && box('himbo').x + box('himbo').width / 2 > middle + gap
                    && names.every(n => n.width === 0 || n.right < middle || n.left > middle);
            }
            """);
        foreach (var hero in heroes) await Assertions.Expect(page.GetByTestId($"world-hero-{hero}")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }
}
