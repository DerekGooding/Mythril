namespace Mythril.Data;

/// <summary>A road between two locations, which takes the same time both ways.</summary>
public readonly record struct TravelRoute(string From, string To, int Seconds);

public class TravelRoutes : IContent<TravelRoute>
{
    /// <summary>The time between two locations that no road connects.</summary>
    public const int UnmappedSeconds = 10;

    private Dictionary<string, List<(string Neighbor, int Seconds)>> _neighbors = [];

    public TravelRoute[] All { get; private set; } = [];

    public void Load(IEnumerable<TravelRoute> data)
    {
        All = [.. data];
        _neighbors = All
            .SelectMany(r => new[] { r, new TravelRoute(r.To, r.From, r.Seconds) })
            .GroupBy(r => r.From, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Select(r => (r.To, r.Seconds)).ToList(), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>How long the shortest way takes, without any abilities.</summary>
    public int GetSeconds(string from, string to)
    {
        if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || string.Equals(from, to, StringComparison.OrdinalIgnoreCase)) return 0;

        var best = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { [from] = 0 };
        var queue = new PriorityQueue<string, int>();
        queue.Enqueue(from, 0);
        while (queue.TryDequeue(out var current, out var seconds))
        {
            if (string.Equals(current, to, StringComparison.OrdinalIgnoreCase)) return seconds;
            if (seconds > best[current]) continue;

            foreach (var (next, way) in _neighbors.GetValueOrDefault(current, []))
            {
                if (seconds + way >= best.GetValueOrDefault(next, int.MaxValue)) continue;
                best[next] = seconds + way;
                queue.Enqueue(next, seconds + way);
            }
        }
        return UnmappedSeconds;
    }
}
