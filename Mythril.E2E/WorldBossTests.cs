using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>A boss stands in the middle of its scene, where no hero and no name may hide it.</summary>
[TestClass]
public class WorldBossTests : WorldTestBase
{
    private const string Construct = "Defeat the Mythril Construct", Warden = "Defeat the Crystal Warden", Sovereign = "Defeat the Void Sovereign",
        Breach = "Hold the Breach";

    /// <param name="quests">What each hero does, in the order of the party. Null is nothing.</param>
    [TestMethod]
    [DataRow(false, "Mythril Sanctum", "Set the Four Notes", new[] { Construct, Construct, Construct }, DisplayName = "Desktop, everyone fights")]
    [DataRow(true, "Mythril Sanctum", "Set the Four Notes", new[] { Construct, Construct, Construct }, DisplayName = "Phone, everyone fights")]
    [DataRow(false, "Crystal Peaks", "", new[] { "High Altitude Survey", Warden, null }, DisplayName = "Desktop, one fights, one works, one waits")]
    [DataRow(true, "Crystal Peaks", "", new[] { "High Altitude Survey", Warden, null }, DisplayName = "Phone, one fights, one works, one waits")]
    [DataRow(false, "Void Rift", Construct, new[] { Sovereign, null, null }, DisplayName = "Desktop, one fights, two wait")]
    [DataRow(true, "Void Rift", Construct, new[] { Sovereign, null, null }, DisplayName = "Phone, one fights, two wait")]
    [DataRow(false, "Void Rift", Construct, new[] { Sovereign, Sovereign, Sovereign }, DisplayName = "Desktop, everyone fights the Sovereign")]
    [DataRow(true, "Void Rift", Construct, new[] { Sovereign, Sovereign, Sovereign }, DisplayName = "Phone, everyone fights the Sovereign")]
    [DataRow(false, "Void Rift", Construct, new[] { Breach, Breach, Breach }, DisplayName = "Desktop, everyone holds the breach")]
    [DataRow(true, "Void Rift", Construct, new[] { Breach, Breach, Breach }, DisplayName = "Phone, everyone holds the breach")]
    public async Task ABoss_IsNeverHidden(bool phone, string place, string completed, string?[] quests)
    {
        string[] heroes = ["Protagonist", "Wifu", "Himbo"];
        var tasks = heroes.Zip(quests).Where(pair => pair.Second is not null).Select((pair, i) => $$"""
            { "ItemName": "{{pair.Second}}", "ItemType": "Quest", "CharacterName": "{{pair.First}}", "SecondsElapsed": 1, "DurationSeconds": 1800,
              "StartTime": "2026-12-26T12:00:0{{i}}", "Description": "" }
            """);
        string[] done = ["Prologue", "Help Around the Village", "Finding the Hearth", "Rekindling the Spark", "Power the Forge", "Shatter the Crystals",
            .. place == "Crystal Peaks" ? Array.Empty<string>() : [Warden], .. completed.Split(',', StringSplitOptions.RemoveEmptyEntries)];
        var page = await OpenAsync("", "world-screen", phone ? 390 : 1366, phone ? 844 : 768, phone, $$"""
            { "CompletedQuests": ["{{string.Join("\", \"", done)}}"], "HasSeenPaceNote": true, "LastSaveTime": "{{SaveTime}}",
              "CharacterLocations": { {{string.Join(", ", heroes.Select(h => $"\"{h}\": \"{place}\""))}} }, "ActiveQuests": [{{string.Join(", ", tasks)}}] }
            """);
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId($"world-list-{place.ToLowerInvariant().Replace(' ', '-')}"), phone);

        // The art and the scene may take a moment.
        await page.WaitForFunctionAsync(
            """
            () => {
                const stage = document.querySelector('.world-stage').getBoundingClientRect();
                const middle = stage.x + stage.width / 2, gap = stage.width * 0.08;
                const box = element => element.getBoundingClientRect();
                const heroes = [...document.querySelectorAll('.world-stage [data-world-hero]')].map(box);
                const names = [...document.querySelectorAll('.world-stage [data-world-hero] .world-name')].map(box);
                return heroes.length === 3
                    && heroes.every(h => h.width > 0 && Math.abs(h.x + h.width / 2 - middle) > gap)
                    && names.every(n => n.right < middle || n.left > middle);
            }
            """);
        foreach (var hero in heroes) await Assertions.Expect(page.GetByTestId($"world-hero-{hero.ToLowerInvariant()}")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }
}
