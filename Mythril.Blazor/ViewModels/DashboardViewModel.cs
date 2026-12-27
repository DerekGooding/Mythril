using System.Diagnostics;
using Mythril.Blazor.Services;
using Mythril.Data;

namespace Mythril.Blazor.ViewModels;

public sealed class DashboardViewModel(
    ResourceManager resourceManager,
    JunctionManager junctionManager,
    ThemeService themeService,
    SnackbarService snackbarService,
    AuthService authService,
    PersistenceService persistenceService,
    VersionService versionService,
    InventoryService inventoryService) : IAsyncDisposable
{
    private CancellationTokenSource? _loopCts;
    private Task? _loopTask;
    private int _saveCounter;
    private int _versionClicks;

    public ResourceManager Resources => resourceManager;
    public AuthService Auth => authService;
    public VersionService Version => versionService;

    public bool ShowHelp { get; private set; }
    public event Action? OnChanged;

    public async Task InitializeAsync()
    {
        await persistenceService.LoadAsync();

        themeService.OnThemeChanged += NotifyChanged;
        versionService.OnUpdateAvailable += NotifyChanged;
        resourceManager.OnItemOverflow += HandleItemOverflow;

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

    /// <summary>Sends a character on a quest they can take now, or says why they can't.</summary>
    public void AssignQuest(string questName, string characterName)
    {
        var character = resourceManager.Characters.First(c => c.Name == characterName);
        var quest = resourceManager.UsableLocations.SelectMany(l => l.Quests).FirstOrDefault(q => q.Name == questName);
        if (quest.Name is null) return;

        var data = new QuestData(quest, resourceManager.GetQuestDetails(quest));
        if (WhyBlocked(data, character) is { } reason)
        {
            snackbarService.Show(reason, "warning");
            return;
        }
        HandleDrop(data, character);
    }

    private string? WhyBlocked(QuestData quest, Character character)
    {
        if (quest.Type is QuestType.Single or QuestType.Unlock && resourceManager.IsInProgress(quest))
            return $"{quest.Name} is already in progress.";
        if (resourceManager.ActiveQuests.Count(q => q.Character.Name == character.Name) >= resourceManager.GetTaskLimit(character))
            return $"{character.Name} is busy.";
        foreach (var need in quest.Requirements)
        {
            if (!resourceManager.Inventory.Has(need.Item, need.Quantity)) return $"{quest.Name} needs {need.Quantity} {need.Item.Name}.";
        }
        return resourceManager.CanAfford(quest, character) ? null : $"{character.Name}'s stats are too low for {quest.Name}.";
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
        foreach (var progress in await resourceManager.CompleteFinishedTasksAsync())
        {
            snackbarService.Show($"Completed: {progress.Name}", "success");
        }

        _saveCounter++;
        if (_saveCounter >= 300)
        {
            _saveCounter = 0;
            await persistenceService.SaveAsync();
        }
        NotifyChanged();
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
    }
}
