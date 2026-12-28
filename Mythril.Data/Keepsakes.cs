namespace Mythril.Data;

/// <summary>
/// Things that only one-time quests give, such as the Sovereign Core. A player who has lost one, or finished its quest
/// before the quest gave it, could never pay for the quests that still need it.
/// </summary>
public static class Keepsakes
{
    /// <summary>Gives back what finished quests have given and unfinished ones still need.</summary>
    public static GameState Restore(GameState state, GameContent content)
    {
        var details = content.QuestDetails.ByKey;
        var repeatable = details.Values.Where(d => !IsOneTime(d)).SelectMany(d => d.Rewards).Select(r => r.Item.Name)
            .Concat(content.Refinements.ByKey.Values.SelectMany(r => r.Recipes.Values).Select(r => r.OutputItem.Name))
            .ToHashSet();
        // A party pays when it starts, anybody else on departure.
        var paid = state.ActiveQuests.Where(q => !q.IsGathering)
            .Select(q => q.Item switch { QuestData quest => quest.Name, TravelTask travel => travel.PendingQuest?.Name, _ => null })
            .OfType<string>().Concat(state.CompletedQuests).ToHashSet();

        int Sum(IEnumerable<ItemQuantity[]> stacks, string item) => stacks.SelectMany(s => s).Where(q => q.Item.Name == item).Sum(q => q.Quantity);

        var oneTime = details.Where(d => IsOneTime(d.Value)).ToList();
        var inventory = state.Inventory;
        foreach (var item in oneTime.SelectMany(d => d.Value.Requirements).Select(r => r.Item.Name).Distinct().Where(i => !repeatable.Contains(i)))
        {
            var given = Sum(oneTime.Where(d => state.CompletedQuests.Contains(d.Key.Name)).Select(d => d.Value.Rewards), item);
            var spent = Sum(oneTime.Where(d => paid.Contains(d.Key.Name)).Select(d => d.Value.Requirements), item);
            var needed = Sum(oneTime.Where(d => !paid.Contains(d.Key.Name)).Select(d => d.Value.Requirements), item);
            var due = Math.Min(needed, given - spent);
            if (inventory.GetValueOrDefault(item) < due) inventory = inventory.SetItem(item, due);
        }
        return state with { Inventory = inventory };
    }

    private static bool IsOneTime(QuestDetail detail) => detail.Type is not (QuestType.Recurring or QuestType.Surge);
}
