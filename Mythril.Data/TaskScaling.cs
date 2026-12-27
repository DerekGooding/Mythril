namespace Mythril.Data;

/// <summary>How a character's stat changes the time a task takes. The game and the simulator both use this.</summary>
public static class TaskScaling
{
    public const int BaseStat = 10;

    /// <summary>Whole seconds a task takes a character with this value in the task's primary stat.</summary>
    public static int GetDurationSeconds(int baseSeconds, int statValue) =>
        Math.Max(1, (int)(baseSeconds * GetMultiplier(statValue)));

    public static double GetMultiplier(int statValue) => Math.Pow(0.75, (statValue - BaseStat) / 10.0);
}
