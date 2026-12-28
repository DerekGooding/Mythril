using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>What the world screen tells the player, in the picture itself.</summary>
[TestClass]
public class WorldNoticeTests : WorldTestBase
{
    private const string Mines = "Forgotten Mines", Ruins = "Ancient Ruins";

    private static string Save(string locations, string missing = "", params (string Hero, string Quest)[] tasks)
    {
        string[] done = ["Prologue", "Help Around the Village", "Visit Starting Town", "Learn about Greenwood Forest", "Learn about the Mines", "Unlock Mining", "Hunt Bats",
            "Recover the Ancient Tome", "Gather Moonberries", "Defeat Treant Guardian"];
        return $$"""
            { "CompletedQuests": ["{{string.Join("\", \"", done.Where(d => d != missing))}}"], "HasSeenPaceNote": true, "CurrentTime": 5400, "LastSaveTime": "{{SaveTime}}",
              "UnlockedLocations": ["Village", "{{Forest}}", "{{Mines}}", "{{Ruins}}", "Sacred Grove"], "Inventory": { "Gold": 100 }, "CharacterLocations": { {{locations}} },
              "UnlockedCadences": ["Recruit"],
              "ActiveQuests": [{{string.Join(", ", tasks.Select(t => $$"""
                { "ItemName": "{{t.Quest}}", "ItemType": "Quest", "CharacterName": "{{t.Hero}}", "SecondsElapsed": 54, "DurationSeconds": 60, "StartTime": "2026-12-26T12:00:00", "Description": "" }
                """))}}] }
            """;
    }

    private static string At(string ash, string rowan, string wren) => $"\"Protagonist\": \"{ash}\", \"Wifu\": \"{rowan}\", \"Himbo\": \"{wren}\"";

    private Task<IPage> OpenAsync(bool phone, string save) => OpenAsync("", "world-hero-himbo", phone ? 390 : 1366, phone ? 844 : 768, phone, save);

