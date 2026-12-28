using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>The map and the scenes of the main screen.</summary>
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
        // The map follows the hero, so it is the place behind them that moves on the screen.
        async Task<float> WayFromTheVillageAsync() => (await CentreAsync(page.GetByTestId("world-location-village"))).X - (await CentreAsync(hero)).X;
        var start = await WayFromTheVillageAsync();
        await page.WaitForTimeoutAsync(3000);
        Assert.IsGreaterThan(start + 5, await WayFromTheVillageAsync(), "The hero should be walking along the road.");
        var middle = page.ViewportSize!.Width / 2;
        Assert.AreEqual(middle, (await CentreAsync(hero)).X, middle * 0.75f, "The map should follow the hero.");

        await Assertions.Expect(hero).ToHaveAttributeAsync("data-location", Forest, new() { Timeout = 30_000 });
        await Assertions.Expect(hero).ToHaveAttributeAsync("title", "Ash: Chop Wood");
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
        await Assertions.Expect(wifu).ToHaveAttributeAsync("title", $"Rowan: Walking to {Forest}");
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
        // The journeys start four seconds after the game does, or later for the heroes who leave in turn.
        var journeys = heroes.Take(walking).Select((hero, i) => $$"""
            { "ItemName": "Travel to {{Forest}}", "ItemType": "Travel", "CharacterName": "{{hero}}", "SecondsElapsed": {{(-4 - i * secondsApart).ToString(CultureInfo.InvariantCulture)}},
              "DurationSeconds": 10, "StartTime": "2026-12-26T12:00:0{{i}}", "Description": "", "OriginLocation": "Village",
              "DestinationLocation": "{{Forest}}", "PendingQuestName": "Chop Wood" }
            """);
        var page = await OpenWorldAsync(phone, $"""
            "ActiveQuests": [{string.Join(",", journeys)}],
            """);
        foreach (var (hero, name) in heroes.Zip(["Ash", "Rowan", "Wren"]))
        {
            await Assertions.Expect(page.GetByTestId("world-hero-" + hero.ToLowerInvariant()).Locator(".world-name").GetByText(name)).ToBeVisibleAsync();
        }

        // Heroes are apart when they are 32 art pixels away sideways or 30 up or down. One is 2 CSS pixels wide here, and
        // positions are rounded to whole ones.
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
            """, new[] { 2, 17 + walking * secondsApart });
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
            { "ItemName": "Travel to {{to}}", "ItemType": "Travel", "CharacterName": "{{hero}}", "SecondsElapsed": -4, "DurationSeconds": 10,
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
                for (const end = performance.now() + 16000; performance.now() < end;) {
                    await new Promise(requestAnimationFrame);
                    const [p, q] = [a.getBoundingClientRect(), b.getBoundingClientRect()];
                    nearest = Math.min(nearest, Math.max(Math.abs(p.x - q.x), Math.abs(p.y - q.y)) / scale);
                }
                return nearest;
            }
            """, 2);
        Assert.IsGreaterThan(12.9, nearest, "They walked through each other.");
        Assert.IsLessThan(24, nearest, "They should have met.");
        await Assertions.Expect(page.GetByTestId("world-hero-wifu")).ToHaveAttributeAsync("data-location", "Village");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(375, 667, true, DisplayName = "iPhone SE")]
    [DataRow(667, 375, true, DisplayName = "iPhone SE landscape")]
    [DataRow(412, 915, true, DisplayName = "Pixel 7")]
    [DataRow(915, 412, true, DisplayName = "Pixel 7 landscape")]
    [DataRow(820, 1180, false, DisplayName = "iPad Air")]
    [DataRow(1920, 1080, false, DisplayName = "Desktop")]
    public async Task Layout_FitsTheScreen(int width, int height, bool phone)
    {
        var page = await OpenAsync("", "world-screen", width, height, phone);
        await Assertions.Expect(page.GetByTestId("world-tip")).ToBeInViewportAsync(new() { Ratio = 1 });
        foreach (var panel in new[] { "locations", "inventory", "cadences", "workshop", "menu" })
        {
            await PressAsync(page.GetByTestId("world-open-" + panel), phone);
            await Assertions.Expect(page.GetByTestId("world-back")).ToBeInViewportAsync(new() { Ratio = 1 });
            var problems = await page.EvaluateAsync<string[]>(
                """
                () => [...document.querySelectorAll('.world *')]
                    .map(e => [e, e.getBoundingClientRect()])
                    .filter(([e, r]) => r.width > 0 && getComputedStyle(e).visibility !== 'hidden')
                    .filter(([e, r]) => r.right > innerWidth + 1 && !e.closest('.world-stage')
                        || e.matches('.px-button, .world-list button') && r.height < 44)
                    .map(([e, r]) => `${e.dataset.testid || e.className} ${Math.round(r.x)}, ${Math.round(r.width)}x${Math.round(r.height)}`)
                """);
            Assert.IsEmpty(problems, $"{panel}: {string.Join("; ", problems)}");
        }
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow("Sacred Grove", "Purify the Grove", "Gather Moonberries, Defeat Treant Guardian", false)]
    [DataRow("Sun-drenched Plains", "Hunt Sand-Sharks", "Defeat Treant Guardian", true)]
    [DataRow("Forgotten Mines", "Hunt Bats", "Learn about the Mines", false)]
    [DataRow("Crystal Peaks", "Shatter the Crystals", "Power the Forge, Finding the Hearth", true)]
    [DataRow("Tidal Caverns", "Harvest Sea-Life", "Hunt Sand-Sharks, Locate the Hidden Oasis", false)]
    [DataRow("Hidden Oasis", "Gather Luminous Algae", "Locate the Hidden Oasis", true)]
    [DataRow("Ancient Library", "Archive Sifting", "Ancient Inscriptions", false)]
    [DataRow("Ancient Ruins", "Ancient Inscriptions", "Recover the Ancient Tome", true)]
    [DataRow("Mythril Sanctum", "Spirit Walk", "Rekindling the Spark, Defeat the Mythril Construct", false)]
    [DataRow("Void Rift", "Breach the Rift", "Defeat the Mythril Construct", true)]
    public async Task OtherLocations_ShowAScene_AndTheirQuestsCanBeFinished(string location, string quest, string completed, bool phone)
    {
        var slug = location.ToLowerInvariant().Replace(' ', '-');
        var page = await OpenAsync("", "world-screen", phone ? 390 : 1366, phone ? 844 : 768, phone, $$$"""
            { "CompletedQuests": ["Prologue", "{{{completed.Replace(", ", "\", \"")}}}"], "HasSeenPaceNote": true, "Inventory": { "Cure I": 80, "Fire I": 30, "Potion": 20, "Lost Parchment": 30 }, "MagicCapacity": 100,
              "CharacterLocations": { "Wifu": "{{{location}}}", "Protagonist": "{{{location}}}" }, "LastSaveTime": "{{{SaveTime}}}",
              "CharacterStatBoosts": { "Wifu": { "Strength": 245, "Magic": 245, "Speed": 245, "Spirit": 245, "Vitality": 245 } },
              "ActiveQuests": [{ "ItemName": "{{{quest}}}", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": 1, "DurationSeconds": 3,
                "StartTime": "2026-12-26T12:00:00", "Description": "" }] }
            """);
        // The quest in the save finishes by itself, and a repeated or new one can be given to somebody else.
        await Assertions.Expect(page.GetByTestId("notices-spoken")).ToHaveTextAsync(new Regex($"Completed: {quest}|Earned: "), new() { Timeout = 20_000 });
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-list-" + slug), phone);
        await Assertions.Expect(page.GetByTestId("world-hero-wifu")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("world-hero-himbo")).ToBeHiddenAsync();
        Assert.IsGreaterThan(15, await CountColoursAsync(page), "The scene is empty.");

        await PressAsync(page.Locator("[data-testid^='world-quest-']:not([disabled])").First, phone);
        await PressAsync(page.GetByTestId("world-party-wifu"), phone);
        await Assertions.Expect(page.GetByTestId("world-party-wifu")).Not.ToContainTextAsync("Idle");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task LocationWithoutHeroes_StillShowsItsScene(bool phone)
    {
        var page = await OpenWorldAsync(phone);
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-list-greenwood-forest"), phone);

        await Assertions.Expect(page.GetByTestId("world-hero-wifu")).ToBeHiddenAsync();
        await page.WaitForTimeoutAsync(500);
        Assert.IsGreaterThan(15, await CountColoursAsync(page), "The scene is empty.");
        await AssertHealthyAsync(page);
    }

    /// <summary>
    /// A new size empties the canvas. The observer here runs after the one of the game and before the browser shows the
    /// frame, so it sees what the player sees.
    /// </summary>
    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task OpeningAndClosingPanels_NeverShowsAnEmptyCanvas(bool phone)
    {
        var page = await OpenWorldAsync(phone);
        await page.EvaluateAsync(
            """
            () => {
                window.frames = [];
                const canvas = document.querySelector('.world-stage canvas');
                new ResizeObserver(() => {
                    const data = canvas.getContext('2d').getImageData(0, canvas.height >> 1, canvas.width, 1).data;
                    const colours = new Set();
                    for (let i = 0; i < data.length; i += 4) colours.add(data[i] << 16 | data[i + 1] << 8 | data[i + 2]);
                    window.frames.push(colours.size);
                }).observe(canvas.parentElement);
            }
            """);

        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-list-village"), phone);
        await Assertions.Expect(page.GetByTestId("world-quest-help-around-the-village")).ToBeVisibleAsync();
        await PressAsync(page.GetByTestId("world-crumb-map"), phone);
        await Assertions.Expect(page.GetByTestId("world-panel")).ToHaveCountAsync(0);

        // The first look, and one for each time that the panel changed the size.
        await page.WaitForFunctionAsync("() => frames.length > 2");
        var frames = await page.EvaluateAsync<int[]>("() => frames");
        Assert.IsGreaterThan(1, frames.Min(), $"Colours in each frame: {string.Join(", ", frames)}");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Scene_IsShown_WhileTheArtIsStillLoading(bool phone)
    {
        var page = await NewPageAsync(phone
            ? new() { ViewportSize = new() { Width = 390, Height = 844 }, IsMobile = true, HasTouch = true }
            : new() { ViewportSize = new() { Width = 1366, Height = 768 } });
        // The art never comes, and neither does the moment in which the game stops waiting for it.
        await page.AddInitScriptAsync(
            """
            const load = window.fetch, wait = window.setTimeout;
            window.fetch = (url, ...args) => String(url).includes('assets/world/') ? new Promise(() => { }) : load(url, ...args);
            window.setTimeout = (action, delay, ...args) => delay === 3000 && String(action).includes('isReady') ? 0 : wait(action, delay, ...args);
            localStorage.setItem('mythril_save_v3', JSON.stringify({ HasSeenPaceNote: true, CompletedQuests: ['Prologue'] }));
            """);
        await page.GotoAsync(GameHost.Url);
        await WaitUntilVisibleAsync(page, "world-screen");
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-list-village"), phone);

        await Assertions.Expect(page.GetByTestId("world-hero-wifu")).ToBeVisibleAsync();
        Assert.IsGreaterThan(5, await CountColoursAsync(page), "The scene is empty.");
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
        await Assertions.Expect(quest).ToContainTextAsync("In progress: Rowan");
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
        await PressAsync(page.GetByTestId("world-location-village"), phone: false);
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
                    if (args.length === 3) window.draws++; // The land, once for every frame. Sprites pass more arguments.
                    return original.apply(this, args);
                };
                window.setHidden = hidden => {
                    Object.defineProperty(document, 'hidden', { configurable: true, get: () => hidden });
                    document.dispatchEvent(new Event('visibilitychange'));
                };
            }
            """);
        await PressAsync(page.GetByTestId("world-location-greenwood-forest"), phone: false);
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

    private static Task<int> CountColoursAsync(IPage page) =>
        page.EvaluateAsync<int>(
            """
            () => {
                const canvas = document.querySelector('.world-stage canvas');
                const data = canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height).data;
                const colours = new Set();
                for (let i = 0; i < data.length; i += 4) colours.add(data[i] << 16 | data[i + 1] << 8 | data[i + 2]);
                return colours.size;
            }
            """);

    /// <summary>A short quest can end while its hero still walks the last steps on the screen.</summary>
    [TestMethod]
    public async Task HeroWhoseTaskEndsOnTheRoad_StillArrives()
    {
        var page = await OpenWorldAsync(phone: false);
        await page.EvaluateAsync(
            """
            async () => {
                const { update } = await import('./js/world.js');
                const hero = (name, location, task) => ({ name, label: name, color: '#fff', location, cadences: [], task, isWaiting: false });
                const send = (location, task) => update({ scene: null, region: null, isRestored: true, unlocked: ['Village', 'Greenwood Forest'],
                    heroes: [hero('Protagonist', location, task), hero('Wifu', 'Village', null), hero('Himbo', 'Village', null)] });
                // Three times, because the page's own state can come in between.
                for (let i = 0; i < 3; i++) {
                    send('Village', { id: `walk ${i}-False`, name: 'Hunt Goblins', from: 'Village', to: 'Greenwood Forest', elapsed: 9.8, duration: 10 });
                    await new Promise(done => setTimeout(done, 50));
                    send('Greenwood Forest', null);
                    await new Promise(done => setTimeout(done, 250));
                }
            }
            """);
        await AssertHealthyAsync(page);
    }
}
