namespace Mythril.Data;

/// <summary>
/// Bonuses that an ability gives only to the hero who has its cadence equipped, and those that a finished quest gives to
/// the whole party for good. A hero has both: the second time bonus shortens what the first one left.
/// </summary>
public static class TaskBonusService
{
    /// <summary>The strongest effect of this type the hero has for this kind of quest, and the ability it comes from.</summary>
    public static (int Percent, string Ability) GetBonus(GameState state, GameContent content, string hero, EffectType type, string? kind = null)
    {
        var best = (Percent: 0, Ability: "");
        foreach (var (cadenceName, owner) in state.AssignedCadences)
        {
            if (owner != hero) continue;
            var cadence = content.Cadences.All.FirstOrDefault(c => c.Name == cadenceName);
            foreach (var unlock in cadence.Abilities ?? [])
            {
                foreach (var effect in unlock.Ability.Effects ?? [])
                {
                    if (effect.Type == type && effect.Target == kind && effect.Value > best.Percent
                        && state.UnlockedAbilities.Contains($"{cadenceName}:{unlock.Name}"))
                    {
                        best = (effect.Value, unlock.Name);
                    }
                }
            }
        }
        return best;
    }

    /// <summary>What the finished quests with this effect give the whole party together, and which quests they are.</summary>
    public static (int Percent, IReadOnlyList<string> Quests) GetPartyBonus(GameState state, GameContent content, EffectType type, string? kind = null)
    {
        var quests = new List<string>();
        var percent = 0;
        foreach (var (quest, detail) in content.QuestDetails.ByKey)
        {
            if (detail.Effects is not { Length: > 0 } effects || !state.CompletedQuests.Contains(quest.Name)) continue;
            var given = effects.Where(e => e.Type == type && e.Target == kind).Sum(e => e.Value);
            if (given <= 0) continue;
            percent += given;
            quests.Add(quest.Name);
        }
        return (percent, quests);
    }

    /// <summary>What the quest gives the whole party for good, or nothing for a quest that only gives goods.</summary>
    public static IEnumerable<string> DescribePartyBonuses(QuestDetail quest) =>
        from effect in quest.Effects ?? []
        let kind = effect.Target?.ToLowerInvariant()
        let text = effect.Type switch
        {
            EffectType.QuestSpeed => $"{kind} quests take {effect.Value}% less time",
            EffectType.MaterialBonus => $"{effect.Value}% more materials from {kind} quests",
            EffectType.WorkshopSpeed => $"{effect.Value}% more workshop batches in the same time",
            EffectType.TravelReduction => $"travel takes {effect.Value}% less time",
            _ => null
        }
        where text != null
        select $"Everyone, from now on: {text}";

    public static (int Percent, IReadOnlyList<string> Quests) GetPartyTimeBonus(GameState state, GameContent content, IGameTask task) => task switch
    {
        RefinementData => GetPartyBonus(state, content, EffectType.WorkshopSpeed),
        QuestData { Kind: { } kind } => GetPartyBonus(state, content, EffectType.QuestSpeed, kind),
        _ => (0, [])
    };

    public static (int Percent, IReadOnlyList<string> Quests) GetPartyMaterialBonus(GameState state, GameContent content, IGameTask task) =>
        task is QuestData { Kind: { } kind } quest && quest.Rewards.Any(r => IsRaised(quest.Type, r))
            ? GetPartyBonus(state, content, EffectType.MaterialBonus, kind) : (0, []);

    public static (int Percent, string Ability) GetTimeBonus(GameState state, GameContent content, string hero, IGameTask task) => task switch
    {
        RefinementData => GetBonus(state, content, hero, EffectType.WorkshopSpeed),
        QuestData { Kind: { } kind } => GetBonus(state, content, hero, EffectType.QuestSpeed, kind),
        _ => default
    };

    public static (int Percent, string Ability) GetMaterialBonus(GameState state, GameContent content, string hero, IGameTask task) =>
        task is QuestData { Kind: { } kind } quest && quest.Rewards.Any(r => IsRaised(quest.Type, r))
            ? GetBonus(state, content, hero, EffectType.MaterialBonus, kind) : default;

    public static int Shorten(IGameTask task, int seconds, int percent) => task is RefinementData
        ? (int)Math.Ceiling(seconds * 100.0 / (100 + percent))
        : LocationAuraService.GetBoostedDuration(seconds, percent);

    // One-time rewards and money stay what they are.
    private static bool IsRaised(QuestType type, ItemQuantity reward) => type == QuestType.Recurring && reward.Item.ItemType == ItemType.Material;

    /// <summary>What a run pays with these two bonuses, which add up.</summary>
    public static ItemQuantity[] RaiseRewards(QuestType type, ItemQuantity[] rewards, int dropPercent, int materialPercent) =>
        [.. rewards.Select(r => r with
        {
            Quantity = LocationAuraService.GetBoostedRewardQuantity(r.Quantity, dropPercent + (IsRaised(type, r) ? materialPercent : 0))
        })];

    /// <summary>What the quest pays this hero once they are at its location.</summary>
    public static ItemQuantity[] GetRewards(GameState state, GameContent content, string hero, QuestData quest, string location)
    {
        var drops = Math.Max(
            LocationAuraService.GetAuraBonus(state, content, location, LocationAuraService.DropBonusTarget),
            LocationAuraService.GetPersonalAuraBonus(state, content, hero, LocationAuraService.DropBonusTarget));
        return RaiseRewards(quest.Type, quest.Rewards ?? [], drops, GetMaterialBonus(state, content, hero, quest).Percent + GetPartyMaterialBonus(state, content, quest).Percent);
    }
}
