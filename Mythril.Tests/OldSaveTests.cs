using System.Text.Json;
using Microsoft.JSInterop;
using Moq;
using Mythril.Blazor.Services;
using Mythril.Blazor.ViewModels;
using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

/// <summary>Saves written by the game as it was before the progression redesign, loaded with today's content.</summary>
[TestClass]
public class OldSaveTests
{
    private TestEngine _game = null!;
    private SaveData _save = null!;
    private SnackbarService _snackbar = null!;
    private DashboardViewModel _dashboard = null!;

    private async Task LoadAsync(string file, Action<SaveData>? change = null, bool stopLoop = true)
    {
        _save = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(Path.Combine(RepoPaths.Root, "Mythril.Tests", "Saves", file)))!;
        _save.LastSaveTime = DateTime.Now.AddMinutes(1); // So that no time passes while it loads.
        change?.Invoke(_save);

        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        _game = TestEngineFactory.Create(content);
        var js = new Mock<IJSRuntime>();
        js.Setup(j => j.InvokeAsync<IJSObjectReference>("import", It.IsAny<object?[]>())).ReturnsAsync(Mock.Of<IJSObjectReference>());
        js.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>())).ReturnsAsync(JsonSerializer.Serialize(_save));
        var http = new HttpClient();
        _snackbar = new SnackbarService();
        _dashboard = new DashboardViewModel(_game.Resources, _game.Junction,
            new ThemeService(js.Object, new Mock<Microsoft.Extensions.Logging.ILogger<ThemeService>>().Object), _snackbar, new AuthService(js.Object),
            new PersistenceService(js.Object, _game.Resources, _game.Store, content), new VersionService(http), new InventoryService(), _game.Store);
        await _dashboard.InitializeAsync();
        if (stopLoop) await _dashboard.DisposeAsync(); // Only the ticks in the test count.
        _game.Resources.OnQuestStopped += s => _stopped.Add(s);
    }

    private readonly List<QuestStopped> _stopped = [];

    private List<string> CompletedByCurrentName() => [.. _save.CompletedQuests.Select(q => _game.Content.FormerNames.GetCurrent("Quest", q)).Distinct()];

    private List<string> Messages()
    {
        var messages = new List<string>();
        while (_snackbar.TryDequeue(out var message)) messages.Add(message.Message);
        return messages;
    }

    [TestMethod]
    [DataRow("mid-game.json")]
    [DataRow("end-game.json")]
    public async Task OldSave_KeepsEverything(string file)
    {
        await LoadAsync(file);

        var state = _game.Store.State;
        // The last quest of the Spirit line gives a Tuning Fork now, also to those who had finished it.
        if (state.CompletedQuests.Contains("Master the Void")) _save.Inventory["Tuning Fork"] = 1;
        CollectionAssert.AreEquivalent(_save.Inventory, state.Inventory.ToDictionary());
        Assert.AreEqual(_save.MagicCapacity, state.MagicCapacity);
        CollectionAssert.AreEquivalent(CompletedByCurrentName(), state.CompletedQuests.ToList());
        CollectionAssert.AreEquivalent(_save.UnlockedAbilities, state.UnlockedAbilities.ToList());
        CollectionAssert.AreEquivalent(_save.UnlockedCadences, state.UnlockedCadenceNames.ToList());
        CollectionAssert.IsSubsetOf(_save.UnlockedLocations, state.UnlockedLocationNames.ToList());
        Assert.HasCount(_save.Junctions.Count, state.Junctions);
        CollectionAssert.AreEqual(_save.ActiveQuests.Select(q => (q.ItemName, q.DurationSeconds)).ToList(),
            state.ActiveQuests.Select(q => (q.Name, q.DurationSeconds)).ToList(), "Running tasks keep their old time.");
    }

    [TestMethod]
    [DataRow("mid-game.json")]
    [DataRow("end-game.json")]
    public async Task OldSave_UsesOnlyNamesThatStillExist(string file)
    {
        await LoadAsync(file);

        var content = _game.Content;
        CollectionAssert.IsSubsetOf(CompletedByCurrentName(), content.Quests.All.Select(q => q.Name).ToList());
        CollectionAssert.IsSubsetOf(_save.UnlockedAbilities, content.Cadences.All.SelectMany(c => c.Abilities).Select(a => $"{a.CadenceName}:{a.Name}").ToList());
        CollectionAssert.IsSubsetOf(_save.Inventory.Keys.ToList(), content.Items.All.Select(i => i.Name).ToList());
    }

    [TestMethod]
    [DataRow("mid-game.json")]
    [DataRow("end-game.json")]
    public async Task OldSave_KeepsRunning(string file)
    {
        await LoadAsync(file);

        for (var i = 0; i < 600; i++) await _dashboard.TickOnceAsync(1);

        Assert.IsNotEmpty(_game.Store.State.ActiveQuests);
        CollectionAssert.IsSubsetOf(CompletedByCurrentName(), _game.Store.State.CompletedQuests.ToList());
    }

    [TestMethod]
    [DataRow("Tutorial Section", "Help Around the Village")]
    [DataRow("Harvest Geodes", "Shatter the Crystals")]
    public async Task RenamedQuest_StaysDone(string before, string now)
    {
        await LoadAsync("end-game.json", save => save.CompletedQuests = ["Prologue", before]);
        Assert.IsTrue(_game.Resources.IsCompleted(now));
    }

    [TestMethod]
    [DataRow(true, DisplayName = "Already won")]
    [DataRow(false, DisplayName = "Under way, with one hero")]
    public async Task TreantGuardian_WonByOneHero_StaysWon(bool isWon)
    {
        const string Treant = "Defeat Treant Guardian";
        await LoadAsync("mid-game.json", save =>
        {
            save.CompletedQuests.Remove(Treant);
            if (isWon) save.CompletedQuests.Add(Treant);
            else save.ActiveQuests = [new QuestProgressDTO { ItemName = Treant, ItemType = "Quest", CharacterName = "Protagonist", DurationSeconds = 5, Description = "", StartTime = DateTime.Now }];
        });
        for (var i = 0; i < 20; i++) await _dashboard.TickOnceAsync(1);

        Assert.IsTrue(_game.Resources.IsCompleted(Treant));
    }

    /// <summary>The Sovereign is beaten and the Aegis forged in this save, both long before Act 3 existed.</summary>
    [TestMethod]
    [DataRow(false, DisplayName = "With everything")]
    [DataRow(true, DisplayName = "After losing all that only one-time quests give")]
    public async Task FinishedOldSave_CanPlayToTheEnding(bool hasLostItems)
    {
        await LoadAsync("end-game.json", save =>
        {
            if (hasLostItems) foreach (var item in new[] { "Sovereign Core", "Mythril Aegis", "Pure Water Crystal", "Solar Essence", "Mythril Spark" }) save.Inventory.Remove(item);
        });
        Assert.AreEqual(hasLostItems ? 1 : 2, _game.Store.State.Inventory["Sovereign Core"]);
        Assert.IsFalse(_game.Resources.IsCompleted("Tune the Great Forge"));

        var simulator = new PartySimulator(_game.Content) { TimeLimitSeconds = 20 * 3600 };
        simulator.StartFrom(_game.Store.State);
        var run = simulator.Run();

        Assert.IsNotNull(run.EndSeconds, $"Never finished: {string.Join(", ", run.Unfinished)}");
        Assert.IsEmpty(run.Unfinished);
        CollectionAssert.IsSubsetOf(new[] { "Speak the Founders' Names", "Hold the Breach", "Tune the Great Forge" }, run.OneTimeTasks.Select(t => t.Name).ToList(), "Act 3 is played, not skipped.");
    }

    [TestMethod]
    public async Task OldSave_GetsThePaceNoteUntilItIsClosed()
    {
        await LoadAsync("mid-game.json");
        Assert.IsFalse(_game.Resources.HasSeenPaceNote);

        await _dashboard.TickOnceAsync(1);
        Assert.IsFalse(_game.Resources.HasSeenPaceNote, "Playing on without closing it doesn't count.");

        await _dashboard.ClosePaceNoteAsync();
        Assert.IsTrue(_game.Resources.HasSeenPaceNote);
    }

    [TestMethod]
    [DataRow("mid-game.json", true, DisplayName = "Without Tier II spells")]
    [DataRow("end-game.json", false, DisplayName = "With Tier II spells")]
    public async Task OldSave_IsToldOnceThatStrongSpellsChanged(string file, bool hasNothingToRead)
    {
        await LoadAsync(file);
        Assert.AreEqual(hasNothingToRead, _game.Resources.HasSeenSpellNote);

        await _dashboard.CloseSpellNoteAsync();
        Assert.IsTrue(_game.Resources.HasSeenSpellNote);
    }

    [TestMethod]
    public async Task ResetGame_ShowsNoPaceNote()
    {
        await LoadAsync("mid-game.json");
        await _dashboard.ResetGameAsync();
        Assert.IsTrue(_game.Resources.HasSeenPaceNote);
    }

    [TestMethod]
    public async Task RepeatingQuest_StopsWithAMessage_WhenItsRequirementRose()
    {
        // This hero has 30 Strength: enough for Hunt Sand-Sharks before the redesign, when it needed 20, but not for the 40 it needs now.
        await LoadAsync("mid-game.json", save =>
        {
            save.Inventory["Fire I"] = 34;
            var hero = save.ActiveQuests.First(q => q.CharacterName == "Protagonist");
            hero.ItemName = "Hunt Sand-Sharks";
            hero.SecondsElapsed = 0;
            hero.DurationSeconds = 50;
            save.CharacterLocations["Protagonist"] = "Sun-drenched Plains";
        });
        var scales = _game.Store.State.Inventory.GetValueOrDefault("Sun-baked Scale");
        var hero = _game.Resources.Characters[0];
        Assert.AreEqual(30, _game.Junction.GetStatValue(hero, "Strength"));

        for (var i = 0; i < 60; i++) _game.Resources.Tick(1);
        await _game.Resources.CompleteFinishedTasksAsync();
        for (var i = 0; i < 60; i++) _game.Resources.Tick(1);

        Assert.AreEqual(scales + 1, _game.Store.State.Inventory["Sun-baked Scale"], "The run that was under way still pays.");
        Assert.DoesNotContain(q => q.Character.Name == hero.Name, _game.Store.State.ActiveQuests);
        Assert.AreEqual(new QuestStopped("Protagonist", "Hunt Sand-Sharks", "Strength", 40), _stopped.Single(), "One message, not one for every tick.");
    }

    [TestMethod]
    public async Task RunningQuest_StopsWithAMessage_WhenItsStatIsTakenAway()
    {
        await LoadAsync("mid-game.json", stopLoop: false);
        var hero = _game.Resources.Characters[0];
        Assert.Contains(q => q.Name == "Mine Iron Ore", _game.Store.State.ActiveQuests);

        // The Tide-Caller holds this hero's junction on Strength.
        _game.Junction.Unassign(_game.Content.Cadences.All.First(c => c.Name == "Tide-Caller"), _game.Resources.UnlockedAbilities);
        await _dashboard.DisposeAsync();

        Assert.DoesNotContain(q => q.Character.Name == hero.Name, _game.Store.State.ActiveQuests);
        Assert.Contains("Ash stopped Mine Iron Ore: it needs 20 Strength.", Messages());
    }
}
