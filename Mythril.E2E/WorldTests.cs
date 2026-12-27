using System.Globalization;
using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>The prototype of the new main screen, opened with ?world=1.</summary>
[TestClass]
public class WorldTests : WorldTestBase
{
    private const string Chop = "world-quest-chop-wood";

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Tapping_SendsAHero_WhoWalksThereAndArrives(bool phone)
    {
        var page = await OpenWorldAsync(phone);
        await PressAsync(page.GetByTestId("world-location-greenwood-forest"), phone);
        await PressAsync(page.GetByTestId(Chop), phone);
        await PressAsync(page.GetByTestId("world-party-protagonist"), phone);
        await Assertions.Expect(page.GetByTestId("world-party-protagonist")).ToContainTextAsync("Walking to " + Forest);

        await PressAsync(page.GetByTestId("world-back"), phone);
        var hero = page.GetByTestId("world-hero-protagonist");
        await Assertions.Expect(hero).ToBeVisibleAsync();
        var (startX, _) = await CentreAsync(hero);
        await page.WaitForTimeoutAsync(3000);
        var (laterX, _) = await CentreAsync(hero);
        Assert.IsGreaterThan(startX + 5, laterX, "The hero should be walking along the road.");

        await Assertions.Expect(hero).ToHaveAttributeAsync("data-location", Forest, new() { Timeout = 30_000 });
        await Assertions.Expect(hero).ToHaveAttributeAsync("title", "Protagonist: Chop Wood");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, "world-hero-wifu", DisplayName = "Desktop, onto the hero in the scene")]
    [DataRow(true, "world-hero-wifu", DisplayName = "Phone, onto the hero in the scene")]
    [DataRow(true, "world-party-wifu", DisplayName = "Phone, onto the party row")]
    public async Task Dragging_AssignsTheQuestToThatHeroOnly(bool phone, string target)
    {
        var page = await OpenWorldAsync(phone);
        await PressAsync(page.GetByTestId("world-location-village"), phone);
        var hero = page.GetByTestId(target);
        await Assertions.Expect(hero).ToBeVisibleAsync();

        await DragAsync(page, page.GetByTestId("world-grip-visit-starting-town"), hero, phone);

        await Assertions.Expect(page.GetByTestId("world-party-wifu")).ToContainTextAsync("Visit Starting Town");
        await Assertions.Expect(page.GetByTestId("world-party-protagonist")).ToContainTextAsync("Idle");
        await Assertions.Expect(page.GetByTestId("world-party-himbo")).ToContainTextAsync("Idle");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task ExistingSave_KeepsJourneysAndHeroesElsewhere(bool phone)
    {
        var page = await OpenWorldAsync(phone, $$"""
            "CharacterLocations": { "Himbo": "Crystal Peaks" },
            "ActiveQuests": [{ "ItemName": "Travel to {{Forest}}", "ItemType": "Travel", "CharacterName": "Wifu",
                "SecondsElapsed": 3, "DurationSeconds": 10, "StartTime": "2026-12-26T12:00:00", "Description": "",
                "OriginLocation": "Village", "DestinationLocation": "{{Forest}}", "PendingQuestName": "Chop Wood" }],
            """);

        await Assertions.Expect(page.GetByTestId("world-hero-himbo")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("world-hero-himbo")).ToHaveAttributeAsync("data-location", "Crystal Peaks");
        var wifu = page.GetByTestId("world-hero-wifu");
        await Assertions.Expect(wifu).ToHaveAttributeAsync("title", $"Wifu: Walking to {Forest}");
        await Assertions.Expect(wifu).ToHaveAttributeAsync("data-location", Forest, new() { Timeout = 30_000 });
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, 2, 0.0, DisplayName = "Desktop, two together")]
    [DataRow(false, 2, 1.5, DisplayName = "Desktop, two in turn")]
    [DataRow(false, 3, 0.0, DisplayName = "Desktop, three together")]
    [DataRow(false, 3, 1.5, DisplayName = "Desktop, three in turn")]
    [DataRow(true, 2, 0.0, DisplayName = "Phone, two together")]
    [DataRow(true, 2, 1.5, DisplayName = "Phone, two in turn")]
    [DataRow(true, 3, 0.0, DisplayName = "Phone, three together")]
    [DataRow(true, 3, 1.5, DisplayName = "Phone, three in turn")]
    public async Task HeroesOnTheSameRoad_NeverHideEachOther(bool phone, int walking, double secondsApart)
    {
        string[] heroes = ["Protagonist", "Wifu", "Himbo"];
        // The journeys start one second after the page opens, or later for the heroes who leave in turn.
        var journeys = heroes.Take(walking).Select((hero, i) => $$"""
            { "ItemName": "Travel to {{Forest}}", "ItemType": "Travel", "CharacterName": "{{hero}}", "SecondsElapsed": {{(-1 - i * secondsApart).ToString(CultureInfo.InvariantCulture)}},
              "DurationSeconds": 10, "StartTime": "2026-12-26T12:00:0{{i}}", "Description": "", "OriginLocation": "Village",
              "DestinationLocation": "{{Forest}}", "PendingQuestName": "Chop Wood" }
            """);
        var page = await OpenWorldAsync(phone, $"""
            "ActiveQuests": [{string.Join(",", journeys)}],
            """);
        foreach (var hero in heroes)
        {
            await Assertions.Expect(page.GetByTestId("world-hero-" + hero.ToLowerInvariant()).GetByText(hero)).ToBeVisibleAsync();
        }

        // Heroes are apart when they are 32 art pixels away sideways or 30 up or down. One is 3 CSS pixels wide on
        // this desktop and 2 on this phone, and positions are rounded to whole ones.
        var hidden = await page.EvaluateAsync<string[]>(
            """
            async ([scale, seconds]) => {
                const hidden = [];
                const end = performance.now() + seconds * 1000;
                while (performance.now() < end) {
                    await new Promise(requestAnimationFrame);
                    const heroes = [...document.querySelectorAll('.world-stage [data-world-hero]')].map(e => [e.dataset.worldHero, e.getBoundingClientRect()]);
                    for (const [i, [a, p]] of heroes.entries()) {
                        for (const [b, q] of heroes.slice(i + 1)) {
                            const x = Math.abs(p.x - q.x) / scale, y = Math.abs(p.y - q.y) / scale;
                            if (x < 30.9 && y < 28.9) hidden.push(`${a} and ${b}: ${x.toFixed()}, ${y.toFixed()}`);
                        }
                    }
                }
                return hidden;
            }
            """, new[] { phone ? 2 : 3, 14 + walking * secondsApart });
        Assert.IsEmpty(hidden, string.Join("; ", hidden.Take(5)));

        for (var i = 0; i < heroes.Length; i++)
        {
            await Assertions.Expect(page.GetByTestId("world-hero-" + heroes[i].ToLowerInvariant()))
                .ToHaveAttributeAsync("data-location", i < walking ? Forest : "Village");
        }
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task HeroesWhoMeet_PassOnTwoSidesOfTheRoad(bool phone)
    {
        static string Journey(string hero, string from, string to, string quest) => $$"""
            { "ItemName": "Travel to {{to}}", "ItemType": "Travel", "CharacterName": "{{hero}}", "SecondsElapsed": -1, "DurationSeconds": 10,
              "StartTime": "2026-12-26T12:00:00", "Description": "", "OriginLocation": "{{from}}", "DestinationLocation": "{{to}}", "PendingQuestName": "{{quest}}" }
            """;
        var page = await OpenWorldAsync(phone, $$"""
            "CharacterLocations": { "Wifu": "{{Forest}}" },
            "ActiveQuests": [{{Journey("Protagonist", "Village", Forest, "Chop Wood")}}, {{Journey("Wifu", Forest, "Village", "Visit Starting Town")}}],
            """);

        // The larger of the distances sideways and up or down, in art pixels, whenever the two are nearest.
        var nearest = await page.EvaluateAsync<double>(
            """
            async scale => {
                const [a, b] = ['protagonist', 'wifu'].map(h => document.querySelector(`[data-testid="world-hero-${h}"]`));
                let nearest = Infinity;
                for (const end = performance.now() + 13000; performance.now() < end;) {
                    await new Promise(requestAnimationFrame);
                    const [p, q] = [a.getBoundingClientRect(), b.getBoundingClientRect()];
                    nearest = Math.min(nearest, Math.max(Math.abs(p.x - q.x), Math.abs(p.y - q.y)) / scale);
                }
                return nearest;
            }
            """, phone ? 2 : 3);
        Assert.IsGreaterThan(12.9, nearest, "They walked through each other.");
        Assert.IsLessThan(24, nearest, "They should have met.");
        await Assertions.Expect(page.GetByTestId("world-hero-wifu")).ToHaveAttributeAsync("data-location", "Village");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task RunningOneTimeQuest_ShowsWhoIsOnIt_AndCantBePicked(bool phone)
    {
        var page = await OpenWorldAsync(phone);
        await PressAsync(page.GetByTestId("world-location-village"), phone);
        var idle = page.GetByTestId("world-party-himbo");
        var hero = page.GetByTestId("world-party-wifu");
        await PressAsync(page.GetByTestId("world-quest-visit-starting-town"), phone);
        await PressAsync(hero, phone);

        var quest = page.GetByTestId("world-quest-visit-starting-town");
        await Assertions.Expect(quest).ToContainTextAsync("In progress: Wifu");
        await Assertions.Expect(quest).ToBeDisabledAsync();
        await Assertions.Expect(page.GetByTestId("world-grip-visit-starting-town")).ToHaveCountAsync(0);
        if (phone)
        {
            const string background = "element => getComputedStyle(element).backgroundColor";
            Assert.AreEqual(await idle.EvaluateAsync<string>(background), await hero.EvaluateAsync<string>(background),
                "A tapped button shouldn't stay filled.");
        }

        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task OnAPhone_TheSceneTakesOnlyTheRoomItNeeds()
    {
        var page = await OpenWorldAsync(phone: true);
        await PressAsync(page.GetByTestId("world-location-village"), phone: true);
        var panel = (await page.GetByTestId("world-panel").BoundingBoxAsync())!;
        // The scene is 180 art pixels high and an art pixel is one CSS pixel here (three device pixels in real life).
        Assert.AreEqual(180, panel.Y, 1);
        var tabs = (await page.GetByTestId("world-open-locations").Locator("..").BoundingBoxAsync())!;
        Assert.AreEqual(tabs.Y, panel.Y + panel.Height, 1);
        Assert.IsLessThan(70, tabs.Height);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "With its art")]
    [DataRow(true, DisplayName = "With placeholders for missing art")]
    public async Task Heroes_AreDrawn(bool artIsMissing)
    {
        var page = await OpenWorldAsync(phone: false);
        // Counts the animation frames of sprites: only those are drawn from a part of a larger image.
        await page.AddInitScriptAsync(
            """
            window.sprites = 0;
            const original = CanvasRenderingContext2D.prototype.drawImage;
            CanvasRenderingContext2D.prototype.drawImage = function (...args) {
                if (args.length === 9 && this.canvas.isConnected) window.sprites++;
                return original.apply(this, args);
            };
            """);
        var warnings = new List<string>();
        page.Console += (_, message) => { if (message.Text.Contains("art")) warnings.Add(message.Text); };
        if (artIsMissing)
        {
            // Playwright can't intercept what the game's service worker fetches.
            await page.AddInitScriptAsync(
                """
                const load = window.fetch;
                window.fetch = (url, ...rest) => String(url).endsWith('assets/world/manifest.json')
                    ? Promise.resolve(new Response('{}')) : load(url, ...rest);
                """);
        }
        await page.ReloadAsync();
        await WaitUntilVisibleAsync(page, "world-hero-himbo");

        if (artIsMissing) await page.WaitForTimeoutAsync(1500);
        else await page.WaitForFunctionAsync("() => window.sprites > 30");

        Assert.AreEqual(artIsMissing, await page.EvaluateAsync<bool>("() => window.sprites === 0"));
        Assert.HasCount(artIsMissing ? 1 : 0, warnings, string.Join("; ", warnings));
        await page.GetByTestId("world-location-village").ClickAsync();
        await Assertions.Expect(page.GetByTestId("world-hero-himbo")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task Drawing_StopsWhileThePageIsHidden_AndSlowsForReducedMotion()
    {
        var page = await OpenWorldAsync(phone: false);
        await page.EvaluateAsync(
            """
            () => {
                window.draws = 0;
                const original = CanvasRenderingContext2D.prototype.drawImage;
                CanvasRenderingContext2D.prototype.drawImage = function (...args) {
                    if (args.length === 3) window.draws++; // The background, once for every frame. Sprites pass more arguments.
                    return original.apply(this, args);
                };
                window.setHidden = hidden => {
                    Object.defineProperty(document, 'hidden', { configurable: true, get: () => hidden });
                    document.dispatchEvent(new Event('visibilitychange'));
                };
            }
            """);
        await page.GetByTestId("world-location-greenwood-forest").ClickAsync();
        await page.GetByTestId(Chop).ClickAsync();
        await page.GetByTestId("world-party-protagonist").ClickAsync();
        await page.GetByTestId("world-back").ClickAsync();

        async Task<int> DrawsInTwoSecondsAsync()
        {
            await page.EvaluateAsync("() => { window.draws = 0; }");
            await page.WaitForTimeoutAsync(2000);
            return await page.EvaluateAsync<int>("() => window.draws");
        }

        Assert.IsGreaterThan(10, await DrawsInTwoSecondsAsync(), "A walking hero is animated.");
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        Assert.IsLessThanOrEqualTo(4, await DrawsInTwoSecondsAsync(), "With reduced motion, only the snapshots move the hero.");
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
        await page.EvaluateAsync("() => window.setHidden(true)");
        Assert.AreEqual(0, await DrawsInTwoSecondsAsync(), "Nothing is drawn while hidden.");
        await page.EvaluateAsync("() => window.setHidden(false)");
        Assert.IsGreaterThan(5, await DrawsInTwoSecondsAsync(), "Drawing resumes.");
        await AssertHealthyAsync(page);
    }
}
