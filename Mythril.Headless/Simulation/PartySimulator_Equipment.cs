using Mythril.Data;

namespace Mythril.Headless.Simulation;

// Deciding who carries which cadence and spell. The first hero gets the best of everything, because one strong hero
// passes the stat requirements soonest; the others share what is left.
public sealed partial class PartySimulator
{
    private readonly HashSet<string> _wantsChange = [];
    private List<Item> _wantedSpells = [];
    private QuestData? _focus;
    private int _plannedFor = -1;
    private Dictionary<string, Character> _cadencePlan = [];

    private static bool IsGated(IGameTask task) =>
        task is QuestData { RequiredStats.Count: > 0 } || task is TravelTask { PendingQuest.RequiredStats.Count: > 0 };

    // The game cancels a gated quest when its hero's stats drop, so equipment has to wait for it. Heroes who gather for a
    // party quest may still change theirs.
    private bool IsLocked(Character hero) => _store.State.ActiveQuests.Any(q => q.Character.Name == hero.Name && !q.KeepsRequirement && !q.IsGathering && IsGated(q.Item));

    private void EquipParty()
    {
        _wantsChange.Clear();
        AssignCadences();

        var free = _content.Items.All.Where(i => i.ItemType == ItemType.Spell).ToList();
        foreach (var hero in _heroes.Where(IsLocked))
            free.RemoveAll(s => _junctions.GetSpellOwner(s.Name)?.Character.Name == hero.Name);

        var plannable = _content.Items.All.Where(i => i.ItemType == ItemType.Spell && PotentialQuantity(i) > 0).ToList();
        _wantedSpells = [];
        foreach (var hero in _heroes)
        {
            var stats = GetJunctionableStats(hero);
            foreach (var spell in ChooseSpells(stats, plannable, PotentialQuantity, null).Values.ToList())
            {
                plannable.Remove(spell);
                _wantedSpells.Add(spell);
            }

            var role = _party?.Roles.FirstOrDefault(r => r.Hero.Name == hero.Name);
            var gate = role is not null ? new Dictionary<string, int> { [role.Stat] = role.Required }
                : _focus != null && hero.Name == _heroes[0].Name ? GetGate(_focus, hero) : null;
            var held = _junctions.Junctions.Where(j => j.Character.Name == hero.Name).ToDictionary(j => j.Stat.Name, j => j.Magic);
            List<Item> options = IsLocked(hero) ? [.. free, .. held.Values] : [.. free];

            // What another hero needs for a party quest is given up, as soon as the work it is used for ends.
            bool IsPromised(Item spell) => _party?.Roles.Any(r => r.Hero.Name != hero.Name && r.Spell == spell) == true;
            options.RemoveAll(IsPromised);
            if (IsLocked(hero) && held.Values.Any(IsPromised)) _wantsChange.Add(hero.Name);
            foreach (var stat in held.Keys.Where(k => IsPromised(held[k])).ToList()) held.Remove(stat);
            var chosen = ChooseSpells(stats, options, Game.Inventory.GetQuantity, gate);
            if (Worth(chosen, gate) > Worth(held, gate) + 5)
            {
                if (IsLocked(hero))
                {
                    _wantsChange.Add(hero.Name);
                }
                else
                {
                    foreach (var (stat, spell) in chosen)
                    {
                        var target = _content.Stats.All.First(s => s.Name == stat);
                        _junctions.JunctionMagic(hero, target, spell, Game.UnlockedAbilities);
                        _run.Actions.Add(new PlayerAction(Now, hero, Stat: target, Spell: spell));
                    }
                    held = chosen;
                }
            }
            free.RemoveAll(held.Values.Contains);
        }
        ForgetCancelledTasks();
    }

    private double Worth(Dictionary<string, Item> spells, Dictionary<string, int>? gate) =>
        _content.Stats.All.Sum(s => Worth(s.Name, spells.TryGetValue(s.Name, out var spell) ? spell : null, Game.Inventory.GetQuantity, gate));

    private double Worth(string stat, Item? spell, Func<Item, int> quantity, Dictionary<string, int>? gate)
    {
        var value = Math.Min(255, TaskScaling.BaseStat + (spell is { } s ? _junctions.GetJunctionBonus(s, stat, quantity(s)) : 0));
        var shortfall = gate != null ? Math.Max(0, gate.GetValueOrDefault(stat) - value) : 0;
        return value - (1000.0 * shortfall);
    }

    private HashSet<string> GetJunctionableStats(Cadence cadence) =>
        [.. _content.Stats.All.Select(s => s.Name).Where(s => _store.State.UnlockedAbilities.Contains($"{cadence.Name}:{JunctionManager.GetJunctionAbilityName(s)}"))];

    private HashSet<string> GetJunctionableStats(Character hero) =>
        [.. UnlockedCadences.Where(c => _junctions.GetAssignedCharacter(c)?.Name == hero.Name).SelectMany(GetJunctionableStats)];

    // In the order of the content file. The game keeps them in a hash set, whose order differs from run to run.
    private IEnumerable<Cadence> UnlockedCadences => _content.Cadences.All.Where(c => _store.State.UnlockedCadenceNames.Contains(c.Name));

    private int PotentialQuantity(Item spell) =>
        _prices.TryGetValue(spell.Name, out var price) && !double.IsInfinity(price.Seconds)
            ? Game.Inventory.MagicCapacity : Game.Inventory.GetQuantity(spell);

