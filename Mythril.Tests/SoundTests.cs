using System.Buffers.Binary;
using System.Text.Json;
using Mythril.Blazor.ViewModels;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>Rules for the sound files, which fail silently in the game, and when the game asks for a sound.</summary>
[TestClass]
public class SoundTests : BunitTestBase
{
    private const int HeaderBytes = 44;
    private const int MaximumBytes = 700 * 1024;
    private const int MaximumTrackBytes = 1300 * 1024;
    private const long MaximumMusicBytes = 22 * 1024 * 1024;
    private const long MaximumAmbienceBytes = 1200 * 1024;
    private const int MusicBytesPerSecond = 96_000 / 8;
    private const int AmbienceBytesPerSecond = 64_000 / 8;

    private static readonly string _folder = Path.Combine(RepoPaths.WwwRoot, "assets", "sound");
    private static readonly JsonElement _manifest = Read(Path.Combine(_folder, "manifest.json"));

    private static JsonElement Read(string file) => JsonDocument.Parse(File.ReadAllText(file)).RootElement;

    /// <summary>The files of each effect. Most have one, and those that repeat have several takes.</summary>
    private static Dictionary<string, string[]> Effects => _manifest.GetProperty("effects").EnumerateObject().ToDictionary(e => e.Name,
        e => e.Value.ValueKind == JsonValueKind.Array ? [.. e.Value.EnumerateArray().Select(f => f.GetString()!)] : new[] { e.Value.GetString()! });

    private static List<(string Name, string[] Versions, double Start, double End)> Tracks => TracksOf("music");

    private static List<(string Name, string[] Versions, double Start, double End)> TracksOf(string list) => [.. _manifest.GetProperty(list).EnumerateObject()
        .Where(t => t.Value.ValueKind == JsonValueKind.Object)
        .Select(t => (t.Name, t.Value.GetProperty("versions").EnumerateArray().Select(v => v.GetString()!).ToArray(),
            t.Value.GetProperty("start").GetDouble(), t.Value.GetProperty("end").GetDouble()))];

    private static void AssertCredited(IEnumerable<string> files)
    {
        var credits = File.ReadAllText(Path.Combine(RepoPaths.Root, "docs", "art-credits.md"));
        foreach (var file in files) Assert.Contains($"`{Path.GetFileName(file)}`", credits);
    }

    [TestMethod]
    public void Effects_CoverEverythingThatAsksForOne()
    {
        foreach (var sound in Enum.GetNames<GameSound>()) Assert.IsTrue(Effects.ContainsKey(sound.ToLowerInvariant()), sound);
        foreach (var name in new[] { "tap", "defeat" }) Assert.IsTrue(Effects.ContainsKey(name), name);

        var sheets = Read(Path.Combine(RepoPaths.WwwRoot, "assets", "world", "manifest.json")).GetProperty("sheets");
        var clips = sheets.GetProperty("protagonist_scene").GetProperty("clips");
        foreach (var job in _manifest.GetProperty("work").EnumerateObject())
        {
            Assert.IsTrue(clips.TryGetProperty("base/" + job.Name, out var clip), job.Name);
            Assert.IsLessThan(clip.GetProperty("frames").GetInt32(), job.Value.GetProperty("frame").GetInt32(), job.Name);
            Assert.IsTrue(Effects.ContainsKey(job.Value.GetProperty("effect").GetString()!), job.Name);
            if (job.Value.TryGetProperty("onMonster", out var other)) Assert.IsTrue(Effects.ContainsKey(other.GetString()!), job.Name);
        }
    }

    [TestMethod]
    public void Files_AreAllUsedAndCredited_AndSmallEnoughToDownload()
    {
        var files = new DirectoryInfo(_folder).GetFiles().Where(f => f.Name != "manifest.json").ToList();
        CollectionAssert.AreEquivalent(Effects.Values.SelectMany(f => f).ToList(), files.Select(f => f.Name).ToList());
        Assert.IsLessThan(MaximumBytes, files.Sum(f => f.Length));
        AssertCredited(files.Select(f => f.Name));
    }

    [TestMethod]
    public void Music_IsAllUsedAndCredited_AndSmallEnoughToDownload()
    {
        var files = new DirectoryInfo(Path.Combine(_folder, "music")).GetFiles();
        CollectionAssert.AreEquivalent(Tracks.SelectMany(t => t.Versions).ToList(), files.Select(f => $"music/{f.Name}").ToList());
        foreach (var file in files) Assert.IsLessThan(MaximumTrackBytes, file.Length, file.Name);
        Assert.IsLessThan(MaximumMusicBytes, files.Sum(f => f.Length));
        AssertCredited(files.Select(f => f.Name));
    }

