namespace Mythril.Data;

public static class TravelService
{
    private static readonly Dictionary<string, (string Neighbor, int Seconds)[]> _adjacency = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Village"] = [("Greenwood Forest", 10), ("Sun-drenched Plains", 10), ("Forgotten Mines", 10), ("Ancient Ruins", 10)],
        ["Greenwood Forest"] = [("Village", 10), ("Sacred Grove", 12)],
        ["Sacred Grove"] = [("Greenwood Forest", 12)],
        ["Sun-drenched Plains"] = [("Village", 10), ("Tidal Caverns", 12), ("Hidden Oasis", 15)],
        ["Tidal Caverns"] = [("Sun-drenched Plains", 12)],
        ["Hidden Oasis"] = [("Sun-drenched Plains", 15)],
        ["Forgotten Mines"] = [("Village", 10), ("Crystal Peaks", 15)],
        ["Crystal Peaks"] = [("Forgotten Mines", 15)],
        ["Ancient Ruins"] = [("Village", 10), ("Ancient Library", 12), ("Mythril Sanctum", 15)],
        ["Ancient Library"] = [("Ancient Ruins", 12)],
        ["Mythril Sanctum"] = [("Ancient Ruins", 15), ("Void Rift", 20)],
        ["Void Rift"] = [("Mythril Sanctum", 20)],
    };

    public static int GetBaseTravelSeconds(string fromLocation, string toLocation)
    {
        if (string.IsNullOrEmpty(fromLocation) || string.IsNullOrEmpty(toLocation) ||
            string.Equals(fromLocation, toLocation, StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        if (!_adjacency.ContainsKey(fromLocation) || !_adjacency.ContainsKey(toLocation))
        {
            return 10;
        }

        var dist = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { [fromLocation] = 0 };
        var queue = new PriorityQueue<string, int>();
        queue.Enqueue(fromLocation, 0);

        while (queue.TryDequeue(out var current, out var d))
        {
            if (string.Equals(current, toLocation, StringComparison.OrdinalIgnoreCase))
                return d;
            if (d > dist.GetValueOrDefault(current, int.MaxValue))
                continue;

            if (_adjacency.TryGetValue(current, out var neighbors))
            {
                foreach (var (next, weight) in neighbors)
                {
                    var nd = d + weight;
                    if (nd < dist.GetValueOrDefault(next, int.MaxValue))
                    {
                        dist[next] = nd;
                        queue.Enqueue(next, nd);
                    }
                }
            }
        }

        return 10;
    }

    public static int GetTravelSeconds(
        string fromLocation,
        string toLocation,
        string? originType,
        string? destType,
        IEnumerable<Cadence> assignedCadences,
        IReadOnlySet<string> unlockedAbilities)
    {
        var baseSeconds = GetBaseTravelSeconds(fromLocation, toLocation);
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
