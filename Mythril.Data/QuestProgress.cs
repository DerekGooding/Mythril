namespace Mythril.Data;

public record QuestProgress(IGameTask Item, string Description, int DurationSeconds, Character Character, int SlotIndex = 0)
{
    public string Name => Item.Name;
    public string PrimaryStat => Item.PrimaryStat;

    public DateTime StartTime { get; set; } = DateTime.Now;
    public double SecondsElapsed { get; set; } = 0;

    /// <summary>Started by itself after the last run. Only the display uses this: a repeat costs no extra time.</summary>
    public bool IsRepeat { get; init; }

    public double Progress => DurationSeconds > 0 ? Math.Clamp(SecondsElapsed / DurationSeconds, 0, 1) : 1;
    public int SecondsLeft => (int)Math.Ceiling(Math.Max(0, DurationSeconds - SecondsElapsed));

    /// <summary>
    /// This quest or another task was paid with spells the hero had equipped, so losing their stats doesn't end this run.
    /// </summary>
    public bool KeepsRequirement { get; init; }

    /// <summary>The hero is on the way to a party quest or waits there for the others. Nothing has been paid yet.</summary>
    public bool IsGathering { get; init; }

    /// <summary>The hero is at a party quest that hasn't started, so no time passes.</summary>
    public bool IsWaiting => IsGathering && Item is QuestData;

    /// <summary>The party quest the hero is at or on the way to.</summary>
    public QuestData? PartyQuest => (Item is TravelTask travel ? travel.PendingQuest : Item as QuestData) is { IsParty: true } quest ? quest : null;

    /// <summary>True while the card shows that the next run is being prepared. The task is already under way.</summary>
    public bool IsPreparing => SecondsElapsed < 0 || (IsRepeat && SecondsElapsed < Math.Min(1.5, DurationSeconds / 2.0));

    public bool IsCompleted => SecondsElapsed >= DurationSeconds;

    /// <summary>
    /// True when both describe the same run of a task, whatever its progress. The slot tells apart tasks that a
    /// character started in the same clock tick, and the start time tells apart successive tasks in one slot.
    /// </summary>
    public bool IsSameTask(QuestProgress other) =>
        StartTime == other.StartTime && SlotIndex == other.SlotIndex && Character.Name == other.Character.Name;
}
