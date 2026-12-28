namespace Mythril.Data;

public interface INamed
{
    string Name { get; }
}

public interface IContent<T>
{
    T[] All { get; }
}

public interface ISubContent<TKey, TValue> where TKey : notnull
{
    TValue this[TKey key] { get; }
    Dictionary<TKey, TValue> ByKey { get; }
}

public sealed class GameContent
{
    public Items Items { get; } = new();
    public Quests Quests { get; } = new();
    public Cadences Cadences { get; } = new();
    public Locations Locations { get; } = new();
    public QuestDetails QuestDetails { get; } = new();
    public QuestUnlocks QuestUnlocks { get; } = new();
    public CadenceAbilities Abilities { get; } = new();
    public QuestToCadenceUnlocks QuestToCadenceUnlocks { get; } = new();
    public Stats Stats { get; } = new();
    public StatAugments StatAugments { get; } = new();
    public AbilityAugments AbilityAugments { get; } = new();
    public ItemRefinements Refinements { get; } = new();
    public TravelRoutes TravelRoutes { get; } = new();
    public HiddenCadences HiddenCadences { get; } = new();
    public Notes Notes { get; } = new();
    public Story Story { get; } = new();
    public FormerNames FormerNames { get; } = new();
}
