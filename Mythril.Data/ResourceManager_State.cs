namespace Mythril.Data;

public partial class ResourceManager
{
    private readonly GameStore _gameStore;
    private readonly GameContent _content;
    private readonly Items _items;
    private readonly Quests _quests;
    private readonly QuestUnlocks _questUnlocks;
    private readonly QuestToCadenceUnlocks _questToCadenceUnlocks;
    private readonly QuestDetails _questDetails;
    private readonly Cadences _cadences;
    private readonly Locations _locations;
    private readonly ItemRefinements _refinements;
    private readonly PathfindingService _pathfinding;
    public JunctionManager JunctionManager { get; }
    public InventoryManager Inventory { get; }

    public ResourceManager(
        GameStore gameStore,
        GameContent content,
        JunctionManager junctionManager,
        InventoryManager inventory,
        PathfindingService pathfinding)
    {
        _gameStore = gameStore;
        _content = content;
        _items = content.Items;
        _quests = content.Quests;
        _questUnlocks = content.QuestUnlocks;
        _questToCadenceUnlocks = content.QuestToCadenceUnlocks;
        _questDetails = content.QuestDetails;
        _cadences = content.Cadences;
        _locations = content.Locations;
        _refinements = content.Refinements;
        _pathfinding = pathfinding;
        JunctionManager = junctionManager;
        Inventory = inventory;

        JunctionManager.OnCadenceUnassigned += ReevaluateActiveQuests;
        JunctionManager.OnJunctionChanged += ReevaluateActiveQuests;
        _gameStore.OnItemOverflow += (name, qty) => OnItemOverflow?.Invoke(name, qty);
    }

    private readonly Lock _questLock = new();

    internal GameStore Store => _gameStore;
    internal GameContent Content => _content;

    public QuestDetail GetQuestDetails(Quest quest) => _questDetails[quest];

    public readonly Character[] Characters = [new Character("Protagonist"), new Character("Wifu"), new Character("Himbo")];

    /// <summary>What the player calls this hero.</summary>
    public string GetHeroName(Character hero) => GetHeroName(hero.Name);

    public string GetHeroName(string heroId) => HeroNames.Get(_gameStore.State, heroId);

    /// <summary>Names heroes by their id. Changes nothing and says why when the names can't be used.</summary>
    public string? RenameHeroes(IEnumerable<KeyValuePair<string, string?>> names)
    {
        var (changed, problem) = HeroNames.Change(_gameStore.State.HeroNames, names, Characters);
        if (problem is null) _gameStore.Dispatch(new SetHeroNamesAction(changed));
        return problem;
    }

    public List<LocationData> UsableLocations => [.. _locations.All
        .Where(l => string.IsNullOrEmpty(l.RequiredQuest) || _gameStore.State.CompletedQuests.Contains(l.RequiredQuest))
        .Select(l => new LocationData(
            l,
            l.Quests.Where(q => {
                var detail = _questDetails[q];
                var meetsPrereqs = _questUnlocks[q].All(req => _gameStore.State.CompletedQuests.Contains(req.Name));
                var alreadyCompleted = _gameStore.State.CompletedQuests.Contains(q.Name);
                var isSingle = detail.Type is QuestType.Single or QuestType.Unlock;
                return meetsPrereqs && IsOpenedByAbility(detail) && !(isSingle && alreadyCompleted);
            })
        ))];

    private bool IsOpenedByAbility(QuestDetail quest) => quest.OpenedByAbilities is not { } openers || openers.Any(_gameStore.State.UnlockedAbilities.Contains);

    public HashSet<string> UnlockedLocationNames => [.. _gameStore.State.UnlockedLocationNames];

    /// <summary>In the order of the content file. That of the stored names is different each time the game is opened.</summary>
    public List<Cadence> UnlockedCadences => [.. _cadences.All.Where(c => _gameStore.State.UnlockedCadenceNames.Contains(c.Name))];
    public List<string> UnlockedCadenceNames => [.. _gameStore.State.UnlockedCadenceNames];
    public HashSet<string> UnlockedAbilities => [.. _gameStore.State.UnlockedAbilities];

    public HashSet<string> HighlightedPath => [.. _gameStore.State.HighlightedPath];

    public void HighlightPath(string targetId)
    {
        var path = _pathfinding.GetPrerequisitePath(targetId, [.. _gameStore.State.CompletedQuests], _gameStore.State.UnlockedAbilities);
        _gameStore.Dispatch(new SetHighlightedPathAction([.. path]));
    }

    public void ClearHighlight() => _gameStore.Dispatch(new ClearHighlightedPathAction());

    public List<QuestProgress> ActiveQuests => [.. _gameStore.State.ActiveQuests];

    public IReadOnlyDictionary<string, bool> AutoQuestEnabled => _gameStore.State.AutoQuestEnabled;