    /// <summary>An encoder blurs both ends of a file, so the loop has to lie inside, and one version goes on where another was.</summary>
    [TestMethod]
    public void Music_LoopsInsideTheFile()
    {
        foreach (var (name, versions, start, end) in Tracks)
        {
            Assert.IsGreaterThanOrEqualTo(0.1, start, name);
            if (name != "Ending") Assert.IsGreaterThan(75, end - start, $"{name} would soon tire."); // The ending plays once.
            foreach (var version in versions)
            {
                var seconds = new FileInfo(Path.Combine(_folder, version)).Length / (double)MusicBytesPerSecond;
                Assert.IsInRange(end + 0.1, end + 0.5, seconds, version);
            }
        }
    }

    /// <summary>It starts to play whenever the player enters a place, so it is small, and is loaded one by one.</summary>
    [TestMethod]
    public void Ambience_IsAllUsedAndCredited_AndSmallEnoughToDownload()
    {
        var files = new DirectoryInfo(Path.Combine(_folder, "ambience")).GetFiles();
        CollectionAssert.AreEquivalent(TracksOf("ambience").SelectMany(t => t.Versions).Distinct().ToList(), files.Select(f => $"ambience/{f.Name}").ToList());
        Assert.IsLessThan(MaximumAmbienceBytes, files.Sum(f => f.Length));
        AssertCredited(files.Select(f => f.Name));
        foreach (var (name, versions, start, end) in TracksOf("ambience"))
        {
            Assert.IsGreaterThanOrEqualTo(0.1, start, name);
            var seconds = new FileInfo(Path.Combine(_folder, versions.Single())).Length / (double)AmbienceBytesPerSecond;
            Assert.IsInRange(end + 0.1, end + 0.5, seconds, name);
        }
    }

    [TestMethod]
    public void Ending_PlaysOnce_WhenTheStoryOfTheGameCloses()
    {
        Assert.IsTrue(_manifest.GetProperty("music").GetProperty("Ending").GetProperty("once").GetBoolean());
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        Assert.AreEqual(content.Story.All.Last(), content.Story.All.Single(a => a.HasSong));

        var last = content.Story.All.Last();
        var journal = Story.GetJournal(GameState.Initial with { CompletedQuests = [.. content.Quests.All.Select(q => q.Name)] }, content);
        Assert.AreEqual($"act-end:{last.Name}", journal.Single(e => e.HasSong).Id);
    }

    [TestMethod]
    public void Places_WithMusicOfTheirOwn_Exist()
    {
        var locations = Read(RepoPaths.ContentGraph).EnumerateArray()
            .Where(n => n.GetProperty("type").GetString() == "Location").Select(n => n.GetProperty("name").GetString()!).ToList();
        foreach (var place in _manifest.GetProperty("places").EnumerateObject())
        {
            Assert.Contains(place.Name, locations);
            foreach (var list in new[] { "music", "ambience" }) Assert.IsTrue(_manifest.GetProperty(list).TryGetProperty(place.Value.GetString()!, out _), place.Name);
        }
    }

    [TestMethod]
    public void Notes_WakeARegionEach_AndEachGivesTheMapAPart()
    {
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        var woken = content.Notes.All.Select(n => n.Region).ToList();

        Assert.IsNotEmpty(woken);
        CollectionAssert.AllItemsAreUnique(woken);
        CollectionAssert.IsSubsetOf(woken, content.Locations.All.Select(l => l.Type).ToList());
        Assert.IsGreaterThan(woken.Count, Tracks.Single(t => t.Name == "World").Versions.Length);
        foreach (var (name, versions, _, _) in Tracks.Where(t => woken.Contains(t.Name))) Assert.HasCount(2, versions, name);
    }

    [TestMethod]
    public void RecoveredNotes_ReachTheMusic_AndStayWhenTheyAreSpent()
    {
        Content.Notes.Load([new Note(SandboxContent.ChopWood, "Forest"), new Note(SandboxContent.HuntBats, "Mine")]);
        var forest = Content.Locations.All.First(l => l.Type == "Forest").Name;
        Assert.AreEqual((0, false), Heard(forest));

        GameStore.Dispatch(new CompleteQuestAction(Content.Quests.All.First(q => q.Name == SandboxContent.ChopWood)));

        Assert.AreEqual((1, true), Heard(forest));
        Assert.AreEqual((1, false), Heard(null), "The map only counts.");

        (int, bool) Heard(string? scene) => WorldSnapshot.Create(ResourceManager, scene) is var s ? (s.Notes, s.IsAwake) : default;
    }

