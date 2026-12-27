namespace Mythril.Data;

public static class TravelService
{
    public static int GetTravelSeconds(
        TravelRoutes routes,
        string fromLocation,
        string toLocation,
        string? originType,
        string? destType,
        IEnumerable<Cadence> assignedCadences,
        IReadOnlySet<string> unlockedAbilities,
        int partyReduction = 0)
    {
        var baseSeconds = routes.GetSeconds(fromLocation, toLocation);
        if (baseSeconds <= 0) return 0;

        var maxReduction = 0;
        foreach (var cadence in assignedCadences)
        {
            foreach (var unlock in cadence.Abilities)
            {
                if (!unlockedAbilities.Contains($"{cadence.Name}:{unlock.Ability.Name}")) continue;
                if (unlock.Ability.Effects == null) continue;

                foreach (var effect in unlock.Ability.Effects)
                {
                    if (effect.Type != EffectType.TravelReduction) continue;
                    var applies = string.IsNullOrEmpty(effect.Target) ||
                        string.Equals(effect.Target, destType, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(effect.Target, originType, StringComparison.OrdinalIgnoreCase);
                    if (applies)
                    {
                        maxReduction = Math.Max(maxReduction, effect.Value);
                    }
                }
            }
        }

        if (maxReduction >= 100) return 0;
        // What the whole party has shortens the way that is left.
        return Shorten(Shorten(baseSeconds, maxReduction), partyReduction);

        static int Shorten(int seconds, int percent) => percent <= 0 ? seconds : Math.Max(1, (int)Math.Ceiling(seconds * (1.0 - percent / 100.0)));
    }
}
