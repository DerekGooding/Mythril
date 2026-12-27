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
        IReadOnlySet<string> unlockedAbilities)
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
        if (maxReduction <= 0) return baseSeconds;
        return Math.Max(1, (int)Math.Ceiling(baseSeconds * (1.0 - maxReduction / 100.0)));
    }
}
