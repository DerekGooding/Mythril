namespace Mythril.Data;

public interface IDroppable;

public interface IGameTask : IDroppable
{
    string Name { get; }
    string Description { get; }
    string PrimaryStat { get; }
    int BaseDurationSeconds { get; }
    string TaskTypeKey { get; }
}
