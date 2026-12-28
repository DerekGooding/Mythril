using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>What the browser is told to play. Nobody listens, so the page notes every sound that starts by its length.</summary>
[TestClass]
public class SoundTests : WorldTestBase
{
    // The length of each effect in milliseconds, and nothing else, tells which one it is.
    private const int Axe = 280, Pickaxe = 360, Strike = 240, Defeat = 580, Complete = 720, Unlock = 1150, Tap = 60, Boss = 1440, Victory = 1940, Refused = 180;

    private static readonly string _forester = $$"""
        "CharacterLocations": { "Protagonist": "{{Forest}}" },
        "ActiveQuests": [{ "ItemName": "Chop Wood", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": 1, "DurationSeconds": 25,
          "StartTime": "2026-12-26T12:00:00", "Description": "" }],
        """;

    private readonly List<string> _requests = [];

    private async Task<IPage> OpenAndListenAsync(bool phone, string extra = "", string items = "")
    {
        var page = await OpenWorldAsync(phone, extra, items);
        page.Request += (_, request) =>
        {
            if (request.Url.EndsWith(".wav") || request.Url.EndsWith(".mp3")) _requests.Add(request.Url.Split('/')[^1]);
        };
        await page.EvaluateAsync(
            """
            () => {
                window.sounds = [];
                window.contexts = 0;
                const start = AudioBufferSourceNode.prototype.start;
                AudioBufferSourceNode.prototype.start = function (...args) {
                    window.sounds.push({ length: Math.round(this.buffer.duration * 100) * 10, loop: this.loop, from: args[1] ?? 0, loopStart: this.loopStart, loopEnd: this.loopEnd, at: performance.now() });
                    return start.apply(this, args);
                };
                const Original = window.AudioContext;
                window.AudioContext = class extends Original { constructor() { super(); window.contexts++; } };
                window.setHidden = hidden => {
                    Object.defineProperty(document, 'hidden', { configurable: true, get: () => hidden });
                    document.dispatchEvent(new Event('visibilitychange'));
                };
            }
            """);
        return page;
    }

    private string[] Music => [.. _requests.Where(r => Regex.IsMatch(r, @"-\d\.mp3$"))];

    /// <summary>The music is long, and the ambience of a place 24 seconds.</summary>
    private static Task WaitForTracksAsync(IPage page, int count) =>
        page.WaitForFunctionAsync("count => sounds.filter(s => s.loop && s.length > 60_000).length >= count", count, new() { Timeout = 20_000 });

    /// <summary>
    /// Loads these effects, and forgets that they were heard. The game drops a sound that is ready long after what the player
    /// saw, so on a busy computer the first one of its kind can be missing.
    /// </summary>
    private static async Task LoadAsync(IPage page, params string[] effects)
    {
        await page.Keyboard.PressAsync("Shift"); // Allows sound, and does nothing else.
        await page.EvaluateAsync(
            """
            async names => {
                const { play } = await import('./js/sound.js');
                for (const name of names) await play(name);
                await new Promise(resolve => setTimeout(resolve, 1300)); // Until they are over.
                sounds.length = 0;
            }
            """, effects);
    }

    private static Task<int[]> HeardAsync(IPage page) => page.EvaluateAsync<int[]>("() => sounds.filter(s => !s.loop).map(s => s.length)");