    private static async Task EnterAsync(IPage page, string place, bool phone)
    {
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId($"world-list-{place.ToLowerInvariant().Replace(' ', '-')}"), phone);
    }

    private static Task WaitForNoticeAsync(IPage page, string testId) =>
        Assertions.Expect(page.GetByTestId(testId).First).ToBeVisibleAsync(new() { Timeout = 30_000 });

    /// <summary>What a notice covers of the names and faces, or null. A hero's button is centred on them, so their face is in its upper half.</summary>
    private static Task<string?> FindCoveredAsync(IPage page) => page.EvaluateAsync<string?>(
        """
        () => {
            const stage = document.querySelector('.world-stage').getBoundingClientRect();
            const seen = element => getComputedStyle(element).visibility === 'visible';
            for (const rise of document.getAnimations().filter(a => a.animationName === 'notice-rise')) rise.currentTime = 0; // They start lowest.
            const notices = [...document.querySelectorAll('.notices > :not(.notice-floats), .notice-float')].filter(seen);
            const things = [...document.querySelectorAll('.world-name, .world-place > span, .story-card')].filter(seen).map(e => [e.textContent.trim(), e.getBoundingClientRect()]);
            for (const button of [...document.querySelectorAll('.world-stage [data-world-hero]')].filter(seen)) {
                const { x, y, width, height } = button.getBoundingClientRect();
                things.push([`the face of ${button.dataset.worldHero}`, new DOMRect(x + width * 0.3, y + height * 0.2, width * 0.4, height * 0.3)]);
            }
            for (const notice of notices) {
                const box = notice.getBoundingClientRect();
                if (box.left < stage.left || box.top < stage.top || box.right > stage.right || box.bottom > stage.bottom) return `${notice.textContent} leaves the picture`;
                for (const [name, other] of things) {
                    // Half a pixel can be lost where positions are rounded.
                    if (box.left < other.right - 1 && other.left < box.right - 1 && box.top < other.bottom - 1 && other.top < box.bottom - 1) return `${notice.textContent} covers ${name}`;
                }
            }
            return null;
        }
        """);

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task RepeatedQuest_LetsItsRewardRise_AndNothingElse(bool phone)
    {
        var page = await OpenAsync(phone, Save(At(Forest, "Village", "Village"), "", ("Protagonist", "Hunt Goblins")));
        await EnterAsync(page, Forest, phone);
        await WaitForNoticeAsync(page, "notice-floats");

        await Assertions.Expect(page.GetByTestId("notice-floats")).ToContainTextAsync("+100");
        Assert.AreEqual(0, await page.GetByTestId("notice-banner").CountAsync());
        Assert.IsNull(await FindCoveredAsync(page));
        Assert.IsTrue(await page.EvaluateAsync<bool>(
            "() => [...document.querySelectorAll('.notice-floats canvas')].every(c => c.getContext('2d').getImageData(0, 0, 16, 16).data.some(v => v))"), "An icon is empty.");
        Assert.AreEqual("none", await page.GetByTestId("notice-floats").EvaluateAsync<string>("e => getComputedStyle(e).pointerEvents"));
        await Assertions.Expect(page.GetByTestId("notice-floats")).ToHaveCountAsync(0);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task RewardOnTheMap_RisesFromAboveTheName(bool phone)
    {
        var page = await OpenAsync(phone, Save(At(Forest, "Village", "Village"), "", ("Protagonist", "Chop Wood")));
        await WaitForNoticeAsync(page, "notice-floats");
        Assert.IsNull(await FindCoveredAsync(page));
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task HeroElsewhere_IsShownByAPortrait(bool phone)
    {
        var page = await OpenAsync(phone, Save(At(Forest, "Village", Mines), "", ("Himbo", "Hunt Bats")));
        await EnterAsync(page, Forest, phone);
        await WaitForNoticeAsync(page, "notice-chips");

        await Assertions.Expect(page.GetByTestId("notice-chips")).ToContainTextAsync("+150");
        await Assertions.Expect(page.Locator("[data-notice-portrait='Himbo']")).ToBeVisibleAsync();
        Assert.AreEqual(0, await page.GetByTestId("notice-floats").CountAsync());
        Assert.IsNull(await FindCoveredAsync(page));
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Refusal_IsSaidByTheHero_BesideTheOpenPanel(bool phone)
    {
        var page = await OpenAsync(phone, Save(At(Mines, Mines, "Village")));
        await EnterAsync(page, Mines, phone);
        await PressAsync(page.GetByTestId("world-quest-mine-iron-ore"), phone);
        await PressAsync(page.GetByTestId("world-party-protagonist"), phone);

        await Assertions.Expect(page.GetByTestId("notice-bubble")).ToHaveTextAsync("I need 20 Strength.");
        await WaitForNoticeAsync(page, "notice-bubble");
        Assert.IsNull(await FindCoveredAsync(page));
        await Assertions.Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Ash needs 20 Strength for Mine Iron Ore.");
        await Assertions.Expect(page.GetByTestId("snackbar-message")).ToHaveCountAsync(0);

        // Rowan is in the scene as well, and Wren isn't.
        await PressAsync(page.GetByTestId("world-quest-mine-iron-ore"), phone);
        await PressAsync(page.GetByTestId("world-party-himbo"), phone);
        await Assertions.Expect(page.GetByTestId("notice-banner")).ToHaveTextAsync("I need 20 Strength.");
        await Assertions.Expect(page.Locator(".notice-banner [data-notice-portrait='Himbo']")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task QuestWithAStory_ShowsBesideItsCard_OnlyWhatThatLeavesOut(bool phone)
    {
        var page = await OpenAsync(phone, Save(At(Forest, Forest, "Sacred Grove"), "Defeat Treant Guardian", ("Himbo", "Defeat Treant Guardian")));
        await EnterAsync(page, Forest, phone);
        await WaitForNoticeAsync(page, "notice-banner");

        await Assertions.Expect(page.GetByTestId("story-card")).ToContainTextAsync("Defeat Treant Guardian");
        var banner = page.GetByTestId("notice-banner");
        await Assertions.Expect(banner).Not.ToContainTextAsync("Defeat Treant Guardian");
        await Assertions.Expect(banner).ToContainTextAsync("New place: Sun-drenched Plains");
        await Assertions.Expect(banner).ToContainTextAsync("+30");
        Assert.IsNull(await FindCoveredAsync(page));
        await AssertHealthyAsync(page);
    }

    /// <summary>The longest names of the game, three new places at once and rewards, on a narrow phone.</summary>
    [TestMethod]
    public async Task LongestBanner_LeavesMostOfTheSceneFree()
    {
        const string quest = "Learn about Greenwood Forest";
        var page = await NewPageAsync(new() { ViewportSize = new() { Width = 360, Height = 740 }, IsMobile = true, HasTouch = true, ServiceWorkers = ServiceWorkerPolicy.Block });
        await page.RouteAsync("**/content_graph.json*", async route =>
        {
            var content = System.Text.Json.Nodes.JsonNode.Parse(await (await route.FetchAsync()).TextAsync())!;
            var nodes = (content as System.Text.Json.Nodes.JsonArray ?? content["nodes"]!.AsArray()).Select(n => n!.AsObject()).ToList();
            var opener = nodes.Single(n => (string?)n["name"] == quest);
            opener["data"]!.AsObject().Remove("story");
            foreach (var place in new[] { "Sun-drenched Plains", Mines, "Ancient Library" })
                nodes.Single(n => (string?)n["name"] == place && (string?)n["type"] == "Location")["in_edges"]!["requires_quest"] = new System.Text.Json.Nodes.JsonArray((string)opener["id"]!);
            await route.FulfillAsync(new() { ContentType = "application/json", Body = content.ToJsonString() });
        });
        var save = Save(At("Sacred Grove", "Village", "Village"), quest, ("Protagonist", quest)).Replace($", \"{Mines}\"", "");
        await page.AddInitScriptAsync($"localStorage.setItem('mythril_save_v3', JSON.stringify({save}));");
        await page.GotoAsync(GameHost.Url);
        await WaitUntilVisibleAsync(page, "world-hero-himbo");
        await EnterAsync(page, "Village", phone: true);
        await WaitForNoticeAsync(page, "notice-banner");

        var banner = page.GetByTestId("notice-banner");
        await Assertions.Expect(banner).ToContainTextAsync(quest);
        await Assertions.Expect(banner).ToContainTextAsync("and 1 more");
        await page.ScreenshotAsync(new() { Path = Path.Combine(AppContext.BaseDirectory, "banner-longest.png") });
        var box = (await banner.BoundingBoxAsync())!;
        var scene = (await page.Locator(".world-stage").BoundingBoxAsync())!;
        Assert.IsLessThanOrEqualTo(scene.Height * 0.36, box.Height, "The banner takes more than about a third of the scene.");
        Assert.IsNull(await FindCoveredAsync(page));
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task ReducedMotion_ShowsNoticesInPlace()
    {
        var page = await OpenAsync(phone: true, Save(At(Mines, Mines, "Village")));
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await PressAsync(page.GetByTestId("world-open-cadences"), phone: true);
        await PressAsync(page.GetByTestId("pick-recruit"), phone: true);
        await PressAsync(page.GetByTestId("world-party-protagonist"), phone: true);
        await WaitForNoticeAsync(page, "notice-floats");
        Assert.AreEqual("none", await page.Locator(".notice-float").EvaluateAsync<string>("e => getComputedStyle(e).animationName"));
        await AssertHealthyAsync(page);
    }
}
