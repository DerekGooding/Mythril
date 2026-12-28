namespace Mythril.Data;

/// <summary>One thing that a pinned quest or ability needs.</summary>
/// <param name="Name">An item or a stat.</param>
/// <param name="Hero">Who comes closest to the stat, or null for an item.</param>
public sealed record GoalNeed(string Name, int Have, int Required, Character? Hero = null)
{
    public bool IsMet => Have >= Required;
}

/// <param name="IsUnderWay">Whether somebody is on it already. Its items are spent by then, so there is nothing left to need.</param>
public sealed record PinnedGoal(string Id, IGameTask Task, IReadOnlyList<GoalNeed> Needs, bool IsUnderWay)
{
    public bool IsReady => !IsUnderWay && Needs.All(n => n.IsMet);
}

/// <summary>The quests and abilities that the player pinned to see what they still need.</summary>
public partial class ResourceManager
{
    public const int MostPinnedGoals = 3;

    /// <summary>The name of a quest or ability in the list of pins. It starts like that of seen content, so that it follows the same renames.</summary>
    public static string GoalIdOf(IGameTask task) => task is CadenceUnlock unlock ? $"ability:{unlock.CadenceName}:{unlock.Name}" : $"quest:{task.Name}";

    public bool IsGoalPinned(IGameTask task) => _gameStore.State.PinnedGoals.Contains(GoalIdOf(task));

    /// <summary>Pins it or takes the pin away. Returns false when there are as many pins as fit.</summary>
    public bool ToggleGoalPin(IGameTask task)
    {
        if (!IsGoalPinned(task) && GetPinnedGoals().Count >= MostPinnedGoals) return false;
        _gameStore.Dispatch(new ToggleGoalPinAction(GoalIdOf(task)));
        return true;
    }

    /// <summary>What a pin would list, which is nothing for what anybody can do at any time.</summary>
    public IReadOnlyList<GoalNeed> GetNeeds(IGameTask task)
    {
        var items = task switch
        {
            QuestData quest => quest.Requirements ?? [],
            CadenceUnlock unlock => unlock.Requirements ?? [],
            _ => [],
        };
        return [.. items.Select(i => new GoalNeed(i.Item.Name, Inventory.GetQuantity(i.Item), i.Quantity)), .. task is QuestData q ? GetStatGoals(q) : []];
    }

    /// <summary>The pins in the order in which they were made, without those that no longer mean anything.</summary>
    public IReadOnlyList<PinnedGoal> GetPinnedGoals() =>
        [.. _gameStore.State.PinnedGoals.Select(FindGoal).OfType<IGameTask>().Select(t => new PinnedGoal(GoalIdOf(t), t, GetNeeds(t), IsPaid(t)))];

    private bool IsPaid(IGameTask task) => IsInProgress(task) && !(task is QuestData quest && IsGathering(quest));

    // One hero has to have every stat of a quest for one, so these are the stats of the hero who comes closest.
    private IEnumerable<GoalNeed> GetStatGoals(QuestData quest)
    {
        if (quest.IsParty) return GetPartyRoles(quest).Select(r => new GoalNeed(r.Stat, r.Value, r.Required, r.Hero));
        if (quest.RequiredStats is not { Count: > 0 } stats) return [];
        return Characters
            .Select(hero => stats.Select(s => new GoalNeed(s.Key, JunctionManager.GetStatValue(hero, s.Key), GetEffectiveRequiredStat(quest, hero, s.Value), hero)).ToList())
            .OrderBy(needs => needs.Sum(n => Math.Max(0, n.Required - n.Have)))
            .First();
    }

    private IGameTask? FindGoal(string id)
    {
        switch (id.Split(':', 3))
        {
            case ["quest", ..]:
                var name = id["quest:".Length..];
                var quest = _content.Quests.All.FirstOrDefault(q => q.Name == name);
                if (quest.Name is null) return null;
                var data = new QuestData(quest, GetQuestDetails(quest));
                return data.Type is QuestType.Single or QuestType.Unlock && IsCompleted(name) ? null : data;

            case ["ability", var cadence, var ability] when !UnlockedAbilities.Contains($"{cadence}:{ability}"):
                var unlock = _content.Cadences.All.SelectMany(c => c.Abilities).FirstOrDefault(u => u.CadenceName == cadence && u.Name == ability);
                return unlock.CadenceName is null ? null : unlock;

            default:
                return null;
        }
    }
}