    /// <summary>
    /// Clipping crackles, and a file that ends anywhere but in silence ends with a click. The script that makes the MP3 files
    /// checks them before they are encoded.
    /// </summary>
    [TestMethod]
    public void Files_NeitherClipNorClick()
    {
        foreach (var file in Effects.Values.SelectMany(f => f).Where(f => f.EndsWith(".wav")))
        {
            var bytes = File.ReadAllBytes(Path.Combine(_folder, file)).AsSpan(HeaderBytes);
            var samples = new double[bytes.Length / 2];
            for (var i = 0; i < samples.Length; i++) samples[i] = Math.Abs(BinaryPrimitives.ReadInt16LittleEndian(bytes[(2 * i)..]) / 32768.0);

            Assert.IsInRange(0.05, 0.71, samples.Max(), file); // From -26 to -3 dB of full scale.
            Assert.IsLessThan(0.01, samples[0], file);
            Assert.IsLessThan(0.01, samples[^1], file);
        }
    }

    [TestMethod]
    public void EveryRegion_HasMusicAndAmbience()
    {
        var regions = Read(RepoPaths.ContentGraph).EnumerateArray()
            .Where(n => n.GetProperty("type").GetString() == "Location")
            .Select(n => n.GetProperty("data").GetProperty("region_type").GetString()!)
            .Concat(_manifest.GetProperty("places").EnumerateObject().Select(p => p.Value.GetString()!)).Distinct().ToList();
        CollectionAssert.AreEquivalent(regions, _manifest.GetProperty("ambience").EnumerateObject().Select(m => m.Name).ToList());
        CollectionAssert.AreEquivalent(regions.Concat(["World", "Boss", "Ending"]).ToList(), _manifest.GetProperty("music").EnumerateObject().Select(m => m.Name).ToList());
    }

    [TestMethod]
    public void Bosses_AreTheMonstersInTheBackground()
    {
        var tasks = Read(Path.Combine(RepoPaths.WwwRoot, "assets", "world", "manifest.json")).GetProperty("tasks").EnumerateObject();
        var large = tasks.Where(t => t.Value.TryGetProperty("back", out var back) && back.GetBoolean()).Select(t => t.Name).ToList();
        var bosses = Read(RepoPaths.ContentGraph).EnumerateArray()
            .Where(n => n.GetProperty("data").TryGetProperty("boss", out var boss) && boss.GetBoolean()).Select(n => n.GetProperty("name").GetString()!).ToList();
        Assert.IsNotEmpty(bosses);
        // These two are machines for the whole party. Nobody fights them, so they have neither the music nor the sound of a win.
        string[] machines = ["Open the Sluice Gate", "Wake the Great Bellows"];
        CollectionAssert.AreEquivalent(large, bosses.Concat(machines).ToList(), "The scene plays the music, and the game the other sounds.");
    }

    private async Task<List<GameSound>> SoundsOfAsync(string quest)
    {
        List<GameSound> sounds = [];
        DashboardViewModel.OnSound += sounds.Add;
        var task = Content.Quests.All.First(q => q.Name == quest);
        ResourceManager.StartQuest(new QuestData(task, Content.QuestDetails[task]), ResourceManager.Characters[0]);
        for (var i = 0; i < 1000 && ResourceManager.ActiveQuests.Count > 0; i++) await DashboardViewModel.TickOnceAsync(0.25);
        return sounds;
    }

    [TestMethod]
    public async Task FinishedQuest_IsHeardOnce_AndArrivingIsNot() =>
        Assert.AreSequenceEqual(new[] { GameSound.Complete }, await SoundsOfAsync(SandboxContent.ChopWood));

    [TestMethod]
    public async Task FinishedQuest_ThatBringsACadence_SoundsLikeAnUnlock()
    {
        var quest = Content.QuestToCadenceUnlocks.ByKey.First(u => u.Value.Length > 0).Key;
        Assert.AreSequenceEqual(new[] { GameSound.Unlock }, await SoundsOfAsync(quest.Name));
    }

    [TestMethod]
    public void Equipping_IsHeard()
    {
        List<GameSound> sounds = [];
        DashboardViewModel.OnSound += sounds.Add;
        DashboardViewModel.Assign(Cadences.All.First(), ResourceManager.Characters[0]);
        Assert.AreSequenceEqual(new[] { GameSound.Equip }, sounds);
    }
}
