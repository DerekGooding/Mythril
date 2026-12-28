namespace Mythril.Data;

/// <summary>
/// How often a surge quest can be done now.
/// </summary>
/// <param name="SecondsToNext">Until the next charge is back, or 0 when all of them are there.</param>
public readonly record struct SurgeCharges(int Charges, double SecondsToNext);

/// <summary>
/// Surge quests pay more than other work, but each run takes a charge, and charges come back slowly. The state keeps one
/// number for each quest: the seconds until all its charges are back.
/// </summary>
public static class SurgeQuests
{
    public const int MaxCharges = 3;
    public const int RechargeSeconds = 600;

    public static SurgeCharges Get(GameState state, string questName)
    {
        var missing = state.SurgeRecharge.GetValueOrDefault(questName);
        var spent = (int)Math.Ceiling(missing / RechargeSeconds);
        return new(MaxCharges - spent, spent == 0 ? 0 : missing - ((spent - 1) * RechargeSeconds));
    }

    /// <summary>Takes a charge, or gives one back when <paramref name="charges"/> is negative.</summary>
    internal static GameState Spend(GameState state, string questName, int charges)
    {
        var missing = state.SurgeRecharge.GetValueOrDefault(questName) + (charges * RechargeSeconds);
        return state with { SurgeRecharge = missing > 0 ? state.SurgeRecharge.SetItem(questName, missing) : state.SurgeRecharge.Remove(questName) };
    }

    /// <summary>Lets time pass, whether the game was open or closed.</summary>
    internal static GameState Recharge(GameState state, double seconds)
    {
        if (state.SurgeRecharge.IsEmpty) return state;
        return state with
        {
            SurgeRecharge = state.SurgeRecharge.RemoveRange(state.SurgeRecharge.Where(s => s.Value <= seconds).Select(s => s.Key))
                .SetItems(state.SurgeRecharge.Where(s => s.Value > seconds).Select(s => KeyValuePair.Create(s.Key, s.Value - seconds)))
        };
    }
}
