using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>The checklist of what a pinned quest or ability needs.</summary>
[TestClass]
public class PinnedGoalTests : WorldTestBase
{
    /// <summary>As many pins as the game allows, on the usual phone and on a small one.</summary>
    [TestMethod]
    [DataRow(390, 844, 2, DisplayName = "Phone")]
    [DataRow(360, 640, 3, DisplayName = "Small phone")]
    public async Task ThreePins_LeaveTheSignAndTheHeroesFree(int width, int height, int density)
    {
        var page = await NewPageAsync(new() { ViewportSize = new() { Width = width, Height = height }, IsMobile = true, HasTouch = true, DeviceScaleFactor = density });
        await page.AddInitScriptAsync("localStorage.setItem('mythril_save_v3', JSON.stringify(" + $$"""
            { "CompletedQuests": ["Prologue", "Help Around the Village", "Visit Starting Town", "Learn about Greenwood Forest", "Learn about the Mines", "Gather Moonberries", "Hunt Goblins"],
              "UnlockedLocations": ["Village", "Greenwood Forest", "Forgotten Mines", "Sacred Grove"], "UnlockedCadences": ["Recruit", "Student"],
              "CharacterLocations": { "Protagonist": "Forgotten Mines", "Wifu": "Forgotten Mines", "Himbo": "Forgotten Mines" }, "HasSeenPaceNote": true, "SeenContent": ["hero-names"],
              "PinnedGoals": ["quest:Defeat Treant Guardian", "quest:Burn Back the Blight", "quest:Map the Whispering Paths"], "LastSaveTime": "{{SaveTime}}" }
            """ + "));");
        await page.GotoAsync(GameHost.Url);
        await WaitUntilVisibleAsync(page, "world-hero-himbo");
        await Assertions.Expect(page.GetByTestId("pinned-open-map-the-whispering-paths")).ToBeVisibleAsync();
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"pins-three-{width}.png") });
        var covered = await page.EvaluateAsync<string>(
            """
            () => {
                const { top } = document.querySelector('.pins').getBoundingClientRect();
                return [...document.querySelectorAll('.world-place > span, .world-stage [data-world-hero]')].filter(e => {
                    const box = e.getBoundingClientRect(); // The middle of a hero's button is the middle of the hero.
                    return getComputedStyle(e).visibility === 'visible' && (e.dataset.worldHero ? (box.top + box.bottom) / 2 : box.bottom) > top + 1;
                }).map(e => e.textContent.trim()).join();
            }
            """);
        Assert.AreEqual("", covered);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(1366, 768, false, DisplayName = "Desktop")]
    [DataRow(390, 844, true, DisplayName = "Phone")]
    [DataRow(667, 375, true, DisplayName = "Phone held sideways")]
    public async Task PinnedNeeds_StayInSight_AndTellWhenTheyAreMet(int width, int height, bool phone)
    {
        var page = await OpenAsync("", "world-hero-himbo", width, height, phone, $$"""
            { "CompletedQuests": ["Prologue", "Help Around the Village", "Visit Starting Town", "Learn about Greenwood Forest", "Learn about the Mines", "Gather Moonberries", "Hunt Goblins"],
              "UnlockedLocations": ["Village", "Greenwood Forest", "Forgotten Mines", "Sacred Grove"], "UnlockedCadences": ["Recruit", "Student"],
              "CharacterLocations": { "Protagonist": "Greenwood Forest", "Wifu": "Village", "Himbo": "Village" }, "HasSeenPaceNote": true, "SeenContent": ["hero-names"],
              "Inventory": { "Gold": 100, "Log": 4, "Fire I": 12, "Potion": 12 }, "LastSaveTime": "{{SaveTime}}",
              "ActiveQuests": [{ "ItemName": "Chop Wood", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": 0, "DurationSeconds": 45, "StartTime": "2026-12-26T12:00:00", "Description": "" }] }
            """);
        var pins = page.GetByTestId("pins");
        var isLow = height < 500;
        await Assertions.Expect(pins).ToBeHiddenAsync();

        // An ability that needs 10 Log, and a boss that needs potions and a strong hero.
        await PressAsync(page.GetByTestId("world-open-cadences"), phone);
        var pin = page.GetByTestId("goal-pin-student-refine-fire");
        await PressAsync(page.GetByText("Student", new() { Exact = true }).First, phone);
        await PressAsync(pin, phone);
        await Assertions.Expect(page.GetByTestId("pinned-state-student-refine-fire")).ToHaveTextAsync("0/1");
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-list-sacred-grove"), phone);
        await PressAsync(page.GetByTestId("goal-pin-defeat-treant-guardian"), phone);
        await Assertions.Expect(page.GetByTestId("pinned-state-defeat-treant-guardian")).ToHaveTextAsync("1/3");
        await ShootAsync("scene");
        await AssertInPlaceAsync();

        // Back on the map the list is still there, and the wood comes in.
        while (await page.GetByTestId("world-panel").IsVisibleAsync()) await PressAsync(page.GetByTestId("world-back"), phone);
        await ShootAsync("map");
        await AssertInPlaceAsync();
        await Assertions.Expect(page.GetByTestId("notice-banner")).ToContainTextAsync("Refine Fire", new() { Timeout = 60_000 });
        await Assertions.Expect(page.GetByTestId("pinned-state-student-refine-fire")).ToHaveTextAsync("Ready!");
        await ShootAsync("ready");
        if (!isLow) await Assertions.Expect(page.GetByTestId("pinned-student-refine-fire").GetByTestId("pinned-need")).ToHaveClassAsync(new Regex("met"));

        // The name leads to where it can be started.
        await PressAsync(page.GetByTestId("pinned-open-defeat-treant-guardian"), phone);
        await Assertions.Expect(page.GetByTestId("world-quest-defeat-treant-guardian")).ToBeVisibleAsync();

        await PressAsync(page.GetByTestId("unpin-student-refine-fire"), phone);
        await Assertions.Expect(page.GetByTestId("pinned-student-refine-fire")).ToHaveCountAsync(0);
        await page.ReloadAsync();
        await Assertions.Expect(page.GetByTestId("pinned-open-defeat-treant-guardian")).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await Assertions.Expect(page.GetByTestId("pinned-student-refine-fire")).ToHaveCountAsync(0);
        await AssertHealthyAsync(page);

        Task ShootAsync(string name) => page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"pins-{name}-{width}.png") });

        async Task AssertInPlaceAsync()
        {
            var covered = await page.EvaluateAsync<string?>(
                """
                () => {
                    const pins = document.querySelector('.pins').getBoundingClientRect();
                    if (pins.left < 0 || pins.right > innerWidth || pins.bottom > innerHeight) return 'It leaves the screen.';
                    const seen = [...document.querySelectorAll('.world-name, .world-place > span, .world-nav button, .world-panel')].filter(e => getComputedStyle(e).visibility === 'visible');
                    for (const other of seen) {
                        const box = other.getBoundingClientRect();
                        if (pins.left < box.right - 1 && box.left < pins.right - 1 && pins.top < box.bottom - 1 && box.top < pins.bottom - 1) return `It covers ${other.textContent.trim().slice(0, 40)}`;
                    }
                    return null;
                }
                """);
            Assert.IsNull(covered);
        }
    }
}
