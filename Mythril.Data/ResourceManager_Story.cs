namespace Mythril.Data;

public partial class ResourceManager
{
    /// <summary>The story the player has reached, in the order it happened.</summary>
    public IReadOnlyList<StoryEntry> Journal => Story.GetJournal(_gameStore.State, _content);

    /// <summary>The notes that are back in the world. They stay recovered when the items are spent.</summary>
    public IEnumerable<Note> RecoveredNotes => _content.Notes.All.Where(n => IsCompleted(n.Quest));

    /// <summary>
    /// Whether the story has nothing left to put right there, so that the place has its colours. A place without a story
    /// always has them.
    /// </summary>
    public bool IsRestored(LocationData place) => place.AllQuests.All(q =>
        _content.QuestDetails[q] is not { Type: QuestType.Single, Story: not null } || _gameStore.State.CompletedQuests.Contains(q.Name));

    public bool HasUnseenStory => Journal.Any(e => !_gameStore.State.SeenContent.Contains(e.Id));

    public void MarkJournalSeen()
    {
        foreach (var entry in Journal.Where(e => !_gameStore.State.SeenContent.Contains(e.Id))) MarkSeen(entry.Id);
    }
}
