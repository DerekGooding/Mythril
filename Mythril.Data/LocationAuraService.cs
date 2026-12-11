namespace Mythril.Data;

public static class LocationAuraService
{
    public const string DropBonusTarget = "DropBonus";
    public const string StatGateReductionTarget = "StatGateReduction";
    public const string QuestSpeedTarget = "QuestSpeed";

    public static string GetDefaultLocation(GameContent content) =>
        content.Locations.All.Length > 0 ? content.Locations.All[0].Name : "Village";

    public static string GetCharacterLocation(GameState state, GameContent content, string characterName) =>
        state.CharacterLocations.TryGetValue(characterName, out var loc) && !string.IsNullOrEmpty(loc)
            ? loc
            : GetDefaultLocation(content);

    public static IReadOnlyList<ActiveLocationAura> GetActiveAurasAtLocation(
        GameState state, GameContent content, string locationName)
    {
        if (string.IsNullOrEmpty(locationName)) return [];

        var result = new List<ActiveLocationAura>();
        foreach (var (cadenceName, charName) in state.AssignedCadences)
        {
            if (string.IsNullOrEmpty(charName)) continue;
            var charLoc = GetCharacterLocation(state, content, charName);
            if (!string.Equals(charLoc, locationName, StringComparison.OrdinalIgnoreCase)) continue;

            var cadence = content.Cadences.All.FirstOrDefault(c => c.Name == cadenceName);
            if (cadence.Name == null || cadence.Abilities == null) continue;

            foreach (var unlock in cadence.Abilities)
            {
                if (!state.UnlockedAbilities.Contains($"{cadence.Name}:{unlock.Ability.Name}")) continue;
                if (unlock.Ability.Effects == null) continue;

                foreach (var effect in unlock.Ability.Effects)
                {
                    if (effect.Type != EffectType.LocationAura || string.IsNullOrEmpty(effect.Target)) continue;
                    result.Add(new ActiveLocationAura(unlock.Ability.Name, cadence.Name, charName, effect.Target, effect.Value));
                }
            }
        }
        return result;
    }

    public static int GetAuraBonus(GameState state, GameContent content, string locationName, string target)
    {
        var max = 0;
        foreach (var aura in GetActiveAurasAtLocation(state, content, locationName))
        {
            if (string.Equals(aura.Target, target, StringComparison.OrdinalIgnoreCase))
            {
                max = Math.Max(max, aura.Value);
            }
        }
        return max;
    }

    public static int GetPersonalAuraBonus(GameState state, GameContent content, string characterName, string target)
    {
        var max = 0;
        foreach (var (cadenceName, assignedChar) in state.AssignedCadences)
        {
            if (!string.Equals(assignedChar, characterName, StringComparison.OrdinalIgnoreCase)) continue;
            var cadence = content.Cadences.All.FirstOrDefault(c => c.Name == cadenceName);
            if (cadence.Name == null || cadence.Abilities == null) continue;

            foreach (var unlock in cadence.Abilities)
            {
                if (!state.UnlockedAbilities.Contains($"{cadence.Name}:{unlock.Ability.Name}")) continue;
                if (unlock.Ability.Effects == null) continue;

                foreach (var effect in unlock.Ability.Effects)
                {
                    if (effect.Type == EffectType.LocationAura &&
                        string.Equals(effect.Target, target, StringComparison.OrdinalIgnoreCase))
                    {
                        max = Math.Max(max, effect.Value);
                    }
                }
            }
        }
        return max;
    }

    public static int GetEffectiveRequiredStat(int baseRequired, int reductionPercent)
    {
        if (reductionPercent <= 0 || baseRequired <= 1) return baseRequired;
        var clamped = Math.Clamp(reductionPercent, 0, 90);
        return Math.Max(1, (int)Math.Floor(baseRequired * (1.0 - clamped / 100.0)));
    }

    public static int GetBoostedRewardQuantity(int baseQty, int dropBonusPercent)
    {
        if (dropBonusPercent <= 0 || baseQty <= 0) return baseQty;
        return baseQty + (int)Math.Ceiling(baseQty * (dropBonusPercent / 100.0));
    }

    public static int GetBoostedDuration(int baseDuration, int speedBonusPercent)
    {
        if (speedBonusPercent <= 0 || baseDuration <= 1) return baseDuration;
        var clamped = Math.Clamp(speedBonusPercent, 0, 90);
        return Math.Max(1, (int)Math.Ceiling(baseDuration * (1.0 - clamped / 100.0)));
    }
}
