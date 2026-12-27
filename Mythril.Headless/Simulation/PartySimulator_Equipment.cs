using Mythril.Data;

namespace Mythril.Headless.Simulation;

// Deciding who carries which cadence and spell, for the party as a whole. A quest or party fight that needs more than a
// hero has gets its own plan, which wins until it has started.
public sealed partial class PartySimulator
{
    private readonly HashSet<string> _wantsChange = [];
    private List<Item> _wantedSpells = [];
    private sealed record GatePlan(QuestData Quest, Character Hero, IReadOnlyList<string> Cadences, List<ItemQuantity> Needs);

    private GatePlan? _focus;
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

        var spells = _content.Items.All.Where(i => i.ItemType == ItemType.Spell).ToList();
        var plannable = spells.Where(s => PotentialQuantity(s) > 0).ToList();
        _wantedSpells = [];
        foreach (var hero in _heroes)
        {
            var stats = GetJunctionableStats(hero);
            _wantedSpells = [.. _wantedSpells.Union(ChooseSpells(stats, plannable, PotentialQuantity, null).Values)];

            var role = _party?.Roles.FirstOrDefault(r => r.Hero.Name == hero.Name);
            var gate = role is not null ? new Dictionary<string, int> { [role.Stat] = role.Required }
                : _focus?.Hero.Name == hero.Name ? GetGate(_focus.Quest, hero) : null;
            var held = _junctions.Junctions.Where(j => j.Character.Name == hero.Name).ToDictionary(j => j.Stat.Name, j => j.Magic);
            var chosen = ChooseSpells(stats, spells, Game.Inventory.GetQuantity, gate);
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
                }
            }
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

    /// <summary>
    /// The hero, cadences and spells that pass the quest's stat gate at the lowest cost, or null when it is out of reach for
    /// now. A hero only gets the cadences of others when their own don't suffice.
    /// </summary>
    private GatePlan? PlanGate(QuestData quest)
    {
        var plans = _heroes.Select(h => PlanGate(quest, h, [])).OfType<GatePlan>().ToList();
        if (plans.Count == 0) plans = [.. _heroes.SelectMany(h => GetCadencesFor(quest, h).Select(c => PlanGate(quest, h, c))).OfType<GatePlan>()];
        return plans.MinBy(p => MissingCost(p.Needs) + p.Cadences.Count);
    }

    /// <summary>Every way to give the hero cadences for the stats of the quest that they can't junction yet.</summary>
    private IEnumerable<IReadOnlyList<string>> GetCadencesFor(QuestData quest, Character hero)
    {
        var owned = GetJunctionableStats(hero);
        IEnumerable<IReadOnlyList<string>> ways = [[]];
        foreach (var stat in quest.RequiredStats!.Where(r => r.Value > TaskScaling.BaseStat && !owned.Contains(r.Key)).Select(r => r.Key))
        {
            var sources = UnlockedCadences.Where(c => GetJunctionableStats(c).Contains(stat)).Select(c => c.Name).ToList();
            ways = [.. from way in ways from source in sources select way.Contains(source) ? way : [.. way, source]];
        }
        return ways;
    }

    private GatePlan? PlanGate(QuestData quest, Character hero, IReadOnlyList<string> cadences)
    {
        var gate = GetGate(quest, hero);
        var spells = _content.Items.All.Where(i => i.ItemType == ItemType.Spell).ToList();
        var stats = GetJunctionableStats(hero);
        stats.UnionWith(UnlockedCadences.Where(c => cadences.Contains(c.Name)).SelectMany(GetJunctionableStats));
        var plan = ChooseSpells(stats, spells, PotentialQuantity, gate);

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
        return new GatePlan(quest, hero, cadences, needs);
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
            var hero = _party?.Roles.FirstOrDefault(r => r.Cadence == name)?.Hero ?? (_party is null && _focus?.Cadences.Contains(name) == true ? _focus.Hero : planned);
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

    /// <summary>
    /// Which hero gets which cadence. The heroes take turns, and each picks the one that adds most to what they can do:
    /// first stats they can't raise yet, then task slots and repeats.
    /// </summary>
    private Dictionary<string, Character> PlanCadences()
    {
        var plan = new Dictionary<string, Character>();
        var left = UnlockedCadences.ToList();
        var carried = _heroes.Select(_ => new Load([], 0, 0)).ToArray();
        for (var isDone = false; !isDone;)
        {
            isDone = true;
            foreach (var (i, hero) in _heroes.Index())
            {
                var load = carried[i];
                double Gain(Cadence c) => (GetJunctionableStats(c).Except(load.Stats).Count() * 10)
                    + Math.Max(0, GetBestEffect(c, EffectType.Logistics) - load.Slots)
                    + (0.5 * Math.Max(0, GetBestEffect(c, EffectType.AutoQuest) - load.Repeats));
                if (left.Count == 0 || left.MaxBy(Gain) is var pick && Gain(pick) <= 0) continue;
                plan[pick.Name] = hero;
                left.Remove(pick);
                carried[i] = new Load([.. load.Stats, .. GetJunctionableStats(pick)],
                    Math.Max(load.Slots, GetBestEffect(pick, EffectType.Logistics)), Math.Max(load.Repeats, GetBestEffect(pick, EffectType.AutoQuest)));
                isDone = false;
            }
        }

        // The rest are only useful for their recipes, so give them to the heroes who carry least.
        foreach (var cadence in left) plan[cadence.Name] = _heroes.Reverse().MinBy(h => plan.Values.Count(o => o.Name == h.Name));
        return plan;
    }

    private sealed record Load(HashSet<string> Stats, int Slots, int Repeats);

    private int GetBestEffect(Cadence cadence, EffectType type) => cadence.Abilities
        .Where(a => _store.State.UnlockedAbilities.Contains($"{cadence.Name}:{a.Name}"))
        .SelectMany(a => a.Ability.Effects ?? []).Where(e => e.Type == type)
        .Select(e => e.Value).DefaultIfEmpty(0).Max();
}
