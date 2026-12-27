using Mythril.Data;

namespace Mythril.Blazor.ViewModels;

/// <summary>
/// What happened in the game that can be heard, from the most common to the rarest. The names are those of the effects in
/// assets/sound/manifest.json, and each note is called after the region that wakes with it.
/// </summary>
public enum GameSound
{
    Equip, Refused, Story, Ready, Craft, Complete, Full, Party, Research, Unlock, Boss, ActOpens, ActCloses, Victory,
    NoteForest, NoteMine, NoteWater, NotePlains, NoteLibrary,
}

/// <summary>Chooses what is heard when time passes: one sound for all that happened at once, that of the rarest thing.</summary>
public sealed class SoundCues(ResourceManager resources)
{
    /// <summary>How long a sound that could come back all the time is left out.</summary>
    public const double RestSeconds = 60;

    private readonly Dictionary<string, double> _heardAt = [];
    private Moment _last = new([], [], [], [], null);

    /// <param name="Waiting">The heroes who wait at a party quest.</param>
    /// <param name="Fights">The boss fights that are going on.</param>
    /// <param name="Recharging">The surge quests that miss charges.</param>
    private sealed record Moment(HashSet<string> Waiting, HashSet<string> Fights, HashSet<string> Recharging, HashSet<string> Notes, StoryEntry? Story);

    private Moment Look(StoryEntry? story) => new(
        [.. resources.ActiveQuests.Where(t => t.IsWaiting).Select(t => t.Character.Name)],
        [.. resources.ActiveQuests.Where(t => t is { IsWaiting: false, Item: QuestData { IsBoss: true } }).Select(t => t.Name)],
        [.. resources.RechargingSurges],
        [.. resources.RecoveredNotes.Select(n => n.Region)],
        story);

    /// <summary>Takes what there is now as known, after a game was loaded.</summary>
    public void Restart(StoryEntry? story)
    {
        _heardAt.Clear();
        _last = Look(story);
    }

    /// <param name="opensSomething">Whether there is a new place or cadence.</param>
    /// <param name="isReady">Whether nothing is missing any more for a goal that the player pinned.</param>
    /// <param name="lost">The magic there was no room for.</param>
    /// <param name="story">The story card on screen.</param>
    public GameSound? Hear(IEnumerable<QuestProgress> finished, bool opensSomething, bool isReady, IEnumerable<string> lost, StoryEntry? story)
    {
        var (before, now) = (_last, Look(story));
        _last = now;
        List<GameSound?> heard = [.. finished.Select(p => SoundOf(p.Item))];
        foreach (var region in now.Notes.Except(before.Notes)) heard.Add(Enum.TryParse<GameSound>($"Note{region}", out var note) ? note : GameSound.Unlock);
        if (opensSomething) heard.Add(GameSound.Unlock);
        if (now.Fights.Except(before.Fights).Any()) heard.Add(GameSound.Boss);
        if (now.Waiting.Except(before.Waiting).Any()) heard.Add(GameSound.Party);
        if (lost.Distinct().ToList().Count(IsRested) > 0) heard.Add(GameSound.Full);
        if (before.Recharging.Except(now.Recharging).Any() && IsRested("surge")) heard.Add(GameSound.Ready);
        if (isReady) heard.Add(GameSound.Ready);
        if (now.Story is { } card && card.Id != before.Story?.Id) heard.Add(SoundOf(card));
        return heard.Max();
    }

    /// <summary>Arriving somewhere has no sound.</summary>
    private static GameSound? SoundOf(IGameTask task) => task switch
    {
        TravelTask => null,
        CadenceUnlock => GameSound.Research,
        QuestData { IsBoss: true } => GameSound.Victory,
        QuestData => GameSound.Complete,
        _ => GameSound.Craft,
    };

    private static GameSound SoundOf(StoryEntry card) => card.Id.Split(':')[0] switch
    {
        "act" => GameSound.ActOpens,
        "act-end" => GameSound.ActCloses,
        _ => GameSound.Story,
    };

    private bool IsRested(string thing)
    {
        if (_heardAt.TryGetValue(thing, out var at) && resources.CurrentTime - at < RestSeconds) return false;
        _heardAt[thing] = resources.CurrentTime;
        return true;
    }
}
