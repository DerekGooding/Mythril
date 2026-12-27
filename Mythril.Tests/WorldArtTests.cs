using System.Buffers.Binary;
using System.Text.Json;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>
/// Rules for the art of the world screen. A wrong name in the manifest isn't an error in the game, which would draw a
/// placeholder instead.
/// </summary>
[TestClass]
public class WorldArtTests
{
    private const int MaximumBytes = 2 * 1024 * 1024;

    private static readonly string _folder = Path.Combine(RepoPaths.WwwRoot, "assets", "world");
    private static readonly JsonElement _manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, "manifest.json")),
        new JsonDocumentOptions { AllowDuplicateProperties = false }).RootElement; // A merge can leave an entry in twice, and the game would use the last.

    private static IEnumerable<JsonProperty> Entries(string name) => _manifest.GetProperty(name).EnumerateObject();
    private static int[] Numbers(JsonElement list) => [.. list.EnumerateArray().Select(n => n.GetInt32())];

    private static string[] ContentNames(string type) =>
        [.. JsonDocument.Parse(File.ReadAllText(RepoPaths.ContentGraph)).RootElement.EnumerateArray()
            .Where(n => n.GetProperty("type").GetString() == type)
            .Select(n => n.GetProperty("name").GetString()!)];

    // A PNG starts with an 8-byte signature and the 8-byte header of a chunk that begins with the width and the height.
    private static (int Width, int Height) SizeOf(string image)
    {
        var bytes = File.ReadAllBytes(Path.Combine(_folder, image)).AsSpan();
        return (BinaryPrimitives.ReadInt32BigEndian(bytes[16..]), BinaryPrimitives.ReadInt32BigEndian(bytes[20..]));
    }

    private static void AssertAllIn(IEnumerable<string> names, IEnumerable<string> known) =>
        Assert.IsEmpty(names.Except(known).ToList(), string.Join(", ", names.Except(known)));

    [TestMethod]
    public void Manifest_NamesThingsThatExist()
    {
        AssertAllIn(Entries("tasks").Select(t => t.Name), ContentNames("Quest"));
        AssertAllIn(Entries("scenes").Select(s => s.Name), ContentNames("Location"));
        AssertAllIn(_manifest.GetProperty("outfits").EnumerateArray().Select(o => o.GetString()!), ContentNames("Cadence"));
        AssertAllIn(Entries("heroes").Select(h => h.Name), TestEngineFactory.Create().Resources.Characters.Select(c => c.Name));

        var sheets = Entries("sheets").Select(s => s.Name).ToList();
        AssertAllIn(Entries("heroes").SelectMany(h => h.Value.EnumerateObject()).Select(v => v.Value.GetString()!), sheets);
        foreach (var task in Entries("tasks"))
        {
            if (task.Value.TryGetProperty("monster", out var monster)) AssertAllIn(["idle", "hit", "defeated"], ClipsOf(monster));
            if (task.Value.TryGetProperty("beside", out var beside)) AssertAllIn(["idle"], ClipsOf(beside));
            if (task.Value.TryGetProperty("prop", out var prop)) AssertAllIn([prop.GetString()!], Entries("sprites").Select(s => s.Name));
        }
    }

    private static IEnumerable<string> ClipsOf(JsonElement sheet) =>
        _manifest.GetProperty("sheets").GetProperty(sheet.GetString()!).GetProperty("clips").EnumerateObject().Select(c => c.Name);

    [TestMethod]
    public void EveryQuest_OfAPlaceWithAScene_HasAnAction()
    {
        var nodes = JsonDocument.Parse(File.ReadAllText(RepoPaths.ContentGraph)).RootElement.EnumerateArray().ToList();
        var names = nodes.ToDictionary(n => n.GetProperty("id").GetString()!, n => n.GetProperty("name").GetString()!);
        var scenes = Entries("scenes").Select(s => s.Name).ToList();
        var quests = nodes
            .Where(n => n.GetProperty("type").GetString() == "Location" && scenes.Contains(n.GetProperty("name").GetString()!))
            .SelectMany(n => n.GetProperty("out_edges").GetProperty("contains").EnumerateArray())
            .Select(q => names[q.GetProperty("targetId").GetString()!]);
        AssertAllIn(quests, Entries("tasks").Select(t => t.Name));
    }

    [TestMethod]
    public void EveryHero_HasEveryClipInEveryOutfit()
    {
        string[] outfits = ["base", .. _manifest.GetProperty("outfits").EnumerateArray().Select(o => o.GetString()!.ToLowerInvariant())];
        var jobs = Entries("tasks").Select(t => t.Value.GetProperty("clip").GetString()!).Distinct().ToList();
        foreach (var view in Entries("heroes").SelectMany(h => h.Value.EnumerateObject()))
        {
            string[] walks = view.Name == "map" ? ["walk_down", "walk_right", "walk_up", "walk_left"] : [];
            var clips = _manifest.GetProperty("sheets").GetProperty(view.Value.GetString()!).GetProperty("clips").EnumerateObject().Select(c => c.Name);
            AssertAllIn(outfits.SelectMany(o => walks.Append("idle").Concat(jobs).Select(c => $"{o}/{c}")), clips);
        }
    }

    [TestMethod]
    public void Frames_AreInsideTheirImages()
    {
        foreach (var sheet in Entries("sheets"))
        {
            var (width, height) = SizeOf(sheet.Value.GetProperty("image").GetString()!);
            var frame = Numbers(sheet.Value.GetProperty("frame"));
            var columns = sheet.Value.GetProperty("columns").GetInt32();
            Assert.AreEqual(width, columns * frame[0], sheet.Name);
            foreach (var clip in sheet.Value.GetProperty("clips").EnumerateObject())
            {
                var frames = clip.Value.GetProperty("frames").GetInt32();
                var last = clip.Value.GetProperty("start").GetInt32() + frames - 1;
                Assert.IsLessThanOrEqualTo(height, (last / columns + 1) * frame[1], $"{sheet.Name} {clip.Name}");
                if (clip.Value.TryGetProperty("order", out var order)) Assert.IsLessThan(frames, Numbers(order).Max(), $"{sheet.Name} {clip.Name}");
            }
        }

        var (propsWidth, propsHeight) = SizeOf(_manifest.GetProperty("props").GetString()!);
        foreach (var sprite in Entries("sprites"))
        {
            var box = Numbers(sprite.Value);
            Assert.IsTrue(box[0] + box[2] <= propsWidth && box[1] + box[3] <= propsHeight, sprite.Name);
        }
    }

    [TestMethod]
    public void Images_AreAllUsed_AndSmallEnoughToDownload()
    {
        List<string> used = [
            "manifest.json", _manifest.GetProperty("props").GetString()!, _manifest.GetProperty("tiles").GetProperty("image").GetString()!,
            .. Entries("sheets").Concat(Entries("scenes")).Select(e => e.Value.GetProperty("image").GetString()!)];
        var files = new DirectoryInfo(_folder).GetFiles();
        CollectionAssert.AreEquivalent(used, files.Select(f => f.Name).ToList());
        Assert.IsLessThan(MaximumBytes, files.Sum(f => f.Length));
    }
}
