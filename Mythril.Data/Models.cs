using System.Text.Json.Serialization;

namespace Mythril.Data;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum QuestType
{
    Single,
    Recurring,
    Unlock,
    /// <summary>Can be repeated, but every run takes a charge. See <see cref="SurgeQuests"/>.</summary>
    Surge
}

public partial record struct Quest(string Name, string Description) : INamed;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ItemType
{
    Currency,
    Consumable,
    Material,
    Spell,
    KeyItem,
}

public partial record struct Item(string Name, string Description, ItemType ItemType) : INamed
{
    public string Category => ItemType switch
    {
        ItemType.Spell => "Magic",
        ItemType.KeyItem => "Key Items",
        _ => "Materials"
    };

    /// <summary>A strengthened spell. It takes a stat to 210 at most; only the compound spells go further.</summary>
    public bool IsTierII => ItemType == ItemType.Spell && Name.EndsWith(" II", StringComparison.Ordinal);
}

public readonly record struct ItemQuantity(Item Item, int Quantity = 1);

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EffectType
{
    MagicCapacity,
    AutoQuest,
    Logistics,
    StatBoost,
    TravelReduction,
    LocationAura,
    /// <summary>The hero takes Value percent less time for quests of the kind in Target.</summary>
    QuestSpeed,
    /// <summary>The hero brings back Value percent more materials from repeatable quests of the kind in Target.</summary>
    MaterialBonus,
    /// <summary>The hero makes Value percent more workshop batches in the same time.</summary>
    WorkshopSpeed,
}

public record EffectDefinition(EffectType Type, int Value, string? Target = null);
public record ActiveLocationAura(string AbilityName, string CadenceName, string SourceCharacterName, string Target, int Value);

/// <summary>A stat a quest asks for, with the auras that lower it, and the stat of the hero who comes closest.</summary>
public sealed record StatNeed(string Stat, int Required, int Best)
{
    public bool IsMet => Best >= Required;
}

public partial record struct CadenceAbility(string Name, string Description) : INamed
{
    public Dictionary<string, string> Metadata { get; init; } = [];
    public EffectDefinition[] Effects { get; init; } = [];

    public bool Equals(CadenceAbility other)
    {
        if (Name != other.Name || Description != other.Description) return false;

        var thisMeta = Metadata ?? [];
        var otherMeta = other.Metadata ?? [];
        if (thisMeta.Count != otherMeta.Count) return false;
        foreach (var kvp in thisMeta)
        {
            if (!otherMeta.TryGetValue(kvp.Key, out var val) || val != kvp.Value) return false;
        }

        var thisEffects = Effects ?? [];
        var otherEffects = other.Effects ?? [];
        if (thisEffects.Length != otherEffects.Length) return false;
        for (var i = 0; i < thisEffects.Length; i++)
        {
            if (thisEffects[i] != otherEffects[i]) return false;
        }

        return true;
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Name);
        hash.Add(Description);

        var thisMeta = Metadata ?? [];
        foreach (var kvp in thisMeta.OrderBy(x => x.Key))
        {
            hash.Add(kvp.Key);
            hash.Add(kvp.Value);
        }

        var thisEffects = Effects ?? [];
        foreach (var effect in thisEffects)
        {
            hash.Add(effect);
        }

        return hash.ToHashCode();
    }
}

public readonly record struct CadenceUnlock(string CadenceName, CadenceAbility Ability, ItemQuantity[] Requirements, string PrimaryStat = "Magic") : IGameTask
{
    public string Name => Ability.Name;
    public string Description => Ability.Description;
    public int BaseDurationSeconds => 30;
    public string TaskTypeKey => "CadenceUnlock";
}

public partial record struct Cadence(string Name, string Description, CadenceUnlock[] Abilities) : INamed, IDroppable;

public partial record struct Location(string Name, IEnumerable<Quest> Quests, string? RequiredQuest = null, string? Type = null) : INamed
{
    /// <summary>Where the map draws it, or null when the map doesn't show it.</summary>
    public MapPlace? Map { get; init; }
}

