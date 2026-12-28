using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>A place is muted until the last part of its story is done, and then its colour comes back.</summary>
[TestClass]
public class WorldColourTests : WorldTestBase
{
    [TestMethod]
    [DataRow(false, false, DisplayName = "Desktop, with a fade")]
    [DataRow(true, true, DisplayName = "Phone, with reduced motion")]
    public async Task Colour_ReturnsToAPlace_WhenItsStoryIsDone(bool phone, bool reducedMotion)
    {
        // The last part of the forest's story ends a few seconds after the page opens.
        var page = await OpenWorldAsync(phone, """
            "CompletedQuests": ["Prologue", "Help Around the Village", "Learn about Greenwood Forest", "Scatter the Goblin Camp", "Trail the Goblins North", "Hang the Storm Lanterns"],
            "CharacterLocations": { "Protagonist": "Greenwood Forest" },
            "ActiveQuests": [{ "ItemName": "Map the Whispering Paths", "ItemType": "Quest", "CharacterName": "Protagonist", "SecondsElapsed": 588,
              "DurationSeconds": 600, "StartTime": "2026-12-26T12:00:00", "Description": "" }],
            """);
        if (reducedMotion) await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await PressAsync(page.GetByTestId("world-location-greenwood-forest"), phone);
        await Assertions.Expect(page.GetByTestId("world-back")).ToBeVisibleAsync();
        await page.WaitForTimeoutAsync(300);
        var muted = await page.EvaluateAsync<double>(MeasureColour);

        await page.EvaluateAsync($"() => {{ window.colours = []; setInterval(() => window.colours.push(({MeasureColour})()), 100); }}");
        await page.WaitForFunctionAsync("before => window.colours.at(-1) > before * 1.4 && window.colours.slice(-5).every(c => c === window.colours.at(-1))", muted);
        var colours = await page.EvaluateAsync<double[]>("() => window.colours");
        var full = colours[^1];
        var isFading = colours.Any(c => c > muted + (full - muted) * 0.2 && c < muted + (full - muted) * 0.8);
        Assert.AreEqual(!reducedMotion, isFading, $"From {muted:F1} to {full:F1}: {string.Join(", ", colours.Select(c => $"{c:F1}"))}");

        // The colour stays, also when the place is opened again.
        await PressAsync(page.GetByTestId("world-back"), phone);
        await PressAsync(page.GetByTestId("world-location-greenwood-forest"), phone);
        await page.WaitForFunctionAsync($"before => ({MeasureColour})() > before * 1.4", muted);
        await AssertHealthyAsync(page);
    }

    /// <summary>How far the colours in the upper third of the scene are from grey. No hero stands there.</summary>
    private const string MeasureColour =
        """
        () => {
            const canvas = document.querySelector('.world-stage canvas');
            const { data } = canvas.getContext('2d').getImageData(0, 0, canvas.width, Math.floor(canvas.height / 3));
            let sum = 0;
            for (let i = 0; i < data.length; i += 4) sum += Math.max(data[i], data[i + 1], data[i + 2]) - Math.min(data[i], data[i + 1], data[i + 2]);
            return sum / data.length * 4;
        }
        """;
}
