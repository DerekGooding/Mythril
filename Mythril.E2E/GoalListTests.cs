using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>What there is left to do, where to get what it needs, and how long it takes.</summary>
[TestClass]
public class GoalListTests : WorldTestBase
{
    private Task<IPage> OpenAsync(bool phone, string more = "") => OpenAsync("", "world-hero-himbo", phone ? 390 : 1366, phone ? 844 : 768, phone, $$"""
        { "CompletedQuests": ["Prologue", "Help Around the Village", "Visit Starting Town", "Learn about Greenwood Forest", "Learn about the Mines", "Recover the Ancient Tome", "Gather Moonberries", "Hunt Goblins"],
          "UnlockedLocations": ["Village", "Greenwood Forest", "Forgotten Mines", "Sacred Grove", "Ancient Ruins"], "UnlockedCadences": ["Recruit", "Student"],
          "HasSeenPaceNote": true, "SeenContent": ["hero-names"], {{more}} "Inventory": { "Gold": 100, "Log": 4, "Potion": 2 }, "LastSaveTime": "{{SaveTime}}" }
        """);

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task MissingItem_LeadsToTheQuestThatGivesIt(bool phone)
    {
        var page = await OpenAsync(phone, """ "PinnedGoals": ["ability:Student:Refine Fire"], """);
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-goals"), phone);
        await Assertions.Expect(page.GetByTestId("goals-pinned")).ToContainTextAsync("4/10 Log");
        var treant = page.GetByTestId("goals-open").GetByTestId("goal-defeat-treant-guardian");
        await Assertions.Expect(treant).ToContainTextAsync("Sacred Grove");

        // Pinning a quest takes it to the pins above, and to the list at the bottom of the screen.
        await PressAsync(page.GetByTestId("goal-pin-defeat-treant-guardian"), phone);
        await Assertions.Expect(page.GetByTestId("goals-pinned").GetByTestId("goal-defeat-treant-guardian")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("pinned-open-defeat-treant-guardian")).ToBeVisibleAsync();
        Assert.IsNull(await page.EvaluateAsync<string?>(
            """
            () => {
                for (const card of document.querySelectorAll('.goal')) {
                    const { left, right } = card.getBoundingClientRect();
                    for (const part of card.querySelectorAll('strong, .place, li, button')) {
                        const box = part.getBoundingClientRect();
                        if (box.left < left - 1 || box.right > right + 1) return `${part.textContent.trim()} leaves its card`;
                        if (part.matches('button') && box.height < 43) return `${part.textContent.trim()} is too low to tap`;
                    }
                }
                return null;
            }
            """));
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"goals-{(phone ? "phone" : "desktop")}.png") });

        await PressAsync(page.GetByTestId("goal-item-log"), phone);
        await Assertions.Expect(page.GetByTestId("item-panel")).ToContainTextAsync("You have 4.");
        await PressAsync(page.GetByTestId("world-back"), phone);
        await PressAsync(page.GetByTestId("goal-item-log"), phone);
        await PressAsync(page.GetByTestId("item-source-chop-wood"), phone);

        await PressAsync(page.GetByTestId("world-quest-chop-wood"), phone);
        await PressAsync(page.GetByTestId("world-party-wifu"), phone);
        await Assertions.Expect(page.GetByTestId("world-quest-chop-wood")).ToContainTextAsync("In progress: Rowan");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task RunningTask_CountsDown(bool phone)
    {
        var page = await OpenAsync(phone, """
             "CharacterLocations": { "Protagonist": "Greenwood Forest" }, "ActiveQuests": [{ "ItemName": "Chop Wood", "ItemType": "Quest", "CharacterName": "Protagonist",
             "SecondsElapsed": 0, "DurationSeconds": 100, "StartTime": "2026-12-26T12:00:00", "Description": "" }],
            """);
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-list-greenwood-forest"), phone);
        await ExpectToCountDownAsync(page.GetByTestId("world-quest-chop-wood").Locator(".world-workers"));
        await PressAsync(page.GetByTestId("world-party-protagonist"), phone);
        await ExpectToCountDownAsync(page.GetByTestId("world-time-left-0"));
        await AssertHealthyAsync(page);

        static async Task ExpectToCountDownAsync(ILocator time)
        {
            await Assertions.Expect(time).ToContainTextAsync("s left");
            await Assertions.Expect(time).Not.ToHaveTextAsync((await time.TextContentAsync())!);
        }
    }

    /// <summary>A stat that can't be used yet says why, also on a phone, where nothing shows a title.</summary>
    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task LockedStat_TellsWhatOpensIt(bool phone)
    {
        var page = await OpenAsync(phone);
        await PressAsync(page.GetByTestId("world-hero-himbo"), phone);
        await PressAsync(page.GetByTestId("world-stat-strength"), phone);
        await Assertions.Expect(page.GetByTestId("world-stat-locked")).ToHaveTextAsync("Strength is locked. Recruit can open it, but you haven't found everything it needs.");
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"locked-{(phone ? "phone" : "desktop")}.png") });
        await PressAsync(page.GetByTestId("world-magic-workshop"), phone);
        await Assertions.Expect(page.GetByTestId("world-open-workshop")).ToHaveAttributeAsync("aria-pressed", "true");
        await AssertHealthyAsync(page);
    }

    /// <summary>On a slow line, the first reward of a kind used to rise without its picture.</summary>
    [TestMethod]
    public async Task FirstReward_RisesWithItsPicture()
    {
        // The service worker would answer from its cache, where the test can't slow anything down.
        var page = await NewPageAsync(new() { ViewportSize = new() { Width = 1366, Height = 768 }, ServiceWorkers = ServiceWorkerPolicy.Block });
        await page.RouteAsync("**/sprites/log.png", async route =>
        {
            await Task.Delay(1500);
            await route.ContinueAsync();
        });
        await page.AddInitScriptAsync("localStorage.setItem('mythril_save_v3', JSON.stringify(" + $$"""
            { "CompletedQuests": ["Prologue", "Help Around the Village", "Learn about Greenwood Forest"], "UnlockedLocations": ["Village", "Greenwood Forest"], "HasSeenPaceNote": true,
              "SeenContent": ["hero-names"], "CharacterLocations": { "Protagonist": "Greenwood Forest" }, "Inventory": { "Gold": 100 }, "LastSaveTime": "{{SaveTime}}",
              "ActiveQuests": [{ "ItemName": "Chop Wood", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": 50, "DurationSeconds": 60, "StartTime": "2026-12-26T12:00:00", "Description": "" }] }
            """ + "));");
        await page.GotoAsync(GameHost.Url);
        var picture = page.Locator(".notice-floats [data-notice-item=log]");
        await Assertions.Expect(picture).ToBeAttachedAsync(new() { Timeout = 60_000 });
        await page.WaitForTimeoutAsync(100); // Painting waits for a promise, even for a picture that is there.
        Assert.IsTrue(await picture.EvaluateAsync<bool>("c => c.getContext('2d').getImageData(0, 0, c.width, c.height).data.some(v => v)"));
        await AssertHealthyAsync(page);
    }
}
