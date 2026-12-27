namespace Mythril.Data;

/// <summary>How a character's stat changes the time a task takes. The game and the simulator both use this.</summary>
public static class TaskScaling
{
    public const int BaseStat = 10;

    /// <summary>This many points add another 100% of normal speed: twice as fast at 45, three times at 80, eight times at 255.</summary>
    public const int PointsPerSpeedStep = 35;

    /// <summary>Stats at which research and workshop tasks get faster, and the percentage of their time that remains.</summary>
    public static readonly (int Stat, int PercentOfTime)[] WorkshopSteps = [(210, 25), (140, 40), (75, 60), (30, 80), (0, 100)];

    /// <summary>Whole seconds the task takes a character with this value in the task's primary stat.</summary>
    public static int GetDurationSeconds(IGameTask task, int statValue) => task is RefinementData or CadenceUnlock
        ? GetWorkshopSeconds(task.BaseDurationSeconds, statValue)
        : GetQuestSeconds(task.BaseDurationSeconds, statValue);

    public static int GetQuestSeconds(int baseSeconds, int statValue) =>
        Math.Max(1, (int)((long)baseSeconds * PointsPerSpeedStep / (statValue - BaseStat + PointsPerSpeedStep)));

    public static int GetWorkshopSeconds(int baseSeconds, int statValue) =>
        Math.Max(1, baseSeconds * WorkshopSteps.First(s => statValue >= s.Stat).PercentOfTime / 100);
}
