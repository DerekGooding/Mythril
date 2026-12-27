using System.Text.Json;

namespace Mythril.Tests;

/// <summary>What the simulated party achieved when the pacing was last changed on purpose.</summary>
internal sealed record PacingBaseline(double EndQuestMinutes, double EndQuestMinutesWithPauses, double LongestWaitMinutes, double OneTimePercent, int Quests)
{
    public const double Tolerance = 0.15;

    private static readonly string _path = Path.Combine(RepoPaths.Root, "Mythril.Tests", "pacing_baseline.json");

    public static string HowToUpdate => $"Completion time moved by more than {Tolerance:P0}. If this is intended, update {_path}.";

    public static PacingBaseline Read() => JsonSerializer.Deserialize<PacingBaseline>(File.ReadAllText(_path))!;
}