    public HashSet<string> StarredRecipes => [.. _gameStore.State.StarredRecipes];

    public void ToggleRecipeStar(string recipeKey) => _gameStore.Dispatch(new ToggleRecipeStarAction(recipeKey));

    public bool HasSeenPaceNote => _gameStore.State.HasSeenPaceNote;

    public void MarkPaceNoteSeen() => _gameStore.Dispatch(new MarkPaceNoteSeenAction());

    public bool HasSeenSpellNote => _gameStore.State.HasSeenSpellNote;

    public void MarkSpellNoteSeen() => _gameStore.Dispatch(new MarkSpellNoteSeenAction());

    public bool IsTestMode
    {
        get => _gameStore.State.IsTestMode;
        set => _gameStore.Dispatch(new SetTestModeAction(value));
    }

    public bool HasUnseenCadence
    {
        get => _gameStore.State.HasUnseenCadence;
        set => _gameStore.Dispatch(new SetUnseenFlagsAction(value, HasUnseenWorkshop));
    }

    public bool HasUnseenWorkshop
    {
        get => _gameStore.State.HasUnseenWorkshop;
        set => _gameStore.Dispatch(new SetUnseenFlagsAction(HasUnseenCadence, value));
    }

    public string ActiveTab
    {
        get => _gameStore.State.ActiveTab;
        set => _gameStore.Dispatch(new SetActiveTabAction(value));
    }

    public double CurrentTime => _gameStore.State.CurrentTime;

    public string CurrentTimeFormatted
    {
        get
        {
            var ts = TimeSpan.FromSeconds(CurrentTime);
            return ts.TotalHours >= 1
                ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
                : $"{ts.Minutes}:{ts.Seconds:D2}";
        }
    }

    public HashSet<string> SeenContent => [.. _gameStore.State.SeenContent];

    public void MarkSeen(string contentId) => _gameStore.Dispatch(new MarkContentSeenAction(contentId));

    public bool HasUnseenContent(LocationData location)
    {
        if (!SeenContent.Contains($"loc:{location.Name}")) return true;
        return location.Quests.Any(q => !SeenContent.Contains($"quest:{q.Name}"));
    }

    public bool HasUnseenContent(Cadence cadence)
    {
        if (!SeenContent.Contains($"cadence:{cadence.Name}")) return true;
        return cadence.Abilities.Any(a => UnlockedAbilities.Contains($"{cadence.Name}:{a.Ability.Name}") && !SeenContent.Contains($"ability:{cadence.Name}:{a.Ability.Name}"));
    }

    /// <summary>A location without quests isn't shown, so it can't be seen either.</summary>
    public bool HasAnyUnseenLocation => UsableLocations.Any(l => l.Quests.Any() && HasUnseenContent(l));
    public bool HasAnyUnseenCadence => UnlockedCadences.Any(c => HasUnseenContent(c));

    public void MarkLocationAsSeen(LocationData location)
    {
        MarkSeen($"loc:{location.Name}");
        foreach (var q in location.Quests) MarkSeen($"quest:{q.Name}");
    }

    public void MarkCadenceAsSeen(Cadence cadence)
    {
        MarkSeen($"cadence:{cadence.Name}");
        foreach (var a in cadence.Abilities)
        {
            if (UnlockedAbilities.Contains($"{cadence.Name}:{a.Ability.Name}"))
                MarkSeen($"ability:{cadence.Name}:{a.Ability.Name}");
        }
    }

    public event Action<string, int>? OnItemOverflow;

    public void Initialize()
    {
        Console.WriteLine("ResourceManager initializing...");
        _gameStore.Dispatch(new SetStateAction(GameState.Initial));

        Console.WriteLine("Initializing Locations...");
        UpdateUsableLocations();

        Console.WriteLine("ResourceManager initialized.");
    }

    public ItemRefinements Refinements => _refinements;

    public Location GetLocation(string name) => _locations.All.FirstOrDefault(l => l.Name == name) is var l && l.Name != null ? l : new Location(name, []);

    public void Tick(double deltaSeconds)
    {
        _gameStore.Dispatch(new TickAction(deltaSeconds));
        CheckAutoQuestTick();
        CheckHiddenCadences();
    }

    public IEnumerable<Quest> GetCompletedQuests() => _gameStore.State.CompletedQuests.Select(name => _quests.All.FirstOrDefault(q => q.Name == name) is var q && q.Name != null ? q : new Quest(name, ""));

    public bool IsCompleted(string questName) => _gameStore.State.CompletedQuests.Contains(questName);

    /// <summary>Whether any quest was ever finished.</summary>
    public bool HasStarted => !_gameStore.State.CompletedQuests.IsEmpty;

    public void ClearCompletedQuests()
    {
        foreach (var q in _gameStore.State.CompletedQuests)
        {
            _gameStore.Dispatch(new LockQuestAction(new Quest(q, "")));
        }
    }
}