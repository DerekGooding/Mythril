using Mythril.Blazor.ViewModels;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>Which sound the game asks for when something rarer than a finished quest happens.</summary>
[TestClass]
public class SoundCuesTests : BunitTestBase
{
    private readonly List<GameSound> _sounds = [];

    private Character Ash => ResourceManager.Characters[0];
    private Quest Goblins => Content.Quests.All.First(q => q.Name == SandboxContent.HuntGoblins);

    [TestInitialize]
    public void Listen()
    {
        DashboardViewModel.OnSound += _sounds.Add;
        InventoryManager.Add(Content.Items.All.First(i => i.Name == SandboxContent.Gold), 1000);
    }

    /// <summary>Changes the quest so that anyone can start it where they are.</summary>
    private QuestData Change(Func<QuestDetail, QuestDetail> change)
    {
        var detail = change(Content.QuestDetails[Goblins] with { DurationSeconds = 10, RequiredStats = [], Requirements = [] });
        Content.QuestDetails.ByKey[Goblins] = detail;
        Content.TravelRoutes.Load([]);
        return new QuestData(Goblins, detail);
    }

    /// <summary>Lets time pass, and returns what was heard since the last time.</summary>
    private async Task<GameSound[]> PassAsync(double seconds)
    {
        for (var i = 0; i < seconds * 2; i++) await DashboardViewModel.TickOnceAsync(0.5);
        GameSound[] heard = [.. _sounds];
        _sounds.Clear();
        return heard;
    }

    [TestMethod]
    public async Task Boss_IsHeardWhenTheFightStarts_AndWhenItIsWon()
    {
        ResourceManager.StartQuest(Change(d => d with { Type = QuestType.Single, IsBoss = true }), Ash);
        Assert.AreSequenceEqual(new[] { GameSound.Boss }, await PassAsync(5));
        Assert.AreSequenceEqual(new[] { GameSound.Victory }, await PassAsync(60));
    }

    [TestMethod]
    public async Task Party_IsHeardForEachHeroWhoWaits_AndTheBossWithTheLast()
    {
        var stats = new Dictionary<string, int> { [SandboxContent.Strength] = 1, [SandboxContent.Magic] = 1, [SandboxContent.Speed] = 1 };
        var party = Change(d => d with { Type = QuestType.Single, IsParty = true, IsBoss = true, RequiredStats = stats });
        foreach (var (index, expected) in new[] { GameSound.Party, GameSound.Party, GameSound.Boss }.Index())
        {
            ResourceManager.StartQuest(party, ResourceManager.Characters[index]);
            Assert.AreSequenceEqual(new[] { expected }, await PassAsync(1));
        }
    }

    [TestMethod]
    public async Task Note_HasItsOwnSound_AndOneOfAnUnknownRegionTheUsualOne()
    {
        var quest = Change(d => d with { Type = QuestType.Single });
        Content.Notes.Load([new Note(quest.Name, "Water"), new Note(SandboxContent.ChopWood, "Nowhere")]);

        ResourceManager.StartQuest(quest, Ash);
        Assert.AreSequenceEqual(new[] { GameSound.NoteWater }, await PassAsync(60));

        GameStore.Dispatch(new CompleteQuestAction(Content.Quests.All.First(q => q.Name == SandboxContent.ChopWood)));
        Assert.AreSequenceEqual(new[] { GameSound.Unlock }, await PassAsync(1));
    }

    [TestMethod]
    public async Task EveryNoteOfTheGame_HasASound()
    {
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(await File.ReadAllTextAsync(RepoPaths.ContentGraph));
        foreach (var note in content.Notes.All) Assert.IsTrue(Enum.TryParse<GameSound>($"Note{note.Region}", out _), note.Region);
    }

    [TestMethod]
    public async Task Story_IsHeardWithEachCard_AndActsHaveTheirOwn()
    {
        DashboardViewModel.Story.Tell([new("story:a", "A", ["One."]), new("act-end:b", "B", ["Two."]), new("act:c", "C", ["Three."])]);
        Assert.AreSequenceEqual(new[] { GameSound.Story }, await PassAsync(1));
        DashboardViewModel.CloseStory();
        Assert.AreSequenceEqual(new[] { GameSound.ActCloses }, await PassAsync(1));
        DashboardViewModel.CloseStory();
        Assert.AreSequenceEqual(new[] { GameSound.ActOpens }, await PassAsync(1));
        DashboardViewModel.CloseStory();
        Assert.IsEmpty(await PassAsync(1));
    }

    [TestMethod]
    public async Task Surge_IsHeardWhenAllItsChargesAreBack()
    {
        ResourceManager.PayCosts(Change(d => d with { Type = QuestType.Surge }));
        Assert.IsEmpty(await PassAsync(1));
        ResourceManager.Tick(SurgeQuests.RechargeSeconds);
        Assert.AreSequenceEqual(new[] { GameSound.Ready }, await PassAsync(1));
    }

    [TestMethod]
    public void Full_IsHeardAtMostOnceAMinute_AndMakesNoRoomForTheUsualChime()
    {
        var cues = new SoundCues(ResourceManager);
        var finished = new[] { new QuestProgress(new QuestData(Goblins, Content.QuestDetails[Goblins]), "", 10, Ash, 0) };
        GameSound? Hear(string lost) => cues.Hear(finished, false, false, [lost], null);

        Assert.AreEqual(GameSound.Full, Hear("Fire I"));
        Assert.AreEqual(GameSound.Complete, Hear("Fire I"));
        Assert.AreEqual(GameSound.Full, Hear("Ice I"), "Each spell counts for itself.");
        ResourceManager.Tick(SoundCues.RestSeconds);
        Assert.AreEqual(GameSound.Full, Hear("Fire I"));
    }

    [TestMethod]
    public async Task Research_SoundsUnlikeAQuest_AndANewPlaceOutranksIt()
    {
        var cues = new SoundCues(ResourceManager);
        var unlock = Cadences.All.SelectMany(c => c.Abilities).First();
        var finished = new[] { new QuestProgress(unlock, "", 10, Ash, 0) };
        Assert.AreEqual(GameSound.Research, cues.Hear(finished, false, false, [], null));
        Assert.AreEqual(GameSound.Unlock, cues.Hear(finished, true, false, [], null));
        Assert.IsEmpty(await PassAsync(1));
    }

    [TestMethod]
    public async Task LoadedGame_IsQuietAboutWhatItHolds()
    {
        ResourceManager.StartQuest(Change(d => d with { Type = QuestType.Single, IsBoss = true, DurationSeconds = 100 }), Ash);
        var cues = new SoundCues(ResourceManager);
        cues.Restart(null);
        Assert.IsNull(cues.Hear([], false, false, [], null));
        Assert.AreSequenceEqual(new[] { GameSound.Boss }, await PassAsync(1), "The dashboard was there when the fight began.");
    }

    [TestMethod]
    public void Refusal_IsHeard()
    {
        DashboardViewModel.Assign(Change(d => d with { Requirements = [new(Content.Items.All.First(i => i.Name == SandboxContent.Gold), 100_000)] }), Ash);
        Assert.AreSequenceEqual(new[] { GameSound.Refused }, _sounds);
    }
}
