namespace Mythril.Data;

/// <summary>Bonuses that an ability gives only to the hero who has its cadence equipped.</summary>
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
        return RaiseRewards(quest.Type, quest.Rewards ?? [], drops, GetMaterialBonus(state, content, hero, quest).Percent);
    }
}
