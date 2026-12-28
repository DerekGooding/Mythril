using Moq;
using Mythril.Blazor.Services;
using Mythril.Data;
using System.Collections;
using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;

namespace Mythril.Tests;

/// <summary>Saves and loads through the real <see cref="PersistenceService"/>, with a string standing in for localStorage.</summary>
[TestClass]
public class PersistenceTests : BunitTestBase
{
    /// <summary>GameState fields that are deliberately not saved. Every other field must survive a reload.</summary>
    private static readonly string[] _transientFields =
    [
        nameof(GameState.HighlightedPath) // a hover effect in the UI
    ];

    private string? _storedJson;

    [TestInitialize]
    public void SetupStorage()
    {
        JSRuntimeMock.Setup(j => j.InvokeAsync<Microsoft.JSInterop.Infrastructure.IJSVoidResult>("localStorage.setItem", It.IsAny<object?[]>()))
            .Callback<string, object?[]>((_, args) => _storedJson = args[1]?.ToString())
            .ReturnsAsync(Mock.Of<Microsoft.JSInterop.Infrastructure.IJSVoidResult>());
        JSRuntimeMock.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>()))
            .ReturnsAsync(() => _storedJson ?? string.Empty);
    }

    private PersistenceService CreatePersistence() => new(JSRuntimeMock.Object, ResourceManager, GameStore, Content);

    private async Task ReloadGameAsync()
    {
        await CreatePersistence().SaveAsync();
        ResourceManager.Initialize();
        await CreatePersistence().LoadAsync();
    }

    [TestMethod]
    public async Task SaveAndLoad_RestoresEveryGameStateField()
    {
        var saved = CreateFullyPopulatedState();
        var persistedFields = typeof(GameState).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => !_transientFields.Contains(p.Name))
            .ToList();

        // A field left at its initial value would pass the comparison below without being saved.
        var unpopulated = persistedFields
            .Where(p => Describe(p.GetValue(saved)) == Describe(p.GetValue(GameState.Initial)))
            .Select(p => p.Name).ToList();
        Assert.IsEmpty(unpopulated,
            $"Give these GameState fields a non-initial value in {nameof(CreateFullyPopulatedState)}, or list them as transient: {string.Join(", ", unpopulated)}");

        GameStore.Dispatch(new SetStateAction(saved));
        await ReloadGameAsync();
        var loaded = GameStore.State;

        // Charges come back between the save and the load too.
        Assert.AreEqual(1500, loaded.SurgeRecharge[SandboxContent.ChopWood], 60);

        var lost = persistedFields.Where(p => p.Name != nameof(GameState.SurgeRecharge))
            .Where(p => Describe(p.GetValue(saved)) != Describe(p.GetValue(loaded)))
            .Select(p => $"{p.Name}: saved {Describe(p.GetValue(saved))}, loaded {Describe(p.GetValue(loaded))}").ToList();
        Assert.IsEmpty(lost, "GameState fields changed by a reload:\n" + string.Join("\n", lost));

        // Loading credits the time since the save, so elapsed time is not compared exactly.
        for (var i = 0; i < saved.ActiveQuests.Count; i++)
        {
            Assert.AreEqual(saved.ActiveQuests[i].SecondsElapsed, loaded.ActiveQuests[i].SecondsElapsed, 60);
            Assert.IsGreaterThanOrEqualTo(saved.ActiveQuests[i].SecondsElapsed, loaded.ActiveQuests[i].SecondsElapsed);
        }
    }

    [TestMethod]
    [DataRow(SandboxContent.Prologue, true, DisplayName = "One-time quest")]
    [DataRow(SandboxContent.HuntGoblins, false, DisplayName = "Repeating quest")]
    public async Task FinishedQuest_IsSavedAtOnce_WhenItCantBeDoneAgain(string name, bool isSaved)
    {
        var quest = Content.Quests.All.First(q => q.Name == name);
        ResourceManager.StartQuest(new QuestData(quest, Content.QuestDetails[quest]), ResourceManager.Characters[0]);
        while (!ResourceManager.IsCompleted(name))
        {
            Assert.IsNull(_storedJson, "Nothing is finished yet.");
            await DashboardViewModel.TickOnceAsync(20);
        }

        Assert.AreEqual(isSaved, _storedJson?.Contains($"\"CompletedQuests\":[\"{name}\"") ?? false);
    }

    [TestMethod]
    public async Task FinishedResearch_IsSavedAtOnce()
    {
        var research = Content.Cadences.All.First(c => c.Name == SandboxContent.Recruit).Abilities[0];
        foreach (var cost in research.Requirements) InventoryManager.Add(cost.Item, cost.Quantity);
        ResourceManager.StartQuest(research, ResourceManager.Characters[0]);
        for (var i = 0; i < 10; i++) await DashboardViewModel.TickOnceAsync(20);

        Assert.Contains($"{SandboxContent.Recruit}:{research.Ability.Name}", _storedJson ?? "Nothing was saved.");
    }

    [TestMethod]
    public async Task Save_IsSkipped_WhenNothingChanged_OrThePageHoldsAnOldGame()
    {
        var persistence = CreatePersistence();
        await persistence.SaveAsync();
        Assert.IsNotNull(_storedJson);

        _storedJson = null;
        await persistence.SaveAsync();
        Assert.IsNull(_storedJson, "The same game was saved twice.");

        ResourceManager.Tick(1);
        await persistence.SaveAsync();
        Assert.IsNotNull(_storedJson);

        _storedJson = null;
        persistence.StopSaving();
        ResourceManager.Tick(1);
        persistence.SaveNow();
        Assert.IsNull(_storedJson, "An old game replaced the saved one.");
    }

    [TestMethod]
    public async Task Reset_ForgetsTheOldGame_BeforeItsSaveIsGone()
    {
        InventoryManager.Add(Content.Items.All.First(i => i.Name == SandboxContent.Gold), 100);
        var gold = -1;
        JSRuntimeMock.Setup(j => j.InvokeAsync<Microsoft.JSInterop.Infrastructure.IJSVoidResult>("localStorage.removeItem", It.IsAny<object?[]>()))
            .Callback(() => gold = GameStore.State.Inventory.GetValueOrDefault(SandboxContent.Gold))
            .ReturnsAsync(Mock.Of<Microsoft.JSInterop.Infrastructure.IJSVoidResult>());

        await DashboardViewModel.ResetGameAsync();

        Assert.AreEqual(0, gold, "A save in this moment would bring the old game back.");
    }

    [TestMethod]
    public async Task ClosedPaceNote_StaysClosedAfterReload()
    {
        // The field defaults to false in a save, so the test above would pass if it were never written.
        Assert.IsTrue(ResourceManager.HasSeenPaceNote, "A new game has no note to show.");
        await ReloadGameAsync();
        Assert.IsTrue(ResourceManager.HasSeenPaceNote);
    }

    [TestMethod]
    public async Task AutoQuest_WaitingForResourcesAtSave_ResumesAfterReload()
    {
        var hero = ResourceManager.Characters[0];
        var recruit = Content.Cadences.All.First(c => c.Name == SandboxContent.Recruit);
        var gold = Content.Items.All.First(i => i.Name == SandboxContent.Gold);
        var buyPotion = Content.Quests.All.First(q => q.Name == SandboxContent.BuyPotion);

        ResourceManager.UnlockAbility(SandboxContent.Recruit, SandboxContent.AutoQuestI);
        JunctionManager.AssignCadence(recruit, hero, ResourceManager.UnlockedAbilities);
        ResourceManager.SetAutoQuestEnabled(hero, true);
        InventoryManager.Add(gold, 100);
        ResourceManager.StartQuest(new QuestData(buyPotion, Content.QuestDetails[buyPotion]), hero);
        await ResourceManager.ReceiveRewards(ResourceManager.ActiveQuests.Single());
        Assert.IsEmpty(ResourceManager.ActiveQuests, "There is no gold left for a second run.");

        await ReloadGameAsync();
        InventoryManager.Add(gold, 100);
        ResourceManager.Tick(0.1);

        Assert.HasCount(1, ResourceManager.ActiveQuests);
        Assert.AreEqual(SandboxContent.BuyPotion, ResourceManager.ActiveQuests[0].Name);
    }

    [TestMethod]
    public async Task Load_OldSaveWithRemovedField_RestoresProgress()
    {
        // Written before EverPerformedActivities was removed and before CharacterLocations was added.
        _storedJson = """
            {
              "Inventory": { "Gold": 250, "Fire I": 12 },
              "MagicCapacity": 60,
              "PinnedItems": ["Gold"],
              "UnlockedCadences": ["Recruit"],
              "UnlockedAbilities": ["Recruit:J-Str"],
              "CompletedQuests": ["Prologue", "Tutorial"],
              "ActiveQuests": [{
                "ItemName": "Buy Potion", "AbilityName": "", "InputItemName": "", "ItemType": "Quest",
                "CharacterName": "Protagonist", "SecondsElapsed": 0.5, "StartTime": "2026-03-01T12:00:00",
                "SlotIndex": 0, "Description": "Need a drink", "DurationSeconds": 1
              }],
              "Junctions": [{ "CharacterName": "Protagonist", "StatName": "Strength", "MagicName": "Fire I" }],
              "AssignedCadences": [{ "CadenceName": "Recruit", "CharacterName": "Protagonist" }],
              "AutoQuestEnabled": { "Protagonist": true },
              "UnlockedLocations": ["Starting Area", "Forest"],
              "StarredRecipes": [],
              "SeenContent": ["workshop"],
              "HasUnseenCadence": false,
              "HasUnseenWorkshop": true,
              "CurrentTime": 1234.5,
              "IsTestMode": false,
              "ActiveTab": "workshop",
              "LastSaveTime": "2026-03-01T12:00:01",
              "CharacterStatBoosts": {},
              "LastFinishedActivities": {},
              "EverPerformedActivities": ["Prologue", "Tutorial"]
            }
            """;

        await CreatePersistence().LoadAsync();

        var state = GameStore.State;
        Assert.AreEqual(250, state.Inventory["Gold"]);
        Assert.AreEqual(60, state.MagicCapacity);
        Assert.AreEqual(1234.5, state.CurrentTime);
        Assert.AreEqual("workshop", state.ActiveTab);
        Assert.Contains("Tutorial", state.CompletedQuests);
        Assert.Contains("Recruit:J-Str", state.UnlockedAbilities);
        Assert.HasCount(1, state.Junctions);
        Assert.AreEqual("Buy Potion", state.ActiveQuests.Single().Name);
        Assert.IsEmpty(state.LastFinishedActivity);
        Assert.AreEqual("Starting Area", ResourceManager.GetCharacterLocation(ResourceManager.Characters[0]));
        Assert.AreEqual("Ash, Rowan, Wren", string.Join(", ", ResourceManager.Characters.Select(ResourceManager.GetHeroName)));
    }

    private GameState CreateFullyPopulatedState()
    {
        var hero = ResourceManager.Characters[0];
        var second = ResourceManager.Characters[1];
        var recruit = Content.Cadences.All.First(c => c.Name == SandboxContent.Recruit);
        var fire = Content.Items.All.First(i => i.Name == SandboxContent.FireI);
        var strength = Content.Stats.All.First(s => s.Name == SandboxContent.Strength);
        var chopWood = Content.Quests.All.First(q => q.Name == SandboxContent.ChopWood);
        var chopWoodTask = new QuestData(chopWood, Content.QuestDetails[chopWood]);
        var (ability, recipes) = Content.Refinements.ByKey.First(r => r.Key.Name == SandboxContent.RefineScrap);
        var (input, recipe) = recipes.Recipes.First();

        IGameTask[] oneTaskOfEachKind =
        [
            chopWoodTask,
            recruit.Abilities.First(a => a.Ability.Name == SandboxContent.JStr),
            new RefinementData(ability, input, recipe, recipes.PrimaryStat),
            new TravelTask("Starting Area", "Forest", 10, chopWoodTask, 15),
            new TravelTask("Forest", "Starting Area", 12)
        ];

        return GameState.Initial with
        {
            Inventory = GameState.Initial.Inventory.Add(SandboxContent.Gold, 123).Add(SandboxContent.FireI, 7).Add(SandboxContent.FireII, 3),
            MagicCapacity = 60,
            PinnedItems = [SandboxContent.Gold],
            AssignedCadences = GameState.Initial.AssignedCadences.Add(SandboxContent.Recruit, hero.Name),
            Junctions = [new Junction(hero, strength, fire)],
            CharacterPermanentStatBoosts = GameState.Initial.CharacterPermanentStatBoosts
                .Add(hero.Name, ImmutableDictionary<string, int>.Empty.Add(SandboxContent.Strength, 5)),
            CompletedQuests = [SandboxContent.Prologue, SandboxContent.Tutorial],
            UnlockedAbilities = [$"{SandboxContent.Recruit}:{SandboxContent.AutoQuestI}"],
            ActiveQuests = [.. oneTaskOfEachKind.Select((task, slot) =>
                new QuestProgress(task, $"Description {slot}", task is TravelTask ? task.BaseDurationSeconds : 100 + slot, second, slot)
                {
                    StartTime = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Local).AddTicks(slot + 1),
                    SecondsElapsed = 10 + slot,
                    IsRepeat = slot == 0,
                    KeepsRequirement = slot == 1,
                    IsGathering = slot == 3
                })],
            AutoQuestEnabled = GameState.Initial.AutoQuestEnabled.Add(hero.Name, true),
            LastFinishedActivity = GameState.Initial.LastFinishedActivity.Add($"{hero.Name}_0", SandboxContent.ChopWood),
            HasSeenPaceNote = false,
            HasSeenSpellNote = false,
            StarredRecipes = ["a starred recipe"],
            UnlockedLocationNames = ["Starting Area", "Forest"],
            UnlockedCadenceNames = [SandboxContent.Recruit],
            SeenContent = ["workshop"],
            CurrentTime = 987.5,
            IsTestMode = true,
            HasUnseenCadence = true,
            HasUnseenWorkshop = true,
            ActiveTab = "workshop",
            CharacterLocations = GameState.Initial.CharacterLocations.Add(hero.Name, "Forest"),
            HeroNames = GameState.Initial.HeroNames.Add(second.Name, "Juniper"),
            StoryOrder = [SandboxContent.Tutorial, SandboxContent.Prologue],
            SurgeRecharge = GameState.Initial.SurgeRecharge.Add(SandboxContent.ChopWood, 1500),
            PinnedGoals = [$"quest:{SandboxContent.ChopWood}"]
        };
    }

    /// <summary>Writes out a value and everything in it, so that two values can be compared by content.</summary>
    private static string Describe(object? value) => value switch
    {
        null => "null",
        string s => $"\"{s}\"",
        DateTime d => d.ToString("O", CultureInfo.InvariantCulture),
        IConvertible c => c.ToString(CultureInfo.InvariantCulture),
        IDictionary d => "{" + string.Join(", ", d.Keys.Cast<object>().Select(k => $"{Describe(k)}: {Describe(d[k])}").Order(StringComparer.Ordinal)) + "}",
        IReadOnlySet<string> s => "{" + string.Join(", ", s.Order(StringComparer.Ordinal)) + "}",
        IEnumerable e => "[" + string.Join(", ", e.Cast<object?>().Select(Describe)) + "]",
        _ => value.GetType().Name + "(" + string.Join(", ", value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => value is not QuestProgress || p.Name is not (nameof(QuestProgress.SecondsElapsed) or nameof(QuestProgress.Progress) or nameof(QuestProgress.IsPreparing) or nameof(QuestProgress.IsCompleted)))
            .Select(p => $"{p.Name}={Describe(p.GetValue(value))}")) + ")"
    };
}
