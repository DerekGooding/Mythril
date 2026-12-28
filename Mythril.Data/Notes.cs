namespace Mythril.Data;

/// <summary>One of the notes that the world has lost.</summary>
/// <param name="Quest">The quest that recovers it.</param>
/// <param name="Region">The kind of region that wakes with it.</param>
public readonly record struct Note(string Quest, string Region);

/// <summary>The notes that quests recover: the items with a region that they wake.</summary>
public class Notes : IContent<Note>
{
    public Note[] All { get; private set; } = [];

    public void Load(IEnumerable<Note> data) => All = [.. data];
}
