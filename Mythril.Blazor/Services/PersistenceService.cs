using Microsoft.JSInterop;
using Mythril.Data;
using System.Collections.Immutable;
using System.Text.Json;

namespace Mythril.Blazor.Services;

public class PersistenceService(
    IJSRuntime js,
    ResourceManager resourceManager,
    GameStore gameStore,
    GameContent content)
{
    private const string STORAGE_KEY = "mythril_save_v3"; // Bump version since format changed

    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private GameState? _saved;
    private string? _savedJson;
    private bool _isStopped;

    /// <summary>Whether the game is open in another page, which has it from then on.</summary>
    public bool IsOpenElsewhere { get; private set; }

    /// <summary>Raised when <see cref="IsOpenElsewhere"/> becomes true.</summary>
    public event Action? OnOpenedElsewhere;

    /// <summary>How long ago the loaded game was saved. The time since then hasn't been played yet.</summary>
    public double SecondsAway { get; private set; }

    /// <summary>From now on, saves the game whenever the page is hidden or closed.</summary>
    public async Task SaveOnLeavingAsync()
    {
        var page = await js.InvokeAsync<IJSObjectReference>("import", "./js/save.js");
        await page.InvokeVoidAsync("start", DotNetObjectReference.Create(this));
    }

    /// <summary>Called by save.js when the page is hidden or closed.</summary>
    [JSInvokable]
    public void SaveNow() => _ = SaveAsync();

    /// <summary>Called by save.js when the game was opened in another page. That page is still loading, so it gets this last save.</summary>
    [JSInvokable]
    public void GiveWay()
    {
        SaveNow();
        Stop();
    }

    private void Stop()
    {
        if (IsOpenElsewhere) return;
        _isStopped = IsOpenElsewhere = true;
        OnOpenedElsewhere?.Invoke();
    }

    /// <summary>
    /// Whether the saved game isn't the one that this page loaded or saved last. The browser can hold a page back for
    /// hours, and only tell it afterwards that another one has the game.
    /// </summary>
    private bool IsSavedElsewhere(IJSInProcessRuntime browser)
    {
        var stored = browser.Invoke<string?>("localStorage.getItem", STORAGE_KEY);
        if (stored == _savedJson) return false;
        // The player may have cleared the browser's data, and goes on playing.
        return stored is not null || browser.Invoke<string?>("localStorage.getItem", "mythril_page") is not null;
    }

    /// <summary>Called by save.js when this page holds an old game, which must not replace the saved one.</summary>
    [JSInvokable]
    public void StopSaving() => _isStopped = true;

    /// <summary>
    /// Saves the game, unless nothing changed since the last time. In the browser this is done when the method returns, so
    /// two saves never overlap and a page that is being closed can still finish one.
    /// </summary>
    public async Task SaveAsync()
    {
        var state = gameStore.State;
        if (_isStopped || ReferenceEquals(state, _saved)) return;

        var saveData = new SaveData
        {
            Inventory = state.Inventory.ToDictionary(k => k.Key, v => v.Value),
            MagicCapacity = state.MagicCapacity,
            PinnedItems = [.. state.PinnedItems],
            UnlockedCadences = [.. state.UnlockedCadenceNames],
            UnlockedAbilities = [.. state.UnlockedAbilities],
            CompletedQuests = [.. state.CompletedQuests],
            ActiveQuests = [.. state.ActiveQuests.Select(q => new QuestProgressDTO {
                ItemName = q.Name,
                AbilityName = q.Item is CadenceUnlock cu ? cu.CadenceName : "",
                ItemType = q.Item is QuestData ? "Quest" : (q.Item is CadenceUnlock ? "CadenceUnlock" : (q.Item is TravelTask ? "Travel" : "Refinement")),
                CharacterName = q.Character.Name,
                SecondsElapsed = q.SecondsElapsed,
                StartTime = q.StartTime,
                SlotIndex = q.SlotIndex,
                IsRepeat = q.IsRepeat,
                KeepsRequirement = q.KeepsRequirement,
                IsGathering = q.IsGathering,
                Description = q.Description,
                DurationSeconds = q.DurationSeconds,
                OriginLocation = q.Item is TravelTask tt ? tt.OriginLocation : string.Empty,
                DestinationLocation = q.Item is TravelTask tt2 ? tt2.DestinationLocation : string.Empty,
                PendingQuestName = q.Item is TravelTask { PendingQuest: not null } tt3 ? tt3.PendingQuest.Quest.Name : string.Empty,
                PendingQuestSeconds = (q.Item as TravelTask)?.PendingQuestSeconds
            })],
            Junctions = [.. state.Junctions.Select(j => new JunctionDTO {
                CharacterName = j.Character.Name,
                StatName = j.Stat.Name,
                MagicName = j.Magic.Name
            })],
            AssignedCadences = [.. state.AssignedCadences.Where(kvp => kvp.Value != null).Select(kvp => new AssignedCadenceDTO {
                CadenceName = kvp.Key,
                CharacterName = kvp.Value!
            })],
            AutoQuestEnabled = state.AutoQuestEnabled.ToDictionary(k => k.Key, v => v.Value),
            UnlockedLocations = [.. state.UnlockedLocationNames],
            StarredRecipes = [.. state.StarredRecipes],
            SeenContent = [.. state.SeenContent],
            HasUnseenCadence = state.HasUnseenCadence,
            HasUnseenWorkshop = state.HasUnseenWorkshop,
            CurrentTime = state.CurrentTime,
            IsTestMode = state.IsTestMode,
            HasSeenPaceNote = state.HasSeenPaceNote,
            HasSeenSpellNote = state.HasSeenSpellNote,
            ActiveTab = state.ActiveTab,
            LastSaveTime = DateTime.Now,
            CharacterStatBoosts = state.CharacterPermanentStatBoosts.ToDictionary(k => k.Key, v => v.Value.ToDictionary(ik => ik.Key, iv => iv.Value)),
            LastFinishedActivities = state.LastFinishedActivity.ToDictionary(k => k.Key, v => v.Value),
            CharacterLocations = state.CharacterLocations.ToDictionary(k => k.Key, v => v.Value),
            HeroNames = state.HeroNames.ToDictionary(k => k.Key, v => v.Value),
            StoryOrder = [.. state.StoryOrder],
            SurgeRecharge = state.SurgeRecharge.ToDictionary(k => k.Key, v => v.Value),
            PinnedGoals = [.. state.PinnedGoals]
        };

        var json = JsonSerializer.Serialize(saveData, _options);
        if (js is IJSInProcessRuntime browser)
        {
            if (IsSavedElsewhere(browser))
            {
                Stop();
                return;
            }
            browser.InvokeVoid("localStorage.setItem", STORAGE_KEY, json);
        }
        else await js.InvokeVoidAsync("localStorage.setItem", STORAGE_KEY, json);
        (_saved, _savedJson) = (state, json);
    }

    public async Task LoadAsync()
    {
        var json = await js.InvokeAsync<string>("localStorage.getItem", STORAGE_KEY);
        _savedJson = json;
        SecondsAway = 0;
        if (string.IsNullOrEmpty(json)) return;

        SaveData? saveData = null;
        try
        {
            saveData = JsonSerializer.Deserialize<SaveData>(json, _options);
        }
        catch
        {
            return;
        }

        if (saveData == null) return;
        content.FormerNames.Update(saveData);

        // Reconstruct GameState from DTOs
        var quests = content.Quests;
        var details = content.QuestDetails;
        var cadences = content.Cadences;
        var items = content.Items;
        var stats = content.Stats;
        var refinements = content.Refinements;

        var inventory = saveData.Inventory.ToImmutableDictionary();
        var pinnedItems = saveData.PinnedItems.ToImmutableHashSet();

        var seenSpells = new HashSet<(string Hero, string Spell)>(); // A hero can have a spell on one stat only.
        var junctions = saveData.Junctions.Select(j =>
        {
            var character = resourceManager.Characters.FirstOrDefault(c => c.Name == j.CharacterName);
            var stat = stats.All.FirstOrDefault(s => s.Name == j.StatName);
            var magic = items.All.FirstOrDefault(i => i.Name == j.MagicName);
            if (character.Name == null || stat.Name == null || magic.Name == null) return null;
            if (!seenSpells.Add((character.Name, magic.Name))) return null;
            return new Junction(character, stat, magic);
        }).Where(j => j != null).Select(j => j!).ToImmutableList();

        var activeQuests = saveData.ActiveQuests.Select(dto =>
        {
            var character = resourceManager.Characters.FirstOrDefault(c => c.Name == dto.CharacterName);
            if (character.Name == null) return null;

            IGameTask? item = dto.ItemType switch
            {
                "Quest" => quests.All.FirstOrDefault(q => q.Name == dto.ItemName) is var q && q.Name != null ? new QuestData(q, details[q]) : null,
                "CadenceUnlock" => cadences.All.SelectMany(c => c.Abilities).FirstOrDefault(u => u.Ability.Name == dto.ItemName && u.CadenceName == dto.AbilityName) is var u && u.Ability.Name != null ? u : null,
                "Refinement" => refinements.ByKey.SelectMany(kvp => kvp.Value.Recipes.Select(r => new RefinementData(kvp.Key, r.Key, r.Value, kvp.Value.PrimaryStat))).FirstOrDefault(r => r.Name == dto.ItemName) is var rd && rd.Ability.Name != null ? rd : null,
                "Travel" => !string.IsNullOrEmpty(dto.OriginLocation) && !string.IsNullOrEmpty(dto.DestinationLocation)
                    ? new TravelTask(
                        dto.OriginLocation,
                        dto.DestinationLocation,
                        dto.DurationSeconds,
                        !string.IsNullOrEmpty(dto.PendingQuestName) && quests.All.FirstOrDefault(q => q.Name == dto.PendingQuestName) is var tq && tq.Name != null
                            ? new QuestData(tq, details[tq]) : null,
                        dto.PendingQuestSeconds)
                    : null,
                _ => null
            };
            if (item == null) return null;
            return new QuestProgress(item, dto.Description, dto.DurationSeconds, character, dto.SlotIndex)
            {
                StartTime = dto.StartTime,
                SecondsElapsed = dto.SecondsElapsed,
                IsRepeat = dto.IsRepeat,
                KeepsRequirement = dto.KeepsRequirement,
                IsGathering = dto.IsGathering
            };
        }).Where(q => q != null).Select(q => q!).ToImmutableList();

        // A clock that was put forward or back, as for summer, isn't time that passed.
        if (saveData.LastSaveTime != default)
            SecondsAway = Math.Max(0, (DateTime.UtcNow - saveData.LastSaveTime.ToUniversalTime()).TotalSeconds);

        var state = new GameState(
            Inventory: inventory,
            MagicCapacity: saveData.MagicCapacity,
            PinnedItems: pinnedItems,
            AssignedCadences: saveData.AssignedCadences.ToImmutableDictionary(x => x.CadenceName, x => (string?)x.CharacterName),
            Junctions: junctions,
            CharacterPermanentStatBoosts: saveData.CharacterStatBoosts.ToImmutableDictionary(k => k.Key, v => v.Value.ToImmutableDictionary()),
            CompletedQuests: [.. saveData.CompletedQuests],
            UnlockedAbilities: [.. saveData.UnlockedAbilities],
            ActiveQuests: activeQuests,
            AutoQuestEnabled: saveData.AutoQuestEnabled.ToImmutableDictionary(),
            StarredRecipes: [.. saveData.StarredRecipes],
            UnlockedLocationNames: [.. saveData.UnlockedLocations],
            UnlockedCadenceNames: [.. saveData.UnlockedCadences],
            LastFinishedActivity: saveData.LastFinishedActivities.ToImmutableDictionary(),
            HighlightedPath: [],
            SeenContent: [.. saveData.SeenContent],
            CurrentTime: saveData.CurrentTime,
            IsTestMode: saveData.IsTestMode,
            HasUnseenCadence: saveData.HasUnseenCadence,
            HasUnseenWorkshop: saveData.HasUnseenWorkshop,
            ActiveTab: saveData.ActiveTab,
            CharacterLocations: saveData.CharacterLocations.ToImmutableDictionary(),
            HasSeenPaceNote: saveData.HasSeenPaceNote,
            // The tiers changed nothing for a player who has none of these spells.
            HasSeenSpellNote: saveData.HasSeenSpellNote || !items.All.Any(i => i.IsTierII && inventory.GetValueOrDefault(i.Name) > 0),
            HeroNames: HeroNames.Change([], saveData.HeroNames.ToDictionary(n => n.Key, n => (string?)n.Value), resourceManager.Characters).Names,
            StoryOrder: [.. saveData.StoryOrder],
            SurgeRecharge: saveData.SurgeRecharge.ToImmutableDictionary(),
            PinnedGoals: [.. saveData.PinnedGoals]
        );

        gameStore.Dispatch(new SetStateAction(state));
        // Before there were party quests, a hero paid for one on departure. Now the party pays when it starts.
        foreach (var travel in state.ActiveQuests.Where(q => q is { Item: TravelTask, PartyQuest: not null, IsGathering: false }))
        {
            foreach (var cost in travel.PartyQuest!.Requirements) resourceManager.Inventory.Add(cost.Item, cost.Quantity);
            gameStore.Dispatch(new CancelQuestAction(travel));
            gameStore.Dispatch(new StartQuestAction(travel with { IsGathering = true }));
        }
        gameStore.Dispatch(new SetStateAction(Keepsakes.Restore(gameStore.State, content)));
        resourceManager.UpdateUsableLocations();
    }

    public async Task<bool> HasSave()
    {
        var json = await js.InvokeAsync<string>("localStorage.getItem", STORAGE_KEY);
        return !string.IsNullOrEmpty(json);
    }

    public async Task ClearSaveAsync()
    {
        if (_isStopped) return;
        (_saved, _savedJson) = (null, null);
        await js.InvokeVoidAsync("localStorage.removeItem", STORAGE_KEY);
    }
}