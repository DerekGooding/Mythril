using System.Collections.Immutable;

namespace Mythril.Data;

public partial class ResourceManager
{
    public List<string> GetForwardUnlocks(Quest quest)
    {
        var unlocks = new List<string>();

        // 1. Check if any other quest requires this quest
        if (_questUnlocks.ByKey.Any(kvp => kvp.Value.Any(req => req.Name == quest.Name)))
        {
            unlocks.Add("unlock new quest");
        }

        // 2. Check if this quest unlocks any cadences
        if (_questToCadenceUnlocks.ByKey.TryGetValue(quest, out var cadences) && cadences.Length > 0)
        {
            unlocks.Add("unlock new cadence");
        }

        // 3. Check if this quest brings the first quest to any locations. They can become usable before there is something to do.
        var before = _gameStore.State.CompletedQuests;
        var after = before.Add(quest.Name);
        if (_locations.All.Any(l => HasQuestAfter(l, after) && !HasQuestAfter(l, before)))
        {
            unlocks.Add("unlock new location");
        }

        return [.. unlocks.Distinct()];
    }

    /// <summary>
    /// Whether there is or was something to do there. A location can become usable before any of its quests do, and it stays
    /// open when all of them are done.
    /// </summary>
    public bool IsOpen(LocationData location) => location.Quests.Any() || location.AllQuests.Any(q => IsCompleted(q.Name));

    private bool HasQuestAfter(Location location, ImmutableHashSet<string> completed) =>
        (string.IsNullOrEmpty(location.RequiredQuest) || completed.Contains(location.RequiredQuest))
        && location.Quests.Any(q => _questUnlocks[q].All(required => completed.Contains(required.Name)) && IsOpenedByAbility(_questDetails[q]));
}