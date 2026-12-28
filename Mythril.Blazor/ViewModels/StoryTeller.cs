using Mythril.Data;

namespace Mythril.Blazor.ViewModels;

/// <summary>
/// Shows new pieces of the story one after another. Each one but the end leaves by itself after a while, so nobody has to do anything;
/// the journal keeps them all.
/// </summary>
public sealed class StoryTeller(ResourceManager resources)
{
    private readonly Queue<StoryEntry> _waiting = new();
    private double _secondsLeft;

    /// <summary>The piece on screen, if there is one.</summary>
    public StoryEntry? Current { get; private set; }

    /// <summary>Time to notice it and to read it calmly.</summary>
    public static double GetSeconds(StoryEntry entry) => 6 + (entry.Lines.Sum(l => l.Length) / 12.0);

    /// <summary>Forgets what was waiting, and tells a new player how the story begins.</summary>
    public void Restart()
    {
        _waiting.Clear();
        Current = null;
        if (resources.HasStarted) return;
        Tell(resources.Journal.Where(e => !resources.SeenContent.Contains(e.Id)));
    }

    public void Tell(IEnumerable<StoryEntry> entries)
    {
        foreach (var entry in entries) _waiting.Enqueue(entry);
        if (Current is null) ShowNext();
    }

    public void Tick(double seconds)
    {
        if (Current is null or { HasSong: true }) return; // The end of the story stays until the player closes it.
        _secondsLeft -= seconds;
        if (_secondsLeft <= 0) ShowNext();
    }

    /// <summary>The player has read it. A piece that leaves by itself stays new in the journal.</summary>
    public void Close()
    {
        if (Current is null) return;
        resources.MarkSeen(Current.Id);
        ShowNext();
    }

    private void ShowNext()
    {
        Current = _waiting.TryDequeue(out var next) ? next : null;
        _secondsLeft = next is null ? 0 : GetSeconds(next);
    }
}
