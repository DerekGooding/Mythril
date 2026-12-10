namespace Mythril.Data;

public class QuestData(Quest quest, QuestDetail detail) : IGameTask
{
    public Quest Quest { get; } = quest;

    public string Name => Quest.Name;
    public string Description => Quest.Description;

    public int DurationSeconds { get; init; } = detail.DurationSeconds;
    public int BaseDurationSeconds => DurationSeconds;
    public string TaskTypeKey => "Quest";

    public ItemQuantity[] Requirements { get; init; } = detail.Requirements;
    public ItemQuantity[] Rewards { get; init; } = detail.Rewards;

    public QuestType Type { get; init; } = detail.Type;

    public string PrimaryStat { get; init; } = detail.PrimaryStat;

    public Dictionary<string, int>? RequiredStats { get; init; } = detail.RequiredStats;
    public Dictionary<string, int>? StatRewards { get; init; } = detail.StatRewards;
}