    private static Task WaitForSoundAsync(IPage page, int length, int times = 1) => page.WaitForFunctionAsync(
        "([length, times]) => sounds.filter(s => s.length === length).length >= times", new[] { length, times }, new() { Timeout = 40_000 });

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Sound_WaitsForAPress_AndLoadsOnlyWhatItPlays(bool phone)
    {
        var page = await OpenAndListenAsync(phone);
        await page.WaitForTimeoutAsync(1000);
        Assert.IsEmpty(_requests);
        Assert.AreEqual(0, await page.EvaluateAsync<int>("() => contexts"), "The browser would block it.");

        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await LoadAsync(page, "tap");
        await PressAsync(page.GetByTestId("world-open-cadences"), phone);
        await WaitForSoundAsync(page, Tap);
        Assert.AreSequenceEqual(new[] { "tap.wav" }, _requests);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Work_IsHeardInItsScene_AndNothingWhileHidden(bool phone)
    {
        var page = await OpenAndListenAsync(phone, _forester);
        await LoadAsync(page, "tap", "complete");
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await WaitForSoundAsync(page, Tap);
        await page.WaitForTimeoutAsync(1600);
        CollectionAssert.DoesNotContain(await HeardAsync(page), Axe, "The map is quiet.");

        await PressAsync(page.GetByTestId("world-list-greenwood-forest"), phone);
        await WaitForSoundAsync(page, Axe, 2);
        await page.EvaluateAsync("() => { setHidden(true); sounds.length = 0; }");
        await page.WaitForTimeoutAsync(2000);
        Assert.IsEmpty(await HeardAsync(page));

        await page.EvaluateAsync("() => setHidden(false)");
        await WaitForSoundAsync(page, Complete);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task Monster_IsStruckAndDefeated()
    {
        var page = await OpenAndListenAsync(phone: false, _forester.Replace("Chop Wood", "Hunt Goblins"));
        await LoadAsync(page, "defeat");
        await PressAsync(page.GetByTestId("world-open-locations"), phone: false);
        await PressAsync(page.GetByTestId("world-list-greenwood-forest"), phone: false);

        await WaitForSoundAsync(page, Strike);
        await WaitForSoundAsync(page, Defeat);
        CollectionAssert.DoesNotContain(await HeardAsync(page), Axe);
        await AssertHealthyAsync(page);
    }

    private const string Construct = "Defeat the Mythril Construct";

    /// <summary>Opens a game that is ready for this fight, with the magic that the Construct costs.</summary>
    private Task<IPage> OpenFightAsync(string place, params (string Quest, double Elapsed, bool IsWaiting)[] tasks)
    {
        string[] done = ["Prologue", "Help Around the Village", "Gather Moonberries", "Defeat Treant Guardian", "Finding the Hearth", "Rekindling the Spark",
            "Power the Forge", "Hunt Sand-Sharks", "Defeat the Crystal Warden", "Set the Four Notes", "Raise the Conduit Line",
            "Catch the Lightning", "Swim to the Belfry", "Raise the Lesser Bells", .. place == "Void Rift" ? [Construct] : Array.Empty<string>()];
        string[] heroes = ["Protagonist", "Wifu", "Himbo"];
        return OpenAndListenAsync(phone: false, $$"""
            "CompletedQuests": ["{{string.Join("\", \"", done.Except(tasks.Select(t => t.Quest)))}}"],
            "CharacterLocations": { {{string.Join(", ", heroes.Select(h => $"\"{h}\": \"{place}\""))}} },
            "CharacterStatBoosts": { {{string.Join(", ", heroes.Select(h => $$"""
                "{{h}}": { "Strength": 200, "Vitality": 200, "Magic": 200, "Speed": 200, "Spirit": 200 }
                """))}} },
            "ActiveQuests": [{{string.Join(", ", tasks.Zip(heroes).Select(t => FormattableString.Invariant($$"""
                { "ItemName": "{{t.First.Quest}}", "ItemType": "Quest", "CharacterName": "{{t.Second}}", "SecondsElapsed": {{t.First.Elapsed}}, "DurationSeconds": 30,
                  "StartTime": "2026-12-26T12:00:00", "Description": "", "IsGathering": {{(t.First.IsWaiting ? "true" : "false")}} }
                """)))}}],
            """, """, "Fire I": 60, "Ice I": 60, "Earth I": 60, "Water I": 60""");
    }

    private static async Task EnterAsync(IPage page, string place)
    {
        await PressAsync(page.GetByTestId("world-open-locations"), phone: false);
        await PressAsync(page.GetByTestId($"world-list-{place.ToLowerInvariant().Replace(' ', '-')}"), phone: false);
    }

    [TestMethod]
    [DataRow("Sacred Grove", "Defeat Treant Guardian", "Hunt Thornlings", Strike)]
    [DataRow("Crystal Peaks", "Defeat the Crystal Warden", "Shatter the Crystals", Pickaxe)]
    [DataRow("Void Rift", "Defeat the Void Sovereign", "Seal Lesser Rift Nodes", Strike)]
    [DataRow("Mythril Sanctum", Construct, Construct, Strike)]
    [DataRow("Stormspire", "Defeat the Storm Warden", "Defeat the Storm Warden", Strike)]
    [DataRow("Drowned Belfry", "Defeat the Tide Warden", "Defeat the Tide Warden", Strike)]
    public async Task BossFight_IsHeardFromEveryHero(string place, string boss, string beside, int soundBeside)
    {
        var page = await OpenFightAsync(place, (boss, 1, false), (beside, 1.5, false), (beside, 2, false));
        await LoadAsync(page, "defeat");
        await EnterAsync(page, place);

        // One hero strikes every 1.4 seconds, so blows closer together come from different heroes.
        Task WaitForBlowsAsync(int length, int heroes) => page.WaitForFunctionAsync(
            """
            ([length, heroes]) => {
                const blows = sounds.filter(s => s.length === length);
                return blows.some((blow, i) => blows[i + heroes - 1]?.at - blow.at < 1200);
            }
            """, new[] { length, heroes });
        await WaitForBlowsAsync(Strike, soundBeside == Strike ? 3 : 1);
        if (soundBeside != Strike) await WaitForBlowsAsync(soundBeside, 2);
        await WaitForSoundAsync(page, Defeat);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task HeroesWhoWaitForTheParty_AreQuiet_UntilItStarts()
    {
        var page = await OpenFightAsync("Mythril Sanctum", (Construct, 0, true), (Construct, 0, true));
        await LoadAsync(page, "tap", "boss");
        await EnterAsync(page, "Mythril Sanctum");
        await WaitForSoundAsync(page, Tap); // So sound works, but two presses in quick succession can be one tap.
        await page.WaitForTimeoutAsync(3000);
        Assert.IsTrue((await HeardAsync(page)).All(s => s == Tap), "Heroes who wait don't fight.");

        await PressAsync(page.GetByTestId("world-quest-defeat-the-mythril-construct"), phone: false);
        await PressAsync(page.GetByTestId("world-party-himbo"), phone: false);
        await WaitForSoundAsync(page, Boss);
        await WaitForSoundAsync(page, Strike, 2);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task PartyQuest_FinishesWithOneChime()
    {
        var page = await OpenFightAsync("Mythril Sanctum", (Construct, 15, false), (Construct, 15, false), (Construct, 15, false));
        await LoadAsync(page, "victory", "complete", "unlock", "defeat");
        await EnterAsync(page, "Mythril Sanctum");
        await WaitForSoundAsync(page, Victory);
        await page.WaitForTimeoutAsync(1500);
        Assert.AreEqual(1, (await HeardAsync(page)).Count(s => s is Victory or Complete or Unlock));
        Assert.AreEqual(1, (await HeardAsync(page)).Count(s => s == Defeat));
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task ManySoundsAtOnce_AreOneSound_AndRepeatedOnesGetQuieter()
    {
        var page = await OpenAndListenAsync(phone: false);
        await LoadAsync(page, "complete", "craft", "unlock");

        await page.EvaluateAsync(
            """
            async () => {
                window.gains = [];
                const Original = window.GainNode;
                window.GainNode = class extends Original { constructor(context, options) { super(context, options); gains.push(options.gain); } };
                const { play } = await import('./js/sound.js');
                await Promise.all(Array.from({ length: 20 }, () => play('complete')));
                await play('craft');
                await play('unlock');
                await new Promise(resolve => setTimeout(resolve, 1300));
                await play('complete');
            }
            """);

        Assert.AreSequenceEqual(new[] { Complete, Unlock, Complete }, await HeardAsync(page), "Only an unlock may follow another chime at once.");
        var gains = await page.EvaluateAsync<double[]>("() => gains");
        Assert.IsLessThan(gains[0], gains[2]);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Volumes_AreKept_AndZeroIsSilent(bool phone)
    {
        var page = await OpenAndListenAsync(phone);
        await PressAsync(page.GetByTestId("world-open-menu"), phone);
        await Assertions.Expect(page.GetByTestId("volume-effects-value")).ToHaveTextAsync("70%");
        await Assertions.Expect(page.GetByTestId("volume-music-value")).ToHaveTextAsync("Off");

        await page.GetByTestId("volume-music").FillAsync("40");
        await page.GetByTestId("volume-effects").FillAsync("0");
        await Assertions.Expect(page.GetByTestId("volume-effects-value")).ToHaveTextAsync("Off");
        await page.EvaluateAsync("() => { sounds.length = 0; }");
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await page.WaitForTimeoutAsync(500);
        Assert.IsEmpty(await HeardAsync(page));

        await page.ReloadAsync();
        await WaitUntilVisibleAsync(page, "world-hero-wifu");
        await PressAsync(page.GetByTestId("world-open-menu"), phone);
        await Assertions.Expect(page.GetByTestId("volume-effects-value")).ToHaveTextAsync("Off");
        await Assertions.Expect(page.GetByTestId("volume-music-value")).ToHaveTextAsync("40%");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Music_PlaysOnlyWhenTurnedOn_AndGoesOnWhereItWasLeft(bool phone)
    {
        var page = await OpenAndListenAsync(phone);
        await LoadAsync(page, "tap");
        await PressAsync(page.GetByTestId("world-open-menu"), phone);
        await WaitForSoundAsync(page, Tap);
        await page.WaitForTimeoutAsync(500);
        Assert.IsEmpty(Music, "The music is off.");

        await page.GetByTestId("volume-music").FillAsync("50");
        await WaitForTracksAsync(page, 1);
        await page.WaitForTimeoutAsync(1500);
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await PressAsync(page.GetByTestId("world-list-village"), phone);
        await WaitForTracksAsync(page, 2);
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await WaitForTracksAsync(page, 3);
        Assert.AreSequenceEqual(new[] { "world-0.mp3", "plains-0.mp3", "world-0.mp3" }, Music);

        var tracks = await page.EvaluateAsync<double[][]>("() => sounds.filter(s => s.loop && s.length > 60_000).map(s => [s.from, s.loopStart, s.loopEnd, s.length / 1000])");
        Assert.AreEqual(tracks[0][1], tracks[0][0], 0.01, "It starts at the beginning.");
        Assert.IsGreaterThan(tracks[0][0] + 1, tracks[2][0], "The map's music goes on where it was left.");
        foreach (var track in tracks) Assert.IsLessThan(track[3], track[2], "The loop ends inside the file.");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task Music_HasTheVersionForTheNotesRecovered()
    {
        var page = await OpenAndListenAsync(phone: false, """
            "CompletedQuests": ["Prologue", "Help Around the Village", "Learn about Greenwood Forest", "Listen to the Root", "Listen to the Stone"],
            "CharacterLocations": { "Protagonist": "Stormspire" },
            "ActiveQuests": [{ "ItemName": "Listen to the Storm", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": 1, "DurationSeconds": 15,
              "StartTime": "2026-12-26T12:00:00", "Description": "" }],
            """);
        await PressAsync(page.GetByTestId("world-open-menu"), phone: false);
        await page.GetByTestId("volume-music").FillAsync("50");
        await WaitForTracksAsync(page, 1);
        Assert.AreEqual("world-2.mp3", Music[0]);

        // A note that comes back while the track plays adds its part without starting the track again.
        await WaitForTracksAsync(page, 2);
        Assert.AreEqual("world-3.mp3", Music[1]);
        Assert.IsGreaterThan(1.2, await page.EvaluateAsync<double>("() => sounds.filter(s => s.loop && s.length > 60_000)[1].from"));

        await PressAsync(page.GetByTestId("world-open-locations"), phone: false);
        await PressAsync(page.GetByTestId("world-list-greenwood-forest"), phone: false);
        await WaitForTracksAsync(page, 3);
        Assert.AreEqual("forest-1.mp3", Music[2]);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task BossMusic_PlaysWhileTheFightIsOnScreen()
    {
        var page = await OpenFightAsync("Mythril Sanctum", (Construct, 12, false), (Construct, 12, false), (Construct, 12, false));
        await PressAsync(page.GetByTestId("world-open-menu"), phone: false);
        await page.GetByTestId("volume-music").FillAsync("50");
        await WaitForTracksAsync(page, 1);
        await EnterAsync(page, "Mythril Sanctum");
        await WaitForTracksAsync(page, 2);
        Assert.AreEqual("boss-0.mp3", Music[^1]);

        await page.WaitForFunctionAsync("() => sounds.filter(s => s.loop && s.length > 60_000).length >= 3", null, new() { Timeout = 40_000 });
        Assert.StartsWith("library-", Music[^1], "The place has its own music again.");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Ambience_PlaysInAPlaceWithTheEffects_AndNotOnTheMap(bool phone)
    {
        var page = await OpenAndListenAsync(phone);
        await LoadAsync(page, "tap");
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await page.WaitForTimeoutAsync(1000);
        Assert.IsFalse(await page.EvaluateAsync<bool>("() => sounds.some(s => s.loop)"), "The map is quiet.");
        await page.EvaluateAsync(
            """
            () => {
                window.targets = [];
                const original = AudioParam.prototype.setTargetAtTime;
                AudioParam.prototype.setTargetAtTime = function (value, at, ...args) {
                    targets.push([value, at]);
                    return original.call(this, value, at, ...args);
                };
            }
            """);

        await PressAsync(page.GetByTestId("world-list-greenwood-forest"), phone);
        await page.WaitForFunctionAsync("() => sounds.some(s => s.loop)");
        CollectionAssert.Contains(_requests, "forest.mp3");
        var volumes = await page.EvaluateAsync<double[][]>("() => targets");
        Assert.HasCount(2, volumes);
        Assert.IsLessThan(volumes[0][0], volumes[1][0], "It gets quieter");
        Assert.IsGreaterThan(volumes[0][1] + 3, volumes[1][1], "once the player has noticed it.");
        Assert.IsEmpty(Music, "The music is off.");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task Ending_PlaysOnce_ThenTheMapAgain()
    {
        var page = await OpenAndListenAsync(phone: false, """
            "CompletedQuests": ["Prologue", "Help Around the Village", "Learn about Greenwood Forest", "Defeat the Void Sovereign", "Speak the Founders' Names"],
            "CharacterLocations": { "Protagonist": "Mythril Sanctum" }, "CharacterStatBoosts": { "Protagonist": { "Magic": 250 } },
            "ActiveQuests": [{ "ItemName": "Tune the Great Forge", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": 1, "DurationSeconds": 12,
              "StartTime": "2026-12-26T12:00:00", "Description": "" }],
            """);
        await page.EvaluateAsync(
            """
            () => {
                const start = AudioBufferSourceNode.prototype.start;
                AudioBufferSourceNode.prototype.start = function (...args) {
                    start.apply(this, args);
                    if (!this.loop && this.buffer.duration > 60) this.stop(this.context.currentTime + 2); // Nobody has to wait for the end.
                };
            }
            """);
        await PressAsync(page.GetByTestId("world-open-menu"), phone: false);
        await page.GetByTestId("volume-music").FillAsync("50");
        await WaitForTracksAsync(page, 1);

        await Assertions.Expect(page.GetByTestId("story-card")).ToContainTextAsync("A sixth note is sounding", new() { Timeout = 30_000 });
        await PressAsync(page.GetByTestId("story-close"), phone: false);
        await page.WaitForFunctionAsync("() => sounds.some(s => !s.loop && s.length > 60_000)", null, new() { Timeout = 20_000 });
        Assert.AreEqual("ending-0.mp3", Music[^1]);
        await WaitForTracksAsync(page, 2);
        Assert.StartsWith("world-", Music[^1]);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task WhatCantBeDone_IsHeard()
    {
        var page = await OpenFightAsync("Mythril Sanctum", (Construct, 0, true));
        await LoadAsync(page, "refused");
        await EnterAsync(page, "Mythril Sanctum");
        await PressAsync(page.GetByTestId("world-quest-defeat-the-mythril-construct"), phone: false);
        await PressAsync(page.GetByTestId("world-party-protagonist"), phone: false); // They have joined already.
        await WaitForSoundAsync(page, Refused);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task MissingFiles_AreOnlySilent()
    {
        var page = await OpenAndListenAsync(phone: false);
        await page.EvaluateAsync(
            """
            () => {
                window.missing = 0;
                const original = window.fetch;
                window.fetch = (url, ...args) => /\.(wav|mp3)$/.test(url)
                    ? (missing++ % 2 ? Promise.reject(new TypeError('offline')) : Promise.resolve(new Response('Not found', { status: 404 })))
                    : original(url, ...args);
            }
            """);

        await PressAsync(page.GetByTestId("world-open-menu"), phone: false);
        await page.GetByTestId("volume-music").FillAsync("50");
        await PressAsync(page.GetByTestId("world-open-locations"), phone: false);
        await PressAsync(page.GetByTestId("world-list-village"), phone: false);
        await PressAsync(page.GetByTestId("world-quest-help-around-the-village"), phone: false);
        await PressAsync(page.GetByTestId("world-party-wifu"), phone: false);

        await Assertions.Expect(page.GetByTestId("world-party-wifu")).ToContainTextAsync("Help Around the Village");
        Assert.IsEmpty(await HeardAsync(page));
        Assert.IsGreaterThan(0, await page.EvaluateAsync<int>("() => missing"));
        await AssertHealthyAsync(page);
    }
}
