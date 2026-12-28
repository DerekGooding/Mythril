using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>
/// Takes the pictures in the README. Only runs when MYTHRIL_SCREENSHOTS names the folder to put them in:
/// <c>MYTHRIL_SCREENSHOTS=docs/screenshots dotnet test Mythril.E2E --filter ClassName=Mythril.E2E.ReadmeScreenshots</c>
/// </summary>
[TestClass]
public class ReadmeScreenshots : WorldTestBase
{
    private const string Save = $$"""
        { "CompletedQuests": ["Prologue", "Help Around the Village", "Visit Starting Town", "Learn About Cadences", "Learn about Greenwood Forest", "Learn about the Mines",
            "Recover the Ancient Tome", "Gather Moonberries", "Hunt Goblins", "Chop Wood", "Ancient Inscriptions"],
          "StoryOrder": ["Prologue", "Learn About Cadences", "Learn about Greenwood Forest", "Learn about the Mines", "Recover the Ancient Tome"],
          "UnlockedLocations": ["Village", "Greenwood Forest", "Forgotten Mines", "Ancient Ruins", "Sacred Grove", "Ancient Library"],
          "UnlockedCadences": ["Recruit", "Apprentice", "Student", "Arcanist"],
          "UnlockedAbilities": ["Recruit:AutoQuest I", "Recruit:J-Str", "Apprentice:Refine Fire", "Student:Refine Ice"],
          "AssignedCadences": [{ "CadenceName": "Recruit", "CharacterName": "Protagonist" }, { "CadenceName": "Student", "CharacterName": "Wifu" },
            { "CadenceName": "Arcanist", "CharacterName": "Himbo" }],
          "Junctions": [{ "CharacterName": "Protagonist", "StatName": "Strength", "MagicName": "Fire I" }],
          "CharacterStatBoosts": { "Protagonist": { "Strength": 20 }, "Wifu": { "Speed": 30 }, "Himbo": { "Strength": 30, "Magic": 40, "Speed": 30 } },
          "HasSeenPaceNote": true, "CurrentTime": 5400, "LastSaveTime": "{{SaveTime}}",
          "Inventory": { "Gold": 4200, "Fire I": 26, "Ice I": 18, "Basic Gem": 9, "Log": 34, "Iron Ore": 22, "Moonberry": 40, "Mana Leaf": 17, "Potion": 6, "Web": 25, "Herb": 12 },
        """;

    private static string Task(string hero, string quest, int done, int duration) => $$"""
        { "ItemName": "{{quest}}", "ItemType": "Quest", "CharacterName": "{{hero}}", "SecondsElapsed": {{done}}, "DurationSeconds": {{duration}}, "StartTime": "2026-12-26T12:00:00", "Description": "" }
        """;

    private static string At(string location) => $$"""
        "CharacterLocations": { "Protagonist": "{{location}}", "Wifu": "{{location}}", "Himbo": "{{location}}" }
        """;

    private static readonly (string File, bool Phone, string State, string[] Presses)[] _pictures =
    [
        ("map", false, At("Village"), []),
        ("forest", false, $"{At(Forest)}, \"ActiveQuests\": [{Task("Protagonist", "Hunt Goblins", 20, 60)}, {Task("Wifu", "Gather Moonberries", 30, 60)}, {Task("Himbo", "Chop Wood", 25, 60)}]",
            ["world-location-greenwood-forest"]),
        ("treant", false, $"{At("Sacred Grove")}, \"ActiveQuests\": [{Task("Protagonist", "Defeat Treant Guardian", 200, 480)}, {Task("Wifu", "Defeat Treant Guardian", 200, 480)}, {Task("Himbo", "Defeat Treant Guardian", 200, 480)}]",
            ["world-open-locations", "world-list-sacred-grove"]),
        ("map-phone", true, At("Village"), []),
        ("quests-phone", true, At("Village"), ["world-location-greenwood-forest"]),
        ("hero-phone", true, At("Village"), ["world-hero-protagonist"]),
    ];

    public static IEnumerable<object[]> Files => _pictures.Select(p => new object[] { p.File });

    [TestMethod]
    [DynamicData(nameof(Files))]
    public async Task TakeAsync(string file)
    {
        var folder = Environment.GetEnvironmentVariable("MYTHRIL_SCREENSHOTS");
        if (string.IsNullOrEmpty(folder)) Assert.Inconclusive("Set MYTHRIL_SCREENSHOTS to take the pictures.");

        var root = AppDomain.CurrentDomain.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "Mythril.sln"))) root = Path.GetDirectoryName(root)!;
        var (_, phone, state, presses) = _pictures.Single(p => p.File == file);
        var page = await OpenAsync("", "world-hero-himbo", phone ? 390 : 1280, phone ? 780 : 720, phone, $"{Save} {state} }}");
        foreach (var press in presses) await PressAsync(page.GetByTestId(press), phone);
        await page.WaitForTimeoutAsync(4500); // The art is loaded, and a hero is in the middle of the work, not at the hit, which turns a monster white.
        await page.ScreenshotAsync(new() { Path = Path.Combine(root, folder, $"{file}.png") });
        await AssertHealthyAsync(page);
    }
}
