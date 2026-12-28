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
    InventoryService inventoryService,
    GameStore gameStore) : IAsyncDisposable
{
    private CancellationTokenSource? _loopCts;
    private Task? _loopTask;
    private int _saveCounter;
    private bool _isEndingOpen;
    private int _versionClicks;
    private readonly List<(string Item, int Amount)> _lost = [];
    private readonly Dictionary<string, bool> _pins = []; // Whether the player knows that a pinned goal is ready.

    private readonly AwayProgress _away = new(resourceManager);
    private bool _isCatchingUp;

    private const string NamesOffer = "hero-names";
    private const double NamesOfferSeconds = 600;

    public ResourceManager Resources => resourceManager;
    public JunctionManager Junctions => junctionManager;
    public AuthService Auth => authService;
    public VersionService Version => versionService;

    public StoryTeller Story { get; } = new(resourceManager);
    private readonly SoundCues _cues = new(resourceManager);

    /// <summary>What the world screen tells the player. Other pages show the same messages one after another at their edge.</summary>
    public NoticeBoard Notices { get; } = new(resourceManager);

    /// <summary>Whether the game is open in another page. This one no longer plays or saves it.</summary>
    public bool IsOpenElsewhere => persistenceService.IsOpenElsewhere;

    /// <summary>Whether the save is still being read, so that the state is that of a new game.</summary>
    public bool IsLoading { get; private set; }

    /// <summary>Whether a note about a change to the game waits to be read. It comes before every other card.</summary>
    public bool HasNote => !resourceManager.HasSeenPaceNote || !resourceManager.HasSeenSpellNote;

    /// <summary>What happened while the player was away for a minute or more, until they close it.</summary>
    public AwayReport? Away => HasNote ? null : _awayReport;
    private AwayReport? _awayReport;

    private const double ShortestAwayReport = 60;

    public void CloseAway()
    {
        _awayReport = null;
        NotifyChanged();
    }

    public bool ShowHelp { get; private set; }
    public event Action? OnChanged;
    public event Action<GameSound>? OnSound;

    public async Task InitializeAsync()
    {
        IsLoading = true;
        await persistenceService.LoadAsync();
        IsLoading = false;
        Story.Restart();
        _cues.Restart(Story.Current);
        persistenceService.OnOpenedElsewhere += NotifyChanged;
        await persistenceService.SaveOnLeavingAsync();

        themeService.OnThemeChanged += NotifyChanged;
        versionService.OnUpdateAvailable += NotifyChanged;
        resourceManager.OnItemOverflow += HandleItemOverflow;
        resourceManager.OnQuestStopped += HandleQuestStopped;
        if (persistenceService.SecondsAway > 0) await CatchUpAsync(persistenceService.SecondsAway);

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

    public async Task CloseSpellNoteAsync()
    {
        resourceManager.MarkSpellNoteSeen();
        NotifyChanged();
        await persistenceService.SaveAsync();
    }

    /// <summary>Names heroes by their id. Says why, and returns false, when the names can't be used.</summary>
    public async Task<bool> RenameHeroesAsync(IEnumerable<KeyValuePair<string, string?>> names)
    {
        if (resourceManager.RenameHeroes(names) is { } problem)
        {
            Tell(new Notice(NoticeKind.Refused, problem));
            return false;
        }
        NotifyChanged();
        await persistenceService.SaveAsync();
        return true;
    }

    /// <summary>Whether to ask what the heroes are called. A new player can do that at any time during the first minutes.</summary>
    public bool OffersNames => Story.Current is null && resourceManager.CurrentTime < NamesOfferSeconds && !resourceManager.SeenContent.Contains(NamesOffer);

    public void CloseNamesOffer()
    {
        resourceManager.MarkSeen(NamesOffer);
        NotifyChanged();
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

    /// <summary>The end of the story while its screen is open: when it is told, and when the menu opens it again.</summary>
    public StoryEntry? Ending => HasNote ? null : Story.Current is { HasSong: true } told ? told : _isEndingOpen ? KnownEnding : null;

    /// <summary>The end of the story, once the player has reached it.</summary>
    public StoryEntry? KnownEnding => resourceManager.Journal.LastOrDefault(e => e.HasSong);

    public void OpenEnding()
    {
        _isEndingOpen = true;
        NotifyChanged();
    }

    public void CloseEnding()
    {
        _isEndingOpen = false;
        if (Story.Current is { HasSong: true }) Story.Close();
        NotifyChanged();
    }

    public void CloseStory()
    {
        Story.Close();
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
        _away.Reset();
        _awayReport = null;
        resourceManager.Initialize(); // First, so that nothing can save the old game after its save is gone.
        await persistenceService.ClearSaveAsync();
        _isEndingOpen = false;
        Story.Restart();
        _cues.Restart(null); // The new story opens with its sound.
        snackbarService.Clear();
        Notices.Clear();
        snackbarService.Show(new Notice(NoticeKind.Info, "Game Reset") { Text = "A new game begins" });
        NotifyChanged();
    }

    public void HandleDrop(IDroppable item, Character character)
    {
        if (item is Cadence cadence)
        {
            junctionManager.AssignCadence(cadence, character, resourceManager.UnlockedAbilities);
            Tell(new Notice(NoticeKind.Equip, $"{NameOf(character)} equipped {cadence.Name}") { Hero = character.Name, Text = cadence.Name });
        }
        else if (item is RefinementData refinement)
        {
            if (resourceManager.HasAbility(character, refinement.Ability))
            {
                resourceManager.StartQuest(refinement, character);
            }
            else
            {
                Tell(new Notice(NoticeKind.Refused, $"This character does not have a cadence with the {refinement.Ability.Name} ability.")
                {
                    Hero = character.Name, Text = $"I need a cadence with {refinement.Ability.Name}."
                });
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
            Tell(new Notice(NoticeKind.Refused, reason.Message) { Hero = character.Name, Text = reason.InTheirWords });
            return;
        }
        HandleDrop(item, character);
    }

    /// <summary>Why the character can't take the task, for a message about them and as they would say it.</summary>
    private (string Message, string InTheirWords)? WhyBlocked(IGameTask task, Character character)
    {
        var name = NameOf(character);
        var party = task as QuestData is { IsParty: true } p ? p : null;
        if (party is not null && resourceManager.HasRoomInParty(party))
        {
            if (resourceManager.GetPartyPresence(party, character) != PartyPresence.Absent) return ($"{name} has joined already.", "I have joined already.");
        }
        else if (task is QuestData { Type: QuestType.Single or QuestType.Unlock } or CadenceUnlock && resourceManager.IsInProgress(task))
            return Both($"{task.Name} is already in progress.");
        if ((task is QuestData { Type: QuestType.Single or QuestType.Unlock } && resourceManager.IsCompleted(task.Name))
            || (task is CadenceUnlock unlock && resourceManager.UnlockedAbilities.Contains($"{unlock.CadenceName}:{unlock.Name}")))
            return Both($"{task.Name} is already done.");
        if (task is RefinementData recipe && !resourceManager.HasAbility(character, recipe.Ability))
            return ($"{name} needs a cadence with {recipe.Ability.Name}.", $"I need a cadence with {recipe.Ability.Name}.");
        if (resourceManager.ActiveQuests.Count(q => q.Character.Name == character.Name) >= resourceManager.GetTaskLimit(character))
            return ($"{name} is busy.", "I'm busy.");
        if (!resourceManager.IsFreeFor(task, character) && resourceManager.GetAdventure(character) is { } adventure)
            return ($"{name} has to finish {adventure.Name} first. A hero can be on one quest of this kind at a time.", $"I have to finish {adventure.Name} first.");
        if (task is QuestData quest && resourceManager.GetSurge(quest) is { Charges: 0 } surge)
        {
            var wait = $"{TimeSpan.FromSeconds(Math.Ceiling(surge.SecondsToNext)):m\\:ss}";
            return ($"{task.Name} has no charges left. The next one is back in {wait}.", $"No charges left. The next one is back in {wait}.");
        }
        foreach (var need in CostsOf(task))
        {
            if (!resourceManager.Inventory.Has(need.Item, need.Quantity))
                return ($"{task.Name} needs {need.Quantity} {need.Item.Name}.", $"We need {need.Quantity} {need.Item.Name}.");
        }
        if (resourceManager.CanAfford(task, character)) return null;
        if (party is not null) return ($"{name} can't cover any stat that {task.Name} still needs.", "I can't cover any stat that it still needs.");
        return task is RefinementData full
            ? ($"You can't carry more {full.Recipe.OutputItem.Name}.", $"We can't carry more {full.Recipe.OutputItem.Name}.")
            : ($"{name} needs {DescribeMissingStats((QuestData)task, character)} for {task.Name}.", $"I need {DescribeMissingStats((QuestData)task, character)}.");

        static (string, string) Both(string message) => (message, message);
    }

    private string DescribeMissingStats(QuestData quest, Character character) => string.Join(" and ",
        from stat in quest.RequiredStats ?? []
        let needed = resourceManager.GetEffectiveRequiredStat(quest, character, stat.Value)
        where junctionManager.GetStatValue(character, stat.Key) < needed
        select $"{needed} {stat.Key}");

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

    /// <summary>Lets a hero forget the work that waits to start again in this slot.</summary>
    public void StopRepeating(Character hero, int slot)
    {
        resourceManager.StopRepeating(hero, slot);
        NotifyChanged();
    }

    /// <summary>Junctions magic to a stat, or says why the character can't.</summary>
    public void Junction(Character character, string statName, Item magic)
    {
        if (!junctionManager.CanJunction(character, statName))
        {
            Tell(new Notice(NoticeKind.Refused, $"{NameOf(character)} needs a cadence that junctions {statName}.")
            {
                Hero = character.Name, Text = $"I need a cadence that junctions {statName}."
            });
            return;
        }
        var previous = junctionManager.JunctionMagic(character, new Stat(statName, ""), magic, resourceManager.UnlockedAbilities);
        Tell(new Notice(NoticeKind.Equip, previous is null
            ? $"{NameOf(character)} junctioned {magic.Name} to {statName}"
            : $"{NameOf(character)} moved {magic.Name} from {previous.Stat.Name} to {statName}")
        {
            Hero = character.Name, Text = statName, Items = [new(magic)]
        });
        NotifyChanged();
    }

    public void ClearJunction(Character character, Stat stat)
    {
        junctionManager.JunctionMagic(character, stat, new Item(), resourceManager.UnlockedAbilities);
        NotifyChanged();
    }

    public void UnassignCadence(Cadence cadence)
    {
        var owner = resourceManager.Characters.Where(c => junctionManager.CurrentlyAssigned(c).Any(a => a.Name == cadence.Name)).Select(c => c.Name).FirstOrDefault();
        junctionManager.Unassign(cadence, resourceManager.UnlockedAbilities);
        Tell(new Notice(NoticeKind.Equip, $"Unequipped {cadence.Name}") { Hero = owner, Text = $"{cadence.Name} off" });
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
            snackbarService.Show(new Notice(NoticeKind.Info, newState ? "Developer mode unlocked!" : "Developer mode disabled."));
            NotifyChanged();
        }
    }

    public async Task TickOnceAsync(double deltaSeconds)
    {
        _away.Tick(deltaSeconds);
        resourceManager.Tick(deltaSeconds);
        Story.Tick(deltaSeconds);
        Notices.Tick(deltaSeconds);
        await FinishTasksAsync(resourceManager.CompleteFinishedTasksAsync);
    }

    /// <summary>
    /// Plays time that the clock missed, and doesn't count it as time the player had to read something. After a long
    /// absence one report says what happened, instead of a message for each task.
    /// </summary>
    public async Task CatchUpAsync(double seconds)
    {
        _isCatchingUp = true;
        try
        {
            await FinishTasksAsync(() => _away.PlayAsync(seconds));
        }
        finally
        {
            _isCatchingUp = false;
        }
    }

    private async Task FinishTasksAsync(Func<Task<IReadOnlyList<QuestProgress>>> play)
    {
        var before = gameStore.State;
        var isAnyFinished = _isCatchingUp || resourceManager.ActiveQuests.Any(q => q.IsCompleted);
        var openBefore = isAnyFinished ? OpenLocations() : [];
        var told = isAnyFinished ? resourceManager.Journal.Select(e => e.Id).ToHashSet() : [];
        // A party quest finishes for three heroes, but it is one quest.
        var finished = (await play()).DistinctBy(t => t.PartyQuest is { } party ? party.Name : (object)t).ToList();
        var newLocations = finished.Count == 0 ? [] : OpenLocations().Except(openBefore).ToList();
        var newCadences = gameStore.State.UnlockedCadenceNames.Except(before.UnlockedCadenceNames).Order().ToList();
        var story = finished.Count == 0 ? [] : resourceManager.Journal.Where(e => !told.Contains(e.Id)).ToList();
        List<string> opened = [.. newLocations.Select(n => $"New place: {n}"), .. newCadences.Select(n => $"New cadence: {n}")];
        var lost = _lost.Select(l => l.Item).ToList();
        var report = _isCatchingUp && (finished.Count > 0 || _awayReport is not null) ? _away.GetReport() : null;
        if (report?.Seconds >= ShortestAwayReport)
        {
            _awayReport = report;
            _lost.Clear();
        }
        foreach (var progress in report is null || _awayReport != report ? finished : [])
        {
            // When several tasks finish at once, nothing tells which of them brought what.
            var gains = finished.Count == 1 ? DescribeGains(before, gameStore.State, newLocations) : "";
            var notice = NoticeOf(progress, $"Completed: {progress.Name}{gains}", opened) with { HasStory = story.Any(e => e.Title == progress.Name) };
            if (notice.Opened.Count > 0) opened = [];
            snackbarService.Show(notice);
        }
        foreach (var (item, amount) in _lost) ShowOverflow(item, amount, null);
        _lost.Clear();
        Story.Tell(story);
        var isReady = TellWhatIsReady();
        if (_cues.Hear(finished, newLocations.Count > 0 || newCadences.Count > 0, isReady, lost, Story.Current) is { } sound) OnSound?.Invoke(sound);

        _saveCounter++;
        // What can't be done again is saved at once.
        if (_saveCounter >= 300 || report?.Seconds >= ShortestAwayReport || finished.Any(p => p.Item is CadenceUnlock or QuestData { Type: QuestType.Single or QuestType.Unlock }))
        {
            _saveCounter = 0;
            await persistenceService.SaveAsync();
        }
        NotifyChanged();
    }

    /// <summary>Pins what a quest or ability needs, or takes the pin away.</summary>
    public void TogglePin(IGameTask goal)
    {
        if (!resourceManager.ToggleGoalPin(goal))
        {
            Tell(new Notice(NoticeKind.Refused, $"You can pin {ResourceManager.MostPinnedGoals} things. Take a pin away first."));
        }
        TellWhatIsReady();
        NotifyChanged();
    }

    /// <summary>Says once for each pin that nothing is missing any more, unless that was so when the player made it. Returns whether it said so.</summary>
    private bool TellWhatIsReady()
    {
        var isAnyReady = false;
        if (_pins.Count == 0 && gameStore.State.PinnedGoals.IsEmpty) return false;
        var goals = resourceManager.GetPinnedGoals();
        foreach (var gone in _pins.Keys.Except(goals.Select(g => g.Id)).ToList()) _pins.Remove(gone);
        foreach (var goal in goals)
        {
            var isNew = !_pins.TryGetValue(goal.Id, out var isKnown);
            if (!isKnown) _pins[goal.Id] = goal.IsReady || goal.IsUnderWay;
            if (!goal.IsReady || isKnown || isNew) continue;
            snackbarService.Show(new Notice(NoticeKind.Ready, $"You have all that {goal.Task.Name} needs") { Text = goal.Task.Name });
            isAnyReady = true;
        }
        return isAnyReady;
    }

    /// <summary>What to say about a finished task. The reward of the magic that got lost is told apart from the rest.</summary>
    private Notice NoticeOf(QuestProgress progress, string message, IReadOnlyList<string> opened)
    {
        var hero = progress.Character;
        var rewards = new List<ItemQuantity>();
        foreach (var reward in RewardsOf(progress))
        {
            var at = _lost.FindIndex(l => l.Item == reward.Item.Name && l.Amount <= reward.Quantity);
            var lost = at < 0 ? 0 : _lost[at].Amount;
            if (at >= 0)
            {
                _lost.RemoveAt(at);
                ShowOverflow(reward.Item.Name, lost, hero.Name, reward.Item);
            }
            if (reward.Quantity > lost) rewards.Add(reward with { Quantity = reward.Quantity - lost });
        }
        var isForGood = progress.Item is QuestData { Type: QuestType.Single or QuestType.Unlock };
        var kind = progress.Item switch
        {
            TravelTask => NoticeKind.Arrived,
            CadenceUnlock => NoticeKind.Research,
            _ when opened.Count > 0 && isForGood => NoticeKind.Opened,
            _ => isForGood ? NoticeKind.Done : NoticeKind.Reward,
        };
        return new Notice(kind, message) { Hero = hero.Name, Text = progress.Name, Items = rewards, Opened = kind == NoticeKind.Opened ? opened : [] };
    }

    private ItemQuantity[] RewardsOf(QuestProgress progress) => progress.Item switch
    {
        QuestData quest => resourceManager.GetRewards(quest, progress.Character),
        RefinementData { Recipe: var recipe } => [new(recipe.OutputItem, recipe.OutputQuantity)],
        _ => [],
    };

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
        var lastTime = DateTime.UtcNow;

        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                var now = stopwatch.Elapsed;
                var time = DateTime.UtcNow;
                var delta = Math.Max((now - lastElapsed).TotalSeconds, 0.01);
                // On some devices the stopwatch stands still while they sleep, but the time of day doesn't.
                if ((time - lastTime).TotalSeconds is var passed && passed > delta + 2) delta = passed;
                (lastElapsed, lastTime) = (now, time);
                if (IsOpenElsewhere) return;
                await (delta > AwayProgress.LongestTick ? CatchUpAsync(delta) : TickOnceAsync(delta));
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void HandleItemOverflow(string itemName, int overflowAmount)
    {
        _lost.Add((itemName, overflowAmount)); // The next tick knows who earned it.
        if (!_isCatchingUp) inventoryService.NotifyOverflow(itemName);
    }

    private void ShowOverflow(string itemName, int amount, string? hero, Item? item = null) =>
        snackbarService.Show(new Notice(NoticeKind.Full, $"Magic Capacity reached! Lost {amount}x {itemName}.")
        {
            Hero = hero, Text = $"There is no room for more {itemName}.", Items = item is { } lost ? [new(lost, amount)] : []
        });

    private void HandleQuestStopped(QuestStopped stopped) => Tell(new Notice(NoticeKind.Stopped,
        $"{resourceManager.GetHeroName(stopped.CharacterName)} stopped {stopped.QuestName}: it needs {stopped.RequiredValue} {stopped.StatName}.")
    {
        Hero = stopped.CharacterName, Text = $"I had to stop. {stopped.QuestName} needs {stopped.RequiredValue} {stopped.StatName}."
    });

    /// <summary>Shows a notice that has a sound of its own, because it answers the player at once.</summary>
    private void Tell(Notice notice)
    {
        snackbarService.Show(notice);
        OnSound?.Invoke(notice.Kind == NoticeKind.Equip ? GameSound.Equip : GameSound.Refused);
    }

    private string NameOf(Character hero) => resourceManager.GetHeroName(hero);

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
        persistenceService.OnOpenedElsewhere -= NotifyChanged;
        themeService.OnThemeChanged -= NotifyChanged;
        versionService.OnUpdateAvailable -= NotifyChanged;
        resourceManager.OnItemOverflow -= HandleItemOverflow;
        resourceManager.OnQuestStopped -= HandleQuestStopped;
    }
}