    /// <summary>The best spell for each stat, using each spell once. Works through the spells, keeping the best result per set of filled stats.</summary>
    private Dictionary<string, Item> ChooseSpells(IReadOnlyCollection<string> stats, List<Item> spells, Func<Item, int> quantity, Dictionary<string, int>? gate)
    {
        var names = stats.ToList();
        var stocked = spells.Where(s => quantity(s) > 0).ToList();
        var gains = new double[1 << names.Count];
        var choices = new int[1 << names.Count][];
        Array.Fill(gains, double.NegativeInfinity);
        gains[0] = 0;
        choices[0] = [.. names.Select(_ => -1)];
        for (var spell = 0; spell < stocked.Count; spell++)
        {
            var added = names.Select(n => Worth(n, stocked[spell], quantity, gate) - Worth(n, null, quantity, gate)).ToArray();
            for (var filled = gains.Length - 1; filled >= 0; filled--)
            {
                if (choices[filled] == null) continue;
                for (var stat = 0; stat < names.Count; stat++)
                {
                    var next = filled | (1 << stat);
                    if (next == filled || gains[filled] + added[stat] <= gains[next]) continue;
                    gains[next] = gains[filled] + added[stat];
                    choices[next] = [.. choices[filled]];
                    choices[next][stat] = spell;
                }
            }
        }
        var best = choices[Array.IndexOf(gains, gains.Max())];
        return names.Index().Where(n => best[n.Index] >= 0).ToDictionary(n => n.Item, n => stocked[best[n.Index]]);
    }

    private Dictionary<string, int> GetGate(QuestData quest, Character hero) =>
        quest.RequiredStats!.ToDictionary(r => r.Key, r => Game.GetEffectiveRequiredStat(quest, hero, r.Value));

    /// <summary>The spells the first hero needs to pass the quest's stat gate, or null when it is out of reach for now.</summary>
    private List<ItemQuantity>? GetNeedsForGate(QuestData quest)
    {
        var hero = _heroes[0];
        var gate = GetGate(quest, hero);
        var spells = _content.Items.All.Where(i => i.ItemType == ItemType.Spell).ToList();
        var plan = ChooseSpells(GetJunctionableStats(hero), spells, PotentialQuantity, gate);

        var needs = new List<ItemQuantity>();
        foreach (var (stat, required) in gate)
        {
            if (required <= TaskScaling.BaseStat) continue;
            if (!plan.TryGetValue(stat, out var spell)) return null;
            var quantity = Enumerable.Range(1, PotentialQuantity(spell))
                .FirstOrDefault(q => TaskScaling.BaseStat + _junctions.GetJunctionBonus(spell, stat, q) >= required);
            if (quantity == 0) return null;
            needs.Add(new ItemQuantity(spell, quantity));
        }
        return needs;
    }

    private void AssignCadences()
    {
        var state = _store.State;
        var version = state.UnlockedCadenceNames.Count + (1000 * state.UnlockedAbilities.Count);
        if (version != _plannedFor)
        {
            _plannedFor = version;
            _cadencePlan = PlanCadences();
        }

        foreach (var (name, planned) in _cadencePlan)
        {
            var hero = _party?.Roles.FirstOrDefault(r => r.Cadence == name)?.Hero ?? planned;
            var cadence = _content.Cadences.All.First(c => c.Name == name);
            var owner = _junctions.GetAssignedCharacter(cadence);
            if (owner?.Name == hero.Name) continue;
            // Any change of equipment makes the game check a hero's running quests again.
            var locked = _heroes.Where(h => (h.Name == hero.Name || h.Name == owner?.Name) && IsLocked(h)).ToList();
            if (locked.Count > 0)
            {
                _wantsChange.UnionWith(locked.Select(h => h.Name));
                continue;
            }
            if (owner is { } from)
            {
                var isInUse = state.ActiveQuests.Any(q => q.Character.Name == from.Name && q.Item is RefinementData r && cadence.Abilities.Any(a => a.Name == r.Ability.Name));
                if (isInUse) continue;
            }
            _junctions.AssignCadence(cadence, hero, Game.UnlockedAbilities);
            _run.Actions.Add(new PlayerAction(Now, hero, Cadence: cadence));
        }
    }

    private Dictionary<string, Character> PlanCadences()
    {
        var plan = new Dictionary<string, Character>();
        var left = UnlockedCadences.ToList();
        int Best(Cadence c, EffectType type) => c.Abilities
            .Where(a => _store.State.UnlockedAbilities.Contains($"{c.Name}:{a.Name}"))
            .SelectMany(a => a.Ability.Effects ?? []).Where(e => e.Type == type)
            .Select(e => e.Value).DefaultIfEmpty(0).Max();

        foreach (var hero in _heroes)
        {
            var covered = new HashSet<string>();
            var (slots, repeats) = (0, 0);
            while (left.Count > 0)
            {
                double Gain(Cadence c) => (GetJunctionableStats(c).Except(covered).Count() * 10)
                    + Math.Max(0, Best(c, EffectType.Logistics) - slots)
                    + (0.5 * Math.Max(0, Best(c, EffectType.AutoQuest) - repeats));
                var pick = left.MaxBy(Gain);
                if (Gain(pick) <= 0) break;
                plan[pick.Name] = hero;
                left.Remove(pick);
                covered.UnionWith(GetJunctionableStats(pick));
                slots = Math.Max(slots, Best(pick, EffectType.Logistics));
                repeats = Math.Max(repeats, Best(pick, EffectType.AutoQuest));
            }
        }

        // The rest are only useful for their recipes, so give them to the heroes who carry least.
        foreach (var cadence in left)
            plan[cadence.Name] = _heroes.Reverse().MinBy(h => plan.Values.Count(o => o.Name == h.Name));
        return plan;
    }
}
