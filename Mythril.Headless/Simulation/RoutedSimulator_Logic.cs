using Mythril.Data;

namespace Mythril.Headless.Simulation;

public partial class RoutedSimulator
{
    private bool AttemptStep(SimulationState state, int steps)
    {
        var available = GetAvailableQuests(state);

        // Priority 0: End Game if available and affordable
        var endQuest = available.FirstOrDefault(q => q.Quest.Name == EndQuest);
        if (endQuest.Quest.Name != null && CanAffordEventually(state, endQuest.Detail.Requirements))
        {
            ExecuteQuest(state, endQuest.Quest, endQuest.Detail, steps); return true;
        }

        // Priority 1: Unlocked Abilities (they cost resources but enable progression)
        foreach (var cadName in state.UnlockedCadences)
        {
            var cadence = cadences.All.FirstOrDefault(c => c.Name == cadName);
            if (cadence.Name == null || cadence.Abilities == null) continue;
            foreach (var unlock in cadence.Abilities)
            {
                var key = $"{cadName}:{unlock.Ability.Name}";
                if (state.UnlockedAbilities.Contains(key)) continue;
                if (unlock.Requirements != null && CanAffordEventually(state, unlock.Requirements))
                {
                    ExecuteAbilityUnlock(state, unlock, steps); return true;
                }
            }
        }

        // Priority 2: Targetable Quests (Single first, then Recurring)
        var targetable = available.Where(q => !state.CompletedQuests.Contains(q.Quest.Name)).OrderByDescending(q => q.Detail.Type != QuestType.Recurring ? 1 : 0).ThenBy(q => q.Detail.DurationSeconds).ToList();

        foreach (var target in targetable)
        {
            if (CanAffordEventually(state, target.Detail.Requirements))
            {
                ExecuteQuest(state, target.Quest, target.Detail, steps); return true;
            }
        }

        // Priority 3: Prerequisites for uncompleted single quests
        var uncompletedSingles = locations.All.SelectMany(l => l.Quests ?? []).Where(q => (questDetails[q].Type != QuestType.Recurring) && !state.CompletedQuests.Contains(q.Name)).ToList();
        foreach (var q in uncompletedSingles)
        {
            var prereqs = questUnlocks[q]; if (prereqs == null) continue;
            foreach (var pre in prereqs)
            {
                if (!state.CompletedQuests.Contains(pre.Name))
                {
                    var match = available.FirstOrDefault(x => x.Quest.Name == pre.Name);
                    if (match.Quest.Name != null && CanAffordEventually(state, match.Detail.Requirements))
                    {
                        ExecuteQuest(state, match.Quest, match.Detail, steps); return true;
                    }
                }
            }
        }

        return false;
    }

    private void ExecuteAbilityUnlock(SimulationState state, CadenceUnlock unlock, int steps)
    {
        if (unlock.Requirements != null)
        {
            foreach (var req in unlock.Requirements) FarmResource(state, req.Item, req.Quantity, steps);
            foreach (var req in unlock.Requirements) SubtractFromInventory(state, req.Item.Name, req.Quantity);
        }
        state.CurrentTime += Math.Max(0.5, 30.0 * Math.Pow(0.75, (state.CurrentStats.GetValueOrDefault(unlock.PrimaryStat ?? "Magic", 10) - 10) / 10.0));
        state.UnlockedAbilities.Add($"{unlock.CadenceName}:{unlock.Ability.Name}");
        Console.WriteLine($"[DEBUG] Unlocked Ability: {unlock.CadenceName}:{unlock.Ability.Name} at {state.CurrentTime / 60.0:F1}m");
        UpdateStats(state, steps);
    }

    private void SubtractFromInventory(SimulationState state, string itemName, long quantity)
    {
        if (state.Inventory.TryGetValue(itemName, out var current))
            state.Inventory[itemName] = current - quantity;
        else
            state.Inventory[itemName] = -quantity;
    }

    private long GetFromInventory(SimulationState state, string itemName) => state.Inventory.TryGetValue(itemName, out var current) ? current : 0;

    private bool CanAffordEventually(SimulationState state, ItemQuantity[] requirements)
    {
        if (requirements == null) return true;
        foreach (var req in requirements)
        {
            if (req.Item.Name == null) continue;
            if (GetFromInventory(state, req.Item.Name) >= req.Quantity) continue;
            var source = GetBestSource(state, req.Item);
            if (source.Quest?.Name == null && source.Ability?.Name == null) return false;
        }
        return true;
    }

    private List<(Quest Quest, QuestDetail Detail)> GetAvailableQuests(SimulationState state)
    {
        var available = new List<(Quest, QuestDetail)>();
        foreach (var loc in locations.All)
        {
            if (!string.IsNullOrEmpty(loc.RequiredQuest) && !state.CompletedQuests.Contains(loc.RequiredQuest)) continue;
            if (loc.Quests == null) continue;
            foreach (var q in loc.Quests)
            {
                if (questUnlocks[q]?.Any(req => !state.CompletedQuests.Contains(req.Name)) ?? false) continue;
                var det = questDetails[q];
                if (det.RequiredStats?.All(rs => state.CurrentStats.GetValueOrDefault(rs.Key, 0) >= rs.Value) ?? true) available.Add((q, det));
            }
        }

        // HEURISTIC: Prioritize quests that provide items needed for other available (but currently unaffordable) quests
        var neededItems = available.Where(q => !state.CompletedQuests.Contains(q.Item1.Name))
            .SelectMany(q => q.Item2.Requirements ?? [])
            .Where(req => GetFromInventory(state, req.Item.Name) < req.Quantity)
            .Select(req => req.Item.Name)
            .Distinct().ToHashSet();

        return [.. available.OrderByDescending(q => q.Item1.Name == EndQuest ? 1000 : 0)
                        .ThenByDescending(q => q.Item2.Rewards?.Any(r => neededItems.Contains(r.Item.Name)) ?? false ? 100 : 0)
                        .ThenBy(q => q.Item2.DurationSeconds)];
    }

    private void ExecuteQuest(SimulationState state, Quest q, QuestDetail detail, int steps)
    {
        if (detail.Requirements != null)
        {
            foreach (var req in detail.Requirements) FarmResource(state, req.Item, req.Quantity, steps);
            foreach (var req in detail.Requirements) SubtractFromInventory(state, req.Item.Name, req.Quantity);
        }
        var questLoc = locations.All.FirstOrDefault(l => l.Quests != null && l.Quests.Any(x => x.Name == q.Name));
        if (questLoc.Name != null && !string.Equals(state.CurrentLocation, questLoc.Name, StringComparison.OrdinalIgnoreCase))
        {
            var originLoc = locations.All.FirstOrDefault(l => string.Equals(l.Name, state.CurrentLocation, StringComparison.OrdinalIgnoreCase));
            var unlockedCadences = cadences.All.Where(c => state.UnlockedCadences.Contains(c.Name));
            state.CurrentTime += TravelService.GetTravelSeconds(
                state.CurrentLocation, questLoc.Name, originLoc.Type, questLoc.Type, unlockedCadences, state.UnlockedAbilities);
            state.CurrentLocation = questLoc.Name;
        }
        state.CurrentTime += Math.Max(0.5, detail.DurationSeconds * Math.Pow(0.75, (state.CurrentStats.GetValueOrDefault(detail.PrimaryStat ?? "Vitality", 10) - 10) / 10.0));
        state.CompletedQuests.Add(q.Name);
        if (detail.Rewards != null) foreach (var rew in detail.Rewards) state.Inventory[rew.Item.Name] = GetFromInventory(state, rew.Item.Name) + rew.Quantity;
        var cads = questToCadenceUnlocks[q];
        if (cads != null) foreach (var cad in cads) state.UnlockedCadences.Add(cad.Name);
        UpdateStats(state, steps);
    }

    private bool FarmResource(SimulationState state, Item item, long quantityNeeded, int steps)
    {
        if (_farmingStack.Contains(item.Name)) return false;
        _farmingStack.Add(item.Name);
        try
        {
            var current = GetFromInventory(state, item.Name);
            if (current >= quantityNeeded) return true;
            var source = GetBestSource(state, item);
            var sq = source.Quest; var sd = source.Detail;
            if (sq?.Name != null && sd?.DurationSeconds > 0)
            {
                var rewards = ((QuestDetail)sd).Rewards;
                if (rewards != null)
                {
                    var reward = rewards.First(r => r.Item == item);
                    var runs = (int)Math.Min(1000, Math.Ceiling((double)(quantityNeeded - current) / reward.Quantity));
                    for (var i = 0; i < runs; i++) ExecuteQuest(state, (Quest)sq, (QuestDetail)sd, steps);
                    return GetFromInventory(state, item.Name) >= quantityNeeded;
                }
            }
            else if (source.Ability?.Name != null && source.Recipes != null)
            {
                var recipe = source.Recipes.First(x => x.Value.OutputItem == item);
                var runs = (int)Math.Min(1000, Math.Ceiling((double)(quantityNeeded - current) / recipe.Value.OutputQuantity));
                for (var i = 0; i < runs; i++) ExecuteRefinement(state, (CadenceAbility)source.Ability, (string)source.PrimaryStat!, recipe.Key, recipe.Value, steps);
                return GetFromInventory(state, item.Name) >= quantityNeeded;
            }
            return false;
        }
        finally { _farmingStack.Remove(item.Name); }
    }
}