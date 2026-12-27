namespace Mythril.Data;

public record QuestProgress(IGameTask Item, string Description, int DurationSeconds, Character Character, int SlotIndex = 0)
{
    public string Name => Item.Name;
    public string PrimaryStat => Item.PrimaryStat;

    public DateTime StartTime { get; set; } = DateTime.Now;
    public double SecondsElapsed { get; set; } = 0;

    public double Progress => DurationSeconds > 0 ? Math.Clamp(SecondsElapsed / DurationSeconds, 0, 1) : 1;
    public bool IsCompleted => SecondsElapsed >= DurationSeconds;

    /// <summary>
    /// True when both describe the same run of a task, whatever its progress. The slot tells apart tasks that a
    /// character started in the same clock tick, and the start time tells apart successive tasks in one slot.
    /// </summary>
    public bool IsSameTask(QuestProgress other) =>
        StartTime == other.StartTime && SlotIndex == other.SlotIndex && Character.Name == other.Character.Name;
}
