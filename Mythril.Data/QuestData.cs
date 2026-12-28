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

    /// <summary>It can be done once only. A hero can be on one of these at a time.</summary>
    public bool IsAdventure => Type is QuestType.Single or QuestType.Unlock;

    /// <summary>What sort of work it is, such as Hunt or Mining. Some abilities help with one kind only.</summary>
    public string? Kind { get; init; } = detail.Kind;

    /// <summary>It takes all three heroes at once. See <see cref="PartyQuests"/>.</summary>
    public bool IsParty { get; init; } = detail.IsParty;

    /// <summary>It is a fight with one of the great monsters, which has sounds and music of its own.</summary>
    public bool IsBoss { get; init; } = detail.IsBoss;

    public string PrimaryStat { get; init; } = detail.PrimaryStat;

    public Dictionary<string, int>? RequiredStats { get; init; } = detail.RequiredStats;
    public Dictionary<string, int>? StatRewards { get; init; } = detail.StatRewards;
}
