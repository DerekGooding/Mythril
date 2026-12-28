using Mythril.Data;

namespace Mythril.Headless.Simulation;

// Deciding what to do next: price every item in worker-seconds, then work on the cheapest goals first.
public sealed partial class PartySimulator
{
    private sealed record Activity(IGameTask Task, ItemQuantity[] Inputs, ItemQuantity[] Outputs);

    private sealed record Goal(IGameTask? Task, IReadOnlyList<ItemQuantity> Needs, double Score);

    private const int SavingsStep = 5000;

    private readonly record struct Job(IGameTask Task, int Runs);

    private Dictionary<string, (double Seconds, Activity? Source)> _prices = [];

    private void AssignIdleHeroes()
    {
        var hasFreeSlot = _heroes.Any(HasFreeSlot);
        if (!hasFreeSlot) return;

        RefreshAnswers();
        _prices = PriceItems();
        SettlePrices();
        var goals = GetGoals();
        var stock = new Stock(this);
        // Nobody stands around: with nothing else to do, heroes save up money for what comes next.
        goals.AddRange(_content.Items.All.Where(i => i.ItemType == ItemType.Currency)
            .Select(i => new Goal(null, [new ItemQuantity(i, stock.Available(i.Name) + SavingsStep)], 0)));

        foreach (var goal in goals)
        {
            var jobs = new List<Job>();
            var isReady = true;
            foreach (var need in goal.Needs) isReady &= stock.Reserve(need.Item.Name, need.Quantity, jobs);
            if (goal.Task != null && isReady) jobs.Insert(0, new Job(goal.Task, 1));

            foreach (var job in jobs)
            {
                if (job.Task is QuestData { IsParty: true } party)
                {
                    if (!CanGather(party)) continue;
                    foreach (var hero in _heroes.Where(h => CanTakeOn(party, h))) Start(party, hero);
                    continue;
                }
                for (var i = 0; i < job.Runs; i++)
                {
                    if (PickHero(job.Task) is not { } hero || !Start(job.Task, hero)) break;
                }
            }
            if (!_heroes.Any(HasFreeSlot)) return;
        }

        // Some may still be free when only a stronger hero can do the best-paid work.
        foreach (var hero in _heroes)
        {
            var paid = OpenQuests
                .Where(q => q.Type == QuestType.Recurring && !IsGated(q) && q.Requirements.Length == 0 && Income(q) > 0)
                .OrderByDescending(q => Income(q) / GetSecondsPerRun(q, hero))
                .FirstOrDefault();
            while (paid != null && HasFreeSlot(hero) && Start(paid, hero)) { }
        }
    }

    /// <summary>What one of many runs takes, including what a repeat by hand costs a hero without auto-quest.</summary>
    private double GetSecondsPerRun(IGameTask task, Character hero) =>
        GetSeconds(task, hero) + (Game.RepeatsByItself(task, hero, 0) ? 0 : ResourceManager.CompletionPauseSeconds + ReactionSeconds);

    private static double Income(QuestData quest) => quest.Rewards.Where(r => r.Item.ItemType == ItemType.Currency).Sum(r => r.Quantity);

    private bool HasFreeSlot(Character hero) =>
        _store.State.ActiveQuests.Count(q => q.Character.Name == hero.Name) < Game.GetTaskLimit(hero);

    private bool CanTakeOn(IGameTask task, Character hero) => HasFreeSlot(hero) && Game.IsFreeFor(task, hero);

    /// <summary>When a hero who can't take the task on now will be able to.</summary>
    private double GetSecondsUntilFree(IGameTask task, Character hero)
    {
        var busy = Game.ActiveQuests.Where(q => q.Character.Name == hero.Name).ToList();
        if (Game.GetAdventure(hero) is not { } adventure || Game.IsFreeFor(task, hero)) return busy.Min(GetSecondsLeft);
        return busy.Where(q => (q.Item is TravelTask travel ? travel.PendingQuest : q.Item as QuestData)?.Name == adventure.Name)
            .Max(q => GetSecondsLeft(q) + (q.Item is TravelTask ? GetSeconds(adventure, hero) : 0));
    }

    private static bool IsRepeatable(IGameTask task) => task is RefinementData or QuestData { Type: QuestType.Recurring };

