using System.Collections.Immutable;

namespace Mythril.Data;

public record GameState(
    ImmutableDictionary<string, int> Inventory,
    int MagicCapacity,
    ImmutableHashSet<string> PinnedItems,
    ImmutableDictionary<string, string?> AssignedCadences, // CadenceName -> CharacterName?
    ImmutableList<Junction> Junctions,
    ImmutableDictionary<string, ImmutableDictionary<string, int>> CharacterPermanentStatBoosts,
    ImmutableHashSet<string> CompletedQuests,
    ImmutableHashSet<string> UnlockedAbilities,
    ImmutableList<QuestProgress> ActiveQuests,
    ImmutableDictionary<string, bool> AutoQuestEnabled,
    ImmutableDictionary<string, string?> LastFinishedActivity, // "CharacterName_SlotIndex" -> TaskName
    ImmutableHashSet<string> StarredRecipes,
    ImmutableHashSet<string> UnlockedLocationNames,
    ImmutableHashSet<string> UnlockedCadenceNames,
    ImmutableHashSet<string> HighlightedPath,
    ImmutableHashSet<string> SeenContent,
    double CurrentTime,
    bool IsTestMode,
    bool HasUnseenCadence,
    bool HasUnseenWorkshop,
    string ActiveTab,
    ImmutableDictionary<string, string>? CharacterLocations = null,
    bool HasSeenPaceNote = true, // Only saves from before the progression redesign start without it.
    bool HasSeenSpellNote = true, // Only saves with a Tier II spell from before the spell tiers start without it.
    ImmutableDictionary<string, string>? HeroNames = null, // Hero id -> the name the player chose
    ImmutableList<string>? StoryOrder = null, // The quests that told something when they were first finished, oldest first
    ImmutableDictionary<string, double>? SurgeRecharge = null, // Surge quest -> seconds until all its charges are back
    ImmutableList<string>? PinnedGoals = null // "quest:Name" or "ability:Cadence:Name", oldest first
)
{
    public ImmutableDictionary<string, string> CharacterLocations { get; init; } = CharacterLocations ?? [];
    public ImmutableDictionary<string, string> HeroNames { get; init; } = HeroNames ?? [];
    public ImmutableList<string> StoryOrder { get; init; } = StoryOrder ?? [];
    public ImmutableDictionary<string, double> SurgeRecharge { get; init; } = SurgeRecharge ?? [];
    public ImmutableList<string> PinnedGoals { get; init; } = PinnedGoals ?? [];

    public static GameState Initial => new(
        Inventory: [],
        MagicCapacity: 30,
        PinnedItems: [],
        AssignedCadences: [],
        Junctions: [],
        CharacterPermanentStatBoosts: [],
        CompletedQuests: [],
        UnlockedAbilities: [],
        ActiveQuests: [],
        AutoQuestEnabled: [],
        LastFinishedActivity: [],
        StarredRecipes: [],
        UnlockedLocationNames: [],
        UnlockedCadenceNames: [],
        HighlightedPath: [],
        SeenContent: [],
        CurrentTime: 0,
        IsTestMode: false,
        HasUnseenCadence: false,
        HasUnseenWorkshop: false,
        ActiveTab: "hand"
    );
}

public static class NamedExtensions
{
    public static Dictionary<string, T> ToNamedDictionary<T>(this IEnumerable<T> source) where T : INamed
        => source.ToDictionary(x => x.Name);

    public static Dictionary<string, TValue> ToNamedDictionary<T, TValue>(this IEnumerable<T> source, Func<T, TValue> valueSelector) where T : INamed
        => source.ToDictionary(x => x.Name, valueSelector);
}