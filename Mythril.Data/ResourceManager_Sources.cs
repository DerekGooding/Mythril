namespace Mythril.Data;

/// <summary>A quest or a recipe that gives an item.</summary>
/// <param name="Quantity">How much one run gives, without anybody's bonus.</param>
/// <param name="Place">Where the quest is, or the cadences with the recipe.</param>
/// <param name="IsKnown">False for a recipe whose ability still has to be researched.</param>
public sealed record ItemSource(IGameTask Task, int Quantity, string Place, bool IsKnown = true);

/// <summary>What there is to do, and where to get what it needs.</summary>
public partial class ResourceManager
{
    /// <summary>What gives an item, as far as the player has got: quests that are open now and recipes of cadences they have. A recipe that still is a secret isn't given away.</summary>
    public IReadOnlyList<ItemSource> GetSources(string item)
    {
        var quests =
            from location in UsableLocations
            from quest in location.Quests
            let data = new QuestData(quest, GetQuestDetails(quest))
            let gives = data.Rewards.Where(r => r.Item.Name == item).Sum(r => r.Quantity)
            where gives > 0
            select new ItemSource(data, gives, location.Name);
        var recipes =
            from entry in _refinements.ByKey
            from recipe in entry.Value.Recipes
            where recipe.Value.OutputItem.Name == item
            let teachers = UnlockedCadences.Where(c => c.Abilities.Any(a => a.Ability.Name == entry.Key.Name && !IsUnknown(a))).Select(c => c.Name).ToList()
            where teachers.Count > 0
            let known = teachers.Where(c => UnlockedAbilities.Contains($"{c}:{entry.Key.Name}")).ToList()
            select new ItemSource(new RefinementData(entry.Key, recipe.Key, recipe.Value, entry.Value.PrimaryStat), recipe.Value.OutputQuantity,
                string.Join(" or ", known.Count > 0 ? known : teachers), known.Count > 0);
        // What can be done again and again helps the most.
        return [.. quests.Concat(recipes).OrderByDescending(s => s.IsKnown).ThenBy(s => s.Task is QuestData { Type: QuestType.Single or QuestType.Unlock })];
    }

    /// <summary>Every open quest that is done once, with its place. Those that can start now come first, and those under way last.</summary>
    public IReadOnlyList<(PinnedGoal Goal, string Place)> GetOpenGoals() =>
    [
        .. UsableLocations
            .SelectMany(l => l.Quests.Select(q => (Quest: new QuestData(q, GetQuestDetails(q)), Place: l.Name)))
            .Where(q => q.Quest.Type is QuestType.Single or QuestType.Unlock)
            .Select(q => (Goal: new PinnedGoal(GoalIdOf(q.Quest), q.Quest, GetNeeds(q.Quest), IsPaid(q.Quest)), q.Place))
            .OrderBy(g => g.Goal.IsUnderWay).ThenBy(g => g.Goal.Needs.Count(n => !n.IsMet)),
    ];
}
