using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>What the browser is told to play. Nobody listens, so the page notes every sound that starts by its length.</summary>
[TestClass]
public class SoundTests : WorldTestBase
{
    // The length of each effect in milliseconds, and nothing else, tells which one it is.
    private const int Axe = 260, Strike = 220, Defeat = 580, Complete = 720, Unlock = 1150, Tap = 60;

    private static readonly string _forester = $$"""
        "CharacterLocations": { "Protagonist": "{{Forest}}" },
        "ActiveQuests": [{ "ItemName": "Chop Wood", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": 1, "DurationSeconds": 25,
          "StartTime": "2026-12-26T12:00:00", "Description": "" }],
        """;

    private readonly List<string> _requests = [];

    private async Task<IPage> OpenAndListenAsync(bool phone, string extra = "")
    {
        var page = await OpenWorldAsync(phone, extra);
        page.Request += (_, request) =>
        {
            if (request.Url.EndsWith(".wav")) _requests.Add(request.Url.Split('/')[^1]);
        };
        await page.EvaluateAsync(
            """
            () => {
                window.sounds = [];
                window.contexts = 0;
                const start = AudioBufferSourceNode.prototype.start;
                AudioBufferSourceNode.prototype.start = function (...args) {
                    window.sounds.push({ length: Math.round(this.buffer.duration * 100) * 10, loop: this.loop });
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

    private static Task<int[]> HeardAsync(IPage page) => page.EvaluateAsync<int[]>("() => sounds.map(s => s.length)");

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
        await PressAsync(page.GetByTestId("world-open-locations"), phone: false);
        await PressAsync(page.GetByTestId("world-list-greenwood-forest"), phone: false);

        await WaitForSoundAsync(page, Strike);
        await WaitForSoundAsync(page, Defeat);
        CollectionAssert.DoesNotContain(await HeardAsync(page), Axe);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task ManySoundsAtOnce_AreOneSound_AndRepeatedOnesGetQuieter()
    {
        var page = await OpenAndListenAsync(phone: false);
        await PressAsync(page.GetByTestId("world-open-locations"), phone: false);
        await WaitForSoundAsync(page, Tap);

        await page.EvaluateAsync(
            """
            async () => {
                window.gains = [];
                const Original = window.GainNode;
                window.GainNode = class extends Original { constructor(context, options) { super(context, options); gains.push(options.gain); } };
                const { play } = await import('./js/sound.js');
                await play('complete'); // Loads it.
                await new Promise(resolve => setTimeout(resolve, 1300)); // Until it is over.
                sounds.length = gains.length = 0;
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
        await Assertions.Expect(page.GetByTestId("no-music")).ToBeVisibleAsync();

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
    public async Task Music_PlaysOnlyWhenTurnedOn_AndChangesWithTheRegion()
    {
        const int worldTrack = 380, plainsTrack = 360;
        var page = await OpenAndListenAsync(phone: false);
        await page.EvaluateAsync(
            """
            () => {
                const original = window.fetch;
                window.fetch = (url, ...args) => String(url).endsWith('sound/manifest.json')
                    ? Promise.resolve(Response.json({ effects: {}, work: {}, music: { World: 'gather.wav', Plains: 'pickaxe.wav' } }))
                    : original(url, ...args);
            }
            """);
        await PressAsync(page.GetByTestId("world-open-menu"), phone: false);
        await page.WaitForTimeoutAsync(500);
        Assert.IsEmpty(_requests, "The music is off.");

        await page.GetByTestId("volume-music").FillAsync("50");
        await WaitForSoundAsync(page, worldTrack);
        Assert.AreSequenceEqual(new[] { "gather.wav" }, _requests);
        await PressAsync(page.GetByTestId("world-open-locations"), phone: false);
        await PressAsync(page.GetByTestId("world-list-village"), phone: false);
        await WaitForSoundAsync(page, plainsTrack);
        Assert.IsTrue(await page.EvaluateAsync<bool>("() => sounds.every(s => s.loop)"));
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
                window.fetch = (url, ...args) => String(url).endsWith('.wav')
                    ? (missing++ % 2 ? Promise.reject(new TypeError('offline')) : Promise.resolve(new Response('Not found', { status: 404 })))
                    : original(url, ...args);
            }
            """);

        await PressAsync(page.GetByTestId("world-open-locations"), phone: false);
        await PressAsync(page.GetByTestId("world-list-village"), phone: false);
        await PressAsync(page.GetByTestId("world-quest-tutorial-section"), phone: false);
        await PressAsync(page.GetByTestId("world-party-wifu"), phone: false);

        await Assertions.Expect(page.GetByTestId("world-party-wifu")).ToContainTextAsync("Tutorial Section");
        Assert.IsEmpty(await HeardAsync(page));
        Assert.IsGreaterThan(0, await page.EvaluateAsync<int>("() => missing"));
        await AssertHealthyAsync(page);
    }
}
