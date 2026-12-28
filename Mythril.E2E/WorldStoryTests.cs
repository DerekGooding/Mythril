using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>The story, the names of the heroes and surge quests, as a player meets them.</summary>
[TestClass]
public class WorldStoryTests : WorldTestBase
{
    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task NewGame_TellsTheOpening_AndCanBePlayedAtOnce(bool phone)
    {
        var page = await OpenAsync("", "world-screen", phone ? 390 : 1366, phone ? 844 : 768, phone);
        var story = page.GetByTestId("story-card");
        await Assertions.Expect(story).ToContainTextAsync("Great Forge");
        await Assertions.Expect(story.Locator("img")).ToBeVisibleAsync();
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"story-{(phone ? "phone" : "desktop")}.png") });

        // The story stays on screen while the first quest is started.
        await PressAsync(page.GetByTestId("world-location-village"), phone);
        await PressAsync(page.GetByTestId("world-quest-prologue"), phone);
        await PressAsync(page.GetByTestId("world-party-wifu"), phone);
        await Assertions.Expect(page.GetByText("Completed: Prologue")).ToBeVisibleAsync(new() { Timeout = 20_000 });

        while (await story.CountAsync() > 0) await PressAsync(page.GetByTestId("story-close"), phone);
        await PressAsync(page.GetByTestId("world-back"), phone);
        await PressAsync(page.GetByTestId("names-offer-open"), phone);
        await page.GetByTestId("hero-name-wifu").FillAsync("Juniper 123");
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"names-{(phone ? "phone" : "desktop")}.png") });
        await PressAsync(page.GetByTestId("hero-names-save"), phone);
        await Assertions.Expect(page.GetByTestId("names-offer")).ToHaveCountAsync(0);
        await Assertions.Expect(page.GetByTestId("world-hero-wifu")).ToHaveAttributeAsync("title", "Juniper 123: Idle in Village");

        await page.ReloadAsync();
        await Assertions.Expect(page.GetByTestId("world-hero-wifu")).ToHaveAttributeAsync("title", "Juniper 123: Idle in Village", new() { Timeout = 30_000 });
        await AssertHealthyAsync(page);
    }

    /// <summary>The start of an act is the longest thing the story says. On the phone here, a CSS pixel is two pixels wide, as on most phones.</summary>
    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Opening_HidesNoFace_AndNotTheFirstPlaceToGo(bool phone)
    {
        var page = await NewPageAsync(new()
        {
            ViewportSize = new() { Width = phone ? 390 : 1366, Height = phone ? 844 : 768 }, IsMobile = phone, HasTouch = phone, DeviceScaleFactor = phone ? 2 : 1,
        });
        await page.GotoAsync(GameHost.Url);
        await WaitUntilVisibleAsync(page, "world-hero-himbo");
        const string covered = """
            () => {
                const cards = [...document.querySelectorAll('.story-card, .world-tip')].map(c => c.getBoundingClientRect());
                const things = [...document.querySelectorAll('[data-world-place="Village"] > span, .world-stage [data-world-hero]')].map(e => {
                    const { x, y, width, height } = e.getBoundingClientRect(); // The face is in the upper half of a hero's button.
                    return [e.textContent.trim(), x + width * 0.3, y + height * 0.1, x + width * 0.7, y + height * 0.5];
                });
                return things.filter(([, left, top, right, bottom]) => cards.some(c => c.left < right && left < c.right && c.top < bottom && top < c.bottom)).map(t => t[0]).join();
            }
            """;
        await Assertions.Expect(page.GetByTestId("story-card")).ToContainTextAsync("Great Forge");
        Assert.AreEqual("", await page.EvaluateAsync<string>(covered), "On the map.");

        await PressAsync(page.GetByTestId("world-location-village"), phone);
        await Assertions.Expect(page.GetByTestId("world-quest-prologue")).ToBeVisibleAsync();
        await page.WaitForTimeoutAsync(300); // Until the heroes have their places in the scene.
        Assert.AreEqual("", await page.EvaluateAsync<string>(covered), "In the scene.");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Journal_KeepsWhatWasTold(bool phone)
    {
        var page = await OpenWorldAsync(phone);
        await PressAsync(page.GetByTestId("world-open-menu"), phone);
        await PressAsync(page.GetByTestId("world-journal"), phone);
        var journal = page.GetByTestId("journal");
        await Assertions.Expect(journal).ToContainTextAsync("The hum stopped before noon.");
        await Assertions.Expect(journal).ToContainTextAsync("Long ago, the Great Forge kept the world in tune.");
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"journal-{(phone ? "phone" : "desktop")}.png") });
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task SurgeQuest_CountsDownToItsNextCharge(bool phone)
    {
        var page = await OpenAsync("", "world-hero-himbo", phone ? 390 : 1366, phone ? 844 : 768, phone, $$"""
            { "CompletedQuests": ["Prologue", "Help Around the Village", "Learn about Greenwood Forest", "Gather Moonberries", "Map the Whispering Paths"],
              "UnlockedLocations": ["Village", "Greenwood Forest"], "CharacterStatBoosts": { "Himbo": { "Speed": 40 } },
              "SurgeRecharge": { "Moon Harvest": 1190 }, "HasSeenPaceNote": true, "LastSaveTime": "{{SaveTime}}" }
            """);
        await PressAsync(page.GetByTestId("world-location-greenwood-forest"), phone);
        var charges = page.GetByTestId("world-quest-moon-harvest").GetByTestId("surge-charges");
        await Assertions.Expect(charges).ToContainTextAsync("1 of 3 charges · next in 9:");
        var before = await charges.TextContentAsync();
        await Assertions.Expect(charges).Not.ToHaveTextAsync(before!);

        await PressAsync(page.GetByTestId("world-quest-moon-harvest"), phone);
        await PressAsync(page.GetByTestId("world-party-himbo"), phone);
        await Assertions.Expect(charges).ToContainTextAsync("0 of 3 charges");
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, $"surge-{(phone ? "phone" : "desktop")}.png") });
        await PressAsync(page.GetByTestId("world-quest-moon-harvest"), phone);
        await PressAsync(page.GetByTestId("world-party-wifu"), phone);
        await Assertions.Expect(page.GetByText("Moon Harvest has no charges left.")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }
}