/// <summary>A location on the map of the world. Every point is an x and a y in art pixels.</summary>
/// <param name="At">Where its landmark stands.</param>
/// <param name="Label">The middle of the lower edge of its name.</param>
/// <param name="Spots">The feet of each of the three heroes. The road passes far enough below them that nobody walks over a hero who stands there.</param>
/// <param name="Road">The corners of the road from the location that leads here, or only the point where the first location's roads start.</param>
/// <param name="Props">What stands there.</param>
public sealed record MapPlace(int[] At, int[] Label, int[][] Spots, int[][] Road, MapProp[] Props);

/// <summary>A sprite, or a sheet with an "idle" clip, from the art of the world.</summary>
/// <param name="X">From the landmark to the middle of its lower edge.</param>
/// <param name="Before">What stands there instead until the story of the location is done.</param>
public sealed record MapProp(string Name, int X, int Y, string? Before = null);

public partial record struct Character(string Name)
{
    public string Color => Name switch
    {
        "Protagonist" => "#ff4444",
        "Wifu" => "#4444ff",
        "Himbo" => "#44ff44",
        _ => "#00adb5"
    };

    public string Icon => Name switch
    {
        "Protagonist" => "person",
        "Wifu" => "face",
        "Himbo" => "sentiment_satisfied_alt",
        _ => "account_circle"
    };
}

public partial record struct Stat(string Name, string Description) : INamed;

public readonly record struct StatAugment(Stat Stat, int ModifierAtFull);

public readonly record struct QuestDetail(
    int DurationSeconds,
    ItemQuantity[] Requirements,
    ItemQuantity[] Rewards,
    QuestType Type,
    string PrimaryStat = "Vitality",
    Dictionary<string, int>? RequiredStats = null,
    Dictionary<string, int>? StatRewards = null,
    EffectDefinition[]? Effects = null,
    string? Kind = null,
    string? Story = null,
    bool IsParty = false,
    bool IsBoss = false,
    // "Cadence:Ability". The quest stays hidden until one of these is learned. Null when it waits for none.
    string[]? OpenedByAbilities = null);

public readonly record struct Recipe(int InputQuantity, Item OutputItem, int OutputQuantity, ItemQuantity[]? AdditionalInputs = null);

public readonly record struct RefinementData(CadenceAbility Ability, Item InputItem, Recipe Recipe, string PrimaryStat = "Strength") : IGameTask
{
    public string Name => $"{Ability.Name} ({InputItem.Name}): {Recipe.OutputItem.Name}";
    public string Description => Recipe.AdditionalInputs != null && Recipe.AdditionalInputs.Length > 0
        ? $"Refine {Recipe.InputQuantity}x {InputItem.Name} + {string.Join(", ", Recipe.AdditionalInputs.Select(i => $"{i.Quantity}x {i.Item.Name}"))} into {Recipe.OutputQuantity}x {Recipe.OutputItem.Name}"
        : $"Refine {Recipe.InputQuantity}x {InputItem.Name} into {Recipe.OutputQuantity}x {Recipe.OutputItem.Name}";
    public int BaseDurationSeconds => 15;
    public string TaskTypeKey => "Refinement";
}

public record QuestStopped(string CharacterName, string QuestName, string StatName, int RequiredValue);

/// <param name="PendingQuestSeconds">How long the quest will take, when that was settled at departure.</param>
public record TravelTask(
    string OriginLocation,
    string DestinationLocation,
    int TravelDurationSeconds,
    QuestData? PendingQuest = null,
    int? PendingQuestSeconds = null) : IGameTask
{
    public string Name => $"Travel to {DestinationLocation}";
    public string Description => PendingQuest != null
        ? $"{OriginLocation} -> {DestinationLocation} (Next: {PendingQuest.Name})"
        : $"{OriginLocation} -> {DestinationLocation}";
    public string PrimaryStat => string.Empty;
    public int BaseDurationSeconds => TravelDurationSeconds;
    public string TaskTypeKey => "Travel";
}