    private Character? PickHero(IGameTask task)
    {
        double SecondsFor(Character h) => GetSeconds(task, h)
            + (task is QuestData q && Game.GetLocationForQuest(q.Quest) is { } where ? Game.GetTravelSeconds(h, where) : 0);

        var candidates = _heroes.Where(h => CanTakeOn(task, h) && !(IsGated(task) && _wantsChange.Contains(h.Name)) && Game.CanAfford(task, h)).ToList();
        if (candidates.Count == 0) return null;
        // Repeated work goes to whoever gets the most out of their time, which isn't always the fastest.
        double YieldOf(Character h) => task is QuestData { Type: QuestType.Recurring } q ? Ask(q, h).Rewards!.Sum(r => r.Quantity) : 1;
        var best = candidates.MinBy(h => SecondsFor(h) / Math.Max(1, YieldOf(h)));

        // Leave one-time work to a stronger hero who will be free soon enough to finish it first.
        if (!IsRepeatable(task))
        {
            var seconds = SecondsFor(best);
            foreach (var busy in _heroes.Where(h => !CanTakeOn(task, h) && Game.CanAfford(task, h)))
            {
                var wait = GetSecondsUntilFree(task, busy);
                if (wait + SecondsFor(busy) < seconds * 0.7) return null;
            }
        }
        return best;
    }

    public static IEnumerable<string> GetRecipeNames(GameContent content) => GetRecipes(content).Select(r => r.Task.Name);

    private static List<Activity> GetRecipes(GameContent content) =>
        [.. from refinement in content.Refinements.ByKey
            from recipe in refinement.Value.Recipes
            select new Activity(
                new RefinementData(refinement.Key, recipe.Key, recipe.Value, refinement.Value.PrimaryStat),
                [new ItemQuantity(recipe.Key, recipe.Value.InputQuantity), .. recipe.Value.AdditionalInputs ?? []],
                [new ItemQuantity(recipe.Value.OutputItem, recipe.Value.OutputQuantity)])];

    /// <summary>The cheapest way to get each item, in worker-seconds, including the work for its ingredients.</summary>
    private Dictionary<string, (double Seconds, Activity? Source)> PriceItems()
    {
        var prices = _content.Items.All.ToDictionary(i => i.Name, _ => (Seconds: double.PositiveInfinity, Source: (Activity?)null));
        var timed = Repeatable
            .Select(a => (Activity: a, Able: _heroes.Where(h => IsAllowed(a.Task, h)).ToList()))
            .SelectMany(a => a.Able.Select(h => (Activity: a.Activity with { Outputs = GetOutputs(a.Activity, h) }, Seconds: GetSecondsPerRun(a.Activity.Task, h))))
            .ToList();

        double PriceOf(ItemQuantity input, bool isLeftover)
        {
            var price = prices[input.Item.Name].Seconds;
            return isLeftover && double.IsInfinity(price) && Game.Inventory.Has(input.Item, input.Quantity) ? 0 : price * input.Quantity;
        }

        // First what can be made again and again, then what can only be made from leftovers of one-time rewards.
        var renewable = new HashSet<string>();
        FindPrices(isLeftover: false);
        renewable = prices.Where(p => p.Value.Source != null).Select(p => p.Key).ToHashSet();
        if (renewable.Count < prices.Count) FindPrices(isLeftover: true);
        return prices;

        void FindPrices(bool isLeftover)
        {
            for (var changed = true; changed;)
            {
                changed = false;
                foreach (var (activity, seconds) in timed)
                {
                    var total = seconds + activity.Inputs.Sum(i => PriceOf(i, isLeftover));
                    foreach (var output in activity.Outputs)
                    {
                        if (isLeftover && renewable.Contains(output.Item.Name)) continue;
                        var each = total / output.Quantity;
                        if (each >= prices[output.Item.Name].Seconds - 1e-9) continue;
                        // A stack can't hold enough of this spell for one run.
                        if (activity.Inputs.Any(i => i.Item.ItemType == ItemType.Spell && i.Quantity > Game.Inventory.MagicCapacity)) continue;
                        prices[output.Item.Name] = (each, activity);
                        changed = true;
                    }
                }
            }
        }
    }

    private double MissingCost(IEnumerable<ItemQuantity> needs)
    {
        var total = 0.0;
        foreach (var need in needs)
        {
            if (need.Item.ItemType == ItemType.Spell && need.Quantity > Game.Inventory.MagicCapacity) return double.PositiveInfinity;
            var missing = need.Quantity - Game.Inventory.GetQuantity(need.Item);
            if (missing > 0) total += missing * _prices[need.Item.Name].Seconds;
        }
        return total;
    }

    private readonly List<(string Item, Action<double> Add)> _unpriced = [];

    private void AddOneTimeTask(OneTimeTask task, IEnumerable<ItemQuantity> costs, IEnumerable<ItemQuantity> rewards)
    {
        _run.OneTimeTasks.Add(task);
        foreach (var cost in costs) _unpriced.Add((cost.Item.Name, price => task.CostSeconds += price * cost.Quantity));
        foreach (var reward in rewards) _unpriced.Add((reward.Item.Name, price => task.RewardSeconds += price * reward.Quantity));
        SettlePrices();
    }

