namespace Mythril.Data;

public class JunctionManager(
    GameStore gameStore,
    InventoryManager inventory,
    GameContent content)
{
    private readonly GameStore _gameStore = gameStore;
    private readonly InventoryManager _inventory = inventory;
    private readonly StatAugments _statAugments = content.StatAugments;
    private readonly Cadences _cadences = content.Cadences;

    public List<Junction> Junctions => [.. _gameStore.State.Junctions];

    public Dictionary<string, Dictionary<string, int>> CharacterStatBoosts
        => _gameStore.State.CharacterPermanentStatBoosts.ToDictionary(k => k.Key, v => v.Value.ToDictionary(ik => ik.Key, iv => iv.Value));

    public event Action<Character>? OnCadenceUnassigned;

    public event Action<Character>? OnJunctionChanged;

    public void Initialize()
    { }

    public void UpdatePassiveBoosts(Character character, HashSet<string> unlockedAbilities)
    { }

    public void AssignCadence(Cadence cadence, Character character, HashSet<string> unlockedAbilities)
    {
        var prevOwner = GetAssignedCharacter(cadence);
        _gameStore.Dispatch(new AssignCadenceAction(cadence.Name, character.Name));

        if (prevOwner.HasValue && prevOwner.Value.Name != character.Name)
        {
            OnCadenceUnassigned?.Invoke(prevOwner.Value);
        }
        OnJunctionChanged?.Invoke(character);
    }

    public void Unassign(Cadence cadence, HashSet<string> unlockedAbilities)
    {
        if (_gameStore.State.AssignedCadences.TryGetValue(cadence.Name, out var owner) && owner != null)
        {
            _gameStore.Dispatch(new UnassignCadenceAction(cadence.Name));
            OnCadenceUnassigned?.Invoke(new Character(owner));
        }
    }

    public Character? GetAssignedCharacter(Cadence cadence)
    {
        var name = _gameStore.State.AssignedCadences.GetValueOrDefault(cadence.Name);
        return name != null ? new Character(name) : null;
    }

    public IEnumerable<Cadence> CurrentlyAssigned(Character character)
        => _gameStore.State.AssignedCadences.Where(x => x.Value == character.Name)
            .Select(x => _cadences.All.FirstOrDefault(c => c.Name == x.Key))
            .Where(c => c.Name != null);

    /// <summary>Every stat the spell is junctioned to, at most one for each hero.</summary>
    public IReadOnlyList<Junction> GetJunctionsOf(string magicName) => [.. _gameStore.State.Junctions.Where(j => j.Magic.Name == magicName)];

    /// <summary>The stat of this hero that has the spell.</summary>
    public Junction? FindJunction(Character character, string magicName) =>
        _gameStore.State.Junctions.FirstOrDefault(j => j.Character.Name == character.Name && j.Magic.Name == magicName);

    public IReadOnlyList<Junction> GetAffectedJunctions(IEnumerable<ItemQuantity> costs)
    {
        var costNames = costs.Select(c => c.Item.Name).ToHashSet();
        return [.. _gameStore.State.Junctions.Where(j => costNames.Contains(j.Magic.Name))];
    }

    /// <summary>Whether a cadence that the character has equipped can junction magic to this stat.</summary>
    public bool CanJunction(Character character, string statName)
    {
        var abilityName = GetJunctionAbilityName(statName);
        return CurrentlyAssigned(character).Any(c => c.Abilities.Any(a =>
            a.Ability.Name == abilityName && _gameStore.State.UnlockedAbilities.Contains($"{c.Name}:{abilityName}")));
    }

    /// <summary>
    /// Junctions a spell to a stat, or clears the stat when there is no spell. Several heroes can have the same spell, but
    /// each on one stat only: returns the junction the spell was moved from, if the hero had it on another stat.
    /// </summary>
    public Junction? JunctionMagic(Character character, Stat stat, Item magic, HashSet<string> unlockedAbilities)
    {
        var abilityName = GetJunctionAbilityName(stat.Name);
        var cadencesWithAbility = CurrentlyAssigned(character)
            .Where(c => c.Abilities.Any(a => a.Ability.Name == abilityName && unlockedAbilities.Contains($"{c.Name}:{a.Ability.Name}")));

        if (!cadencesWithAbility.Any()) return null;

        Junction? movedFrom = null;
        if (magic.Name != null)
        {
            movedFrom = FindJunction(character, magic.Name) is { } existing && existing.Stat.Name != stat.Name ? existing : null;
            _gameStore.Dispatch(new JunctionMagicAction(character, stat, magic));
        }
        else
        {
            _gameStore.Dispatch(new UnjunctionAction(character, stat));
        }

        OnJunctionChanged?.Invoke(character);
        return movedFrom;
    }

    public static string GetJunctionAbilityName(string statName) => statName switch
    {
        "Strength" => "J-Str",
        "Magic" => "J-Magic",
        "Vitality" => "J-Vit",
        "Speed" => "J-Speed",
        _ => "J-" + statName
    };

    public void AddStatBoost(Character character, string statName, int amount) => _gameStore.Dispatch(new AddStatBoostAction(character.Name, statName, amount));

    public int GetStatValue(Character character, string statName) =>
        CalculateStat(character, statName,
            _gameStore.State.Junctions.FirstOrDefault(j => j.Character.Name == character.Name && j.Stat.Name == statName)?.Magic);

    /// <summary>What the junctioned stat falls to when this much of its spell is spent.</summary>
    public int GetStatAfterSpending(Junction junction, int quantity) => CalculateStat(junction.Character, junction.Stat.Name, junction.Magic, quantity);

    private int CalculateStat(Character character, string statName, Item? magic, int spent = 0)
    {
        var baseValue = 10;

        // Apply permanent boosts
        if (_gameStore.State.CharacterPermanentStatBoosts.TryGetValue(character.Name, out var boosts))
        {
            baseValue += boosts.GetValueOrDefault(statName, 0);
        }

        // Apply passive ability boosts (calculated on demand for now)
        var assigned = CurrentlyAssigned(character);
        foreach (var cadence in assigned)
        {
            foreach (var unlock in cadence.Abilities)
            {
                if (_gameStore.State.UnlockedAbilities.Contains($"{cadence.Name}:{unlock.Ability.Name}") && unlock.Ability.Effects != null)
                {
                    foreach (var effect in unlock.Ability.Effects)
                    {
                        if (effect.Type == EffectType.StatBoost && effect.Target == statName)
                        {
                            baseValue += effect.Value;
                        }
                    }
                }
            }
        }

        if (magic is { Name: not null } spell)
        {
            baseValue += GetJunctionBonus(spell, statName, Math.Max(0, _inventory.GetQuantity(spell) - spent));
        }

        return Math.Min(255, baseValue);
    }

    /// <summary>What a stack of this size adds to the stat it is junctioned to.</summary>
    public int GetJunctionBonus(Item magic, string statName, int quantity)
    {
        var augment = _statAugments[magic].FirstOrDefault(a => a.Stat.Name == statName);
        return augment.Stat.Name != null ? (int)(quantity * (augment.ModifierAtFull / 100.0)) : quantity / 10;
    }

    /// <summary>
    /// How much this stat changes when the spell is junctioned to it, replacing the one there. A spell taken from another
    /// stat brings its whole stack; <see cref="GetPredictedLoss"/> tells what that other stat loses.
    /// </summary>
    public int GetPredictedStatDelta(Character character, Stat stat, Item magic) =>
        CalculateStat(character, stat.Name, magic) - GetStatValue(character, stat.Name);

    /// <summary>
    /// How much the hero's stat that has the spell now changes when the spell is junctioned to another of their stats, or
    /// null when none has it.
    /// </summary>
    public (Junction From, int Delta)? GetPredictedLoss(Character character, Item magic) => FindJunction(character, magic.Name) is { } from
        ? (from, CalculateStat(character, from.Stat.Name, null) - GetStatValue(character, from.Stat.Name))
        : null;

    public void RestoreAssignment(Cadence cadence, Character character) => _gameStore.Dispatch(new AssignCadenceAction(cadence.Name, character.Name));
}