using System.Diagnostics;
using Mythril.Blazor.Services;
using Mythril.Data;

namespace Mythril.Blazor.ViewModels;

/// <summary>What happened in the game that can be heard. The names are those of the effects in assets/sound/manifest.json.</summary>
public enum GameSound { Complete, Craft, Unlock, Equip }

public sealed class DashboardViewModel(
    ResourceManager resourceManager,
    JunctionManager junctionManager,
    ThemeService themeService,
    SnackbarService snackbarService,
    AuthService authService,
    PersistenceService persistenceService,
    VersionService versionService,
    InventoryService inventoryService,
    GameStore gameStore) : IAsyncDisposable
{
    private CancellationTokenSource? _loopCts;
    private Task? _loopTask;
    private int _saveCounter;
    private int _versionClicks;

    public ResourceManager Resources => resourceManager;
    public JunctionManager Junctions => junctionManager;
    public AuthService Auth => authService;
    public VersionService Version => versionService;

    public bool ShowHelp { get; private set; }
    public event Action? OnChanged;
    public event Action<GameSound>? OnSound;

    public async Task InitializeAsync()
    {
        await persistenceService.LoadAsync();

        themeService.OnThemeChanged += NotifyChanged;
        versionService.OnUpdateAvailable += NotifyChanged;
        resourceManager.OnItemOverflow += HandleItemOverflow;
        resourceManager.OnQuestStopped += HandleQuestStopped;

        _loopCts = new CancellationTokenSource();
        _loopTask = RunGameLoopAsync(_loopCts.Token);
    }

    public void HandleKeyDown(string key)
    {
        switch (key)
        {
            case "1": SelectTab("hand"); break;
            case "2": SelectTab("cadence"); break;
            case "3": SelectTab("workshop"); break;
            case "?":
            case "/":
                ShowHelp = !ShowHelp;
                NotifyChanged();
                break;
        }
    }

    public void CloseHelp()
    {
        ShowHelp = false;
        NotifyChanged();
    }

    public async Task ClosePaceNoteAsync()
    {
        resourceManager.MarkPaceNoteSeen();
        NotifyChanged();
        await persistenceService.SaveAsync();
    }

    public Task SaveAsync() => persistenceService.SaveAsync();

    public void SelectTab(string tab)
    {
        resourceManager.ActiveTab = tab;
        if (tab == "cadence" && resourceManager.HasUnseenCadence)
        {
            resourceManager.HasUnseenCadence = false;
            _ = persistenceService.SaveAsync();
        }
        else if (tab == "workshop")
        {
            if (resourceManager.HasUnseenWorkshop)
            {
                resourceManager.HasUnseenWorkshop = false;
                _ = persistenceService.SaveAsync();
            }
            resourceManager.MarkSeen("workshop");
        }
        NotifyChanged();
    }

    public Task ToggleThemeAsync() => themeService.ToggleTheme();

    public void ToggleTestMode()
    {
        resourceManager.IsTestMode = !resourceManager.IsTestMode;
        NotifyChanged();
    }

    public async Task ResetGameAsync()
    {
        await persistenceService.ClearSaveAsync();
        resourceManager.Initialize();
        snackbarService.Clear();
        snackbarService.Show("Game Reset", "warning");
        NotifyChanged();
    }

    public void HandleDrop(IDroppable item, Character character)
    {
        if (item is Cadence cadence)
        {
            junctionManager.AssignCadence(cadence, character, resourceManager.UnlockedAbilities);
            snackbarService.Show($"{character.Name} equipped {cadence.Name}", "info");
            OnSound?.Invoke(GameSound.Equip);
        }
        else if (item is RefinementData refinement)
        {
            if (resourceManager.HasAbility(character, refinement.Ability))
            {
                resourceManager.StartQuest(refinement, character);
            }
            else
            {
                snackbarService.Show($"This character does not have a cadence with the {refinement.Ability.Name} ability.", "warning");
            }
        }
        else if (item is IGameTask task)
        {
            resourceManager.StartQuest(task, character);
        }
        NotifyChanged();
    }

    /// <summary>Does what <see cref="HandleDrop"/> does, but says why when the character can't take the task.</summary>
    public void Assign(IDroppable item, Character character)
    {
        if (item is IGameTask task && WhyBlocked(task, character) is { } reason)
        {
            snackbarService.Show(reason, "warning");
            return;
        }
        HandleDrop(item, character);
    }

    private string? WhyBlocked(IGameTask task, Character character)
    {
        if (task is QuestData { Type: QuestType.Single or QuestType.Unlock } or CadenceUnlock && resourceManager.IsInProgress(task))
            return $"{task.Name} is already in progress.";
        if ((task is QuestData { Type: QuestType.Single or QuestType.Unlock } && resourceManager.IsCompleted(task.Name))
            || (task is CadenceUnlock unlock && resourceManager.UnlockedAbilities.Contains($"{unlock.CadenceName}:{unlock.Name}")))
            return $"{task.Name} is already done.";
        if (task is RefinementData recipe && !resourceManager.HasAbility(character, recipe.Ability))
            return $"{character.Name} needs a cadence with {recipe.Ability.Name}.";
        if (resourceManager.ActiveQuests.Count(q => q.Character.Name == character.Name) >= resourceManager.GetTaskLimit(character))
            return $"{character.Name} is busy.";
        foreach (var need in CostsOf(task))
        {
            if (!resourceManager.Inventory.Has(need.Item, need.Quantity)) return $"{task.Name} needs {need.Quantity} {need.Item.Name}.";
        }
        if (resourceManager.CanAfford(task, character)) return null;
        return task is RefinementData full
            ? $"You can't carry more {full.Recipe.OutputItem.Name}."
            : $"{character.Name}'s stats are too low for {task.Name}.";
    }

    private static IEnumerable<ItemQuantity> CostsOf(IGameTask task) => task switch
    {
        QuestData quest => quest.Requirements,
        CadenceUnlock unlock => unlock.Requirements,
        RefinementData recipe => [new(recipe.InputItem, recipe.Recipe.InputQuantity), .. recipe.Recipe.AdditionalInputs ?? []],
        _ => [],
    };

    /// <summary>Stops a task and gives back what it cost, unless it finished in the meantime.</summary>
    public void CancelTask(QuestProgress task)
    {
        var current = resourceManager.ActiveQuests.FirstOrDefault(t =>
            t.Character.Name == task.Character.Name && t.SlotIndex == task.SlotIndex && t.StartTime == task.StartTime);
        if (current is null or { IsCompleted: true }) return;
        resourceManager.CancelQuest(current);
        NotifyChanged();
    }

    /// <summary>Junctions magic to a stat, or says why the character can't.</summary>
    public void Junction(Character character, string statName, Item magic)
    {
        if (!junctionManager.CanJunction(character, statName))
        {
            snackbarService.Show($"{character.Name} needs a cadence that junctions {statName}.", "warning");
            return;
        }
        var previous = junctionManager.JunctionMagic(character, new Stat(statName, ""), magic, resourceManager.UnlockedAbilities);
        snackbarService.Show(previous is null
            ? $"{character.Name} junctioned {magic.Name} to {statName}"
            : $"Moved {magic.Name} from {previous.Character.Name} ({previous.Stat.Name}) to {character.Name} ({statName})");
        OnSound?.Invoke(GameSound.Equip);
        NotifyChanged();
    }

    public void ClearJunction(Character character, Stat stat)
    {
        junctionManager.JunctionMagic(character, stat, new Item(), resourceManager.UnlockedAbilities);
        NotifyChanged();
    }

    public void UnassignCadence(Cadence cadence)
    {
        junctionManager.Unassign(cadence, resourceManager.UnlockedAbilities);
        snackbarService.Show($"Unequipped {cadence.Name}", "info");
        NotifyChanged();
    }

    public async Task OnVersionClickAsync()
    {
        _versionClicks++;
        if (_versionClicks >= 3)
        {
            var newState = !authService.IsAuthenticated;
            await authService.SetDevMode(newState);
            _versionClicks = 0;
            snackbarService.Show(newState ? "Developer mode unlocked!" : "Developer mode disabled.", newState ? "success" : "info");
            NotifyChanged();
        }
    }

    public async Task TickOnceAsync(double deltaSeconds)
    {
        resourceManager.Tick(deltaSeconds);
        var before = gameStore.State;
        var openBefore = resourceManager.ActiveQuests.Any(q => q.IsCompleted) ? OpenLocations() : [];
        var finished = await resourceManager.CompleteFinishedTasksAsync();
        var newLocations = finished.Count == 0 ? [] : OpenLocations().Except(openBefore).ToList();
        foreach (var progress in finished)
        {
            // When several tasks finish at once, nothing tells which of them brought what.
            var gains = finished.Count == 1 ? DescribeGains(before, gameStore.State, newLocations) : "";
            snackbarService.Show($"Completed: {progress.Name}{gains}", "success");
        }
        var opensSomething = newLocations.Count > 0 || gameStore.State.UnlockedCadenceNames.Except(before.UnlockedCadenceNames).Any();
        if (SoundOf(finished, opensSomething) is { } sound) OnSound?.Invoke(sound);

        _saveCounter++;
        if (_saveCounter >= 300)
        {
            _saveCounter = 0;
            await persistenceService.SaveAsync();
        }
        NotifyChanged();
    }

    /// <summary>One sound for everything that finished at once: that of the rarest thing. Arriving somewhere has none.</summary>
    private static GameSound? SoundOf(IEnumerable<QuestProgress> finished, bool opensSomething)
    {
        var tasks = finished.Select(p => p.Item).Where(t => t is not TravelTask).ToList();
        if (opensSomething || tasks.Any(t => t is CadenceUnlock)) return GameSound.Unlock;
        if (tasks.Any(t => t is QuestData)) return GameSound.Complete;
        return tasks.Count > 0 ? GameSound.Craft : null;
    }

    private List<string> OpenLocations() => [.. resourceManager.UsableLocations.Where(l => l.Quests.Any()).Select(l => l.Name)];

    /// <summary>What there is now that there wasn't before, as the end of a message.</summary>
    private static string DescribeGains(GameState before, GameState after, IEnumerable<string> newLocations)
    {
        var gains = after.Inventory
            .Select(i => (Name: i.Key, Gain: i.Value - before.Inventory.GetValueOrDefault(i.Key)))
            .Where(i => i.Gain > 0).OrderBy(i => i.Name).Select(i => $"+{i.Gain} {i.Name}")
            .Concat(after.UnlockedCadenceNames.Except(before.UnlockedCadenceNames).Order().Select(n => $"new cadence {n}"))
            .Concat(newLocations.Select(n => $"new location {n}"))
            .ToList();
        return gains.Count == 0 ? "" : $" ({string.Join(", ", gains)})";
    }

    private async Task RunGameLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        var stopwatch = Stopwatch.StartNew();
        var lastElapsed = stopwatch.Elapsed;

        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                var now = stopwatch.Elapsed;
                var delta = Math.Clamp((now - lastElapsed).TotalSeconds, 0.01, 1.0);
                lastElapsed = now;
                await TickOnceAsync(delta);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void HandleItemOverflow(string itemName, int overflowAmount)
    {
        snackbarService.Show($"Magic Capacity reached! Lost {overflowAmount}x {itemName}.", "warning");
        inventoryService.NotifyOverflow(itemName);
    }

    private void HandleQuestStopped(QuestStopped stopped) => snackbarService.Show(
        $"{stopped.CharacterName} stopped {stopped.QuestName}: it needs {stopped.RequiredValue} {stopped.StatName}.", "warning");

    private void NotifyChanged() => OnChanged?.Invoke();

    public async ValueTask DisposeAsync()
    {
        if (_loopCts != null)
        {
            await _loopCts.CancelAsync();
            _loopCts.Dispose();
        }
        if (_loopTask != null)
        {
            try { await _loopTask; } catch (OperationCanceledException) { }
        }
        themeService.OnThemeChanged -= NotifyChanged;
        versionService.OnUpdateAvailable -= NotifyChanged;
        resourceManager.OnItemOverflow -= HandleItemOverflow;
        resourceManager.OnQuestStopped -= HandleQuestStopped;
    }
}