    private void SettlePrices() => _unpriced.RemoveAll(u =>
    {
        // Zero is the price of leftovers, not of anything that can be gathered.
        if (_prices[u.Item].Seconds is not (> 0 and < double.PositiveInfinity)) return false;
        u.Add(_prices[u.Item].Seconds);
        return true;
    });

    private List<Goal> GetGoals()
    {
        var goals = new List<Goal>();
        _focus = null;
        _party = null;

        foreach (var task in OpenQuests)
        {
            if (task.IsParty)
            {
                if (GetPartyGoal(task) is { } party) goals.Add(party);
                continue;
            }
            if (Game.IsCompleted(task.Name) || Game.IsInProgress(task)) continue;

            var needs = task.Requirements.ToList();
            var seconds = _heroes.Min(h => GetSeconds(task, h));
            if (!_heroes.Any(h => IsAllowed(task, h)))
            {
                if (PlanGate(task) is not { } plan) continue;
                needs.AddRange(plan.Needs);
                if (MissingCost(needs) == 0) _focus ??= plan;
            }
            var unlocks = OpensContent(task) ? 2.0 : 1.0;
            var missing = MissingCost(needs);
            goals.Add(new Goal(task, needs, Style == PlayerStyle.QuestsFirst && missing == 0 ? 0 : (missing + seconds) / unlocks));
        }

        foreach (var unlock in UnlockedCadences.SelectMany(c => c.Abilities))
        {
            if (Game.UnlockedAbilities.Contains($"{unlock.CadenceName}:{unlock.Name}") || Game.IsInProgress(unlock)) continue;
            var isUseful = unlock.Ability.Effects is { Length: > 0 } || unlock.Name.StartsWith("J-") || _content.Refinements.ByKey.Keys.Any(a => a.Name == unlock.Name);
            var seconds = _heroes.Min(h => GetSeconds(unlock, h));
            goals.Add(new Goal(unlock, unlock.Requirements, (MissingCost(unlock.Requirements) + seconds) / (isUseful ? 2.0 : 0.5)));
        }

        // Fill the stacks of the spells the party wants to junction.
        foreach (var spell in _wantedSpells)
        {
            var need = new ItemQuantity(spell, Game.Inventory.MagicCapacity);
            var cost = MissingCost([need]);
            if (cost > 0) goals.Add(new Goal(null, [need], cost / 2.0));
        }

        return [.. goals.Where(g => !double.IsInfinity(g.Score)).OrderBy(g => g.Score)];
    }

    /// <summary>What the party has and is about to receive. Goals reserve from it in order of priority.</summary>
    private sealed class Stock
    {
        private readonly PartySimulator _party;
        private readonly Dictionary<string, int> _owned;
        private readonly Dictionary<string, int> _coming = [];
        private readonly HashSet<string> _expanding = [];

        public Stock(PartySimulator party)
        {
            _party = party;
            _owned = party._store.State.Inventory.ToDictionary();
            foreach (var active in party._store.State.ActiveQuests)
            {
                var task = active.Item is TravelTask travel ? travel.PendingQuest : active.Item;
                if (task is QuestData quest) foreach (var r in party.Game.GetRewards(quest, active.Character)) AddComing(r.Item.Name, r.Quantity);
                else if (task is RefinementData refinement) AddComing(refinement.Recipe.OutputItem.Name, refinement.Recipe.OutputQuantity);
            }
        }

        public int Available(string item) => _owned.GetValueOrDefault(item) + _coming.GetValueOrDefault(item);

        private void AddComing(string item, int quantity) => _coming[item] = _coming.GetValueOrDefault(item) + quantity;

        private static int Take(Dictionary<string, int> from, string item, int quantity)
        {
            var taken = Math.Min(quantity, from.GetValueOrDefault(item));
            if (taken > 0) from[item] -= taken;
            return taken;
        }

        /// <summary>Reserves an amount and lists the jobs that produce what is missing. True when all of it is in the inventory now.</summary>
        public bool Reserve(string item, int quantity, List<Job> jobs)
        {
            quantity -= Take(_owned, item, quantity);
            if (quantity == 0) return true;
            quantity -= Take(_coming, item, quantity);
            if (quantity == 0 || _party._prices[item].Source is not { } source || !_expanding.Add(item)) return false;

            var made = source.Outputs.First(o => o.Item.Name == item).Quantity;
            var runs = (quantity + made - 1) / made;
            var possible = source.Inputs.Length == 0 ? runs : source.Inputs.Min(i => _owned.GetValueOrDefault(i.Item.Name) / i.Quantity);
            foreach (var input in source.Inputs) Reserve(input.Item.Name, input.Quantity * runs, jobs);
            if (possible > 0) jobs.Add(new Job(source.Task, Math.Min(runs, possible)));
            foreach (var output in source.Outputs) AddComing(output.Item.Name, output.Quantity * runs);
            Take(_coming, item, quantity);
            _expanding.Remove(item);
            return false;
        }
    }
}
