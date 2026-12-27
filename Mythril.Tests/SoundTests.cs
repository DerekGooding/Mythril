using System.Buffers.Binary;
using System.Text.Json;
using Mythril.Blazor.ViewModels;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>Rules for the sound files, which fail silently in the game, and when the game asks for a sound.</summary>
[TestClass]
public class SoundTests : BunitTestBase
{
    private const int HeaderBytes = 44;
    private const int MaximumBytes = 300 * 1024;

    private static readonly string _folder = Path.Combine(RepoPaths.WwwRoot, "assets", "sound");
    private static readonly JsonElement _manifest = Read(Path.Combine(_folder, "manifest.json"));

    private static JsonElement Read(string file) => JsonDocument.Parse(File.ReadAllText(file)).RootElement;
    private static Dictionary<string, string> Effects => _manifest.GetProperty("effects").EnumerateObject().ToDictionary(e => e.Name, e => e.Value.GetString()!);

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
        var files = new DirectoryInfo(_folder).GetFiles("*.wav");
        CollectionAssert.AreEquivalent(Effects.Values.ToList(), files.Select(f => f.Name).ToList());
        Assert.IsLessThan(MaximumBytes, files.Sum(f => f.Length));

        var credits = File.ReadAllText(Path.Combine(RepoPaths.Root, "docs", "art-credits.md"));
        foreach (var file in files) Assert.Contains($"`{file.Name}`", credits);
    }

    /// <summary>Clipping crackles, and a file that ends anywhere but in silence ends with a click.</summary>
    [TestMethod]
    public void Files_NeitherClipNorClick()
    {
        foreach (var file in Effects.Values)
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
    public void Music_HasAPlaceForTheMapAndEveryRegion()
    {
        var regions = Read(RepoPaths.ContentGraph).EnumerateArray()
            .Where(n => n.GetProperty("type").GetString() == "Location")
            .Select(n => n.GetProperty("data").GetProperty("region_type").GetString()!)
            .Append("World").Distinct().ToList();
        CollectionAssert.AreEquivalent(regions, _manifest.GetProperty("music").EnumerateObject().Select(m => m.Name).ToList());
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
