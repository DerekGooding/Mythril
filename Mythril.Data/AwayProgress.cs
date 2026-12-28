namespace Mythril.Data;

/// <param name="Task">A quest, ability or recipe that was finished while the player was away.</param>
public sealed record WorkDone(IGameTask Task, int Runs);

/// <summary>What happened while the player was away.</summary>
/// <param name="Seconds">How long the player was away.</param>
/// <param name="Finished">One-time work first, then what was done most often.</param>
/// <param name="Gained">What there is more of now, once everything the work used up is taken off.</param>
/// <param name="Used">What there is less of now.</param>
/// <param name="Lost">Magic that didn't fit.</param>
/// <param name="NewPlaces">Locations that opened.</param>
/// <param name="NewCadences">Cadences that the party can equip now.</param>
/// <param name="HasRepeatingWorkStopped">Whether the player was away for longer than work repeats by itself.</param>
/// <param name="Heroes">What each hero finished, by their id and with what they did most often first. Those who finished nothing are missing.</param>
public sealed record AwayReport(double Seconds, IReadOnlyList<WorkDone> Finished, IReadOnlyDictionary<string, IReadOnlyList<WorkDone>> Heroes, IReadOnlyList<ItemQuantity> Gained,
    IReadOnlyList<ItemQuantity> Used, IReadOnlyList<ItemQuantity> Lost, IReadOnlyList<string> NewPlaces, IReadOnlyList<string> NewCadences, bool HasRepeatingWorkStopped);

/// <summary>
/// Plays the time that the game clock missed, under the normal rules: the page was in the background, the device slept or
/// the game was closed. Tasks under way finish however long that takes, and work repeats for up to an hour. An absence can
/// come in many pieces, because browsers let a page in the background run for a moment now and then. It lasts until the
/// clock has run smoothly for a while.
/// </summary>
public sealed class AwayProgress(ResourceManager resources)
{
    public const double RepeatSeconds = 3600;

    /// <summary>The clock runs smoothly while no tick is longer than this.</summary>
    public const double LongestTick = 0.5;

    private const double SecondsUntilBack = 2;

    private readonly List<(IGameTask Task, int Runs)> _finished = [];
    private readonly Dictionary<string, List<(IGameTask Task, int Runs)>> _heroes = [];
    private readonly Dictionary<string, int> _lost = [];
    private GameState _before = GameState.Initial;
    private List<string> _placesBefore = [];
    private double _seconds;
    private double _secondsBack;

    /// <summary>Forgets the absence, for a new game.</summary>
    public void Reset() => End();

    /// <summary>Takes note of a normal tick. After some of them the player is back, and work repeats again.</summary>
    public void Tick(double seconds)
    {
        if (_seconds <= 0) return;
        _secondsBack += seconds;
        if (_secondsBack >= SecondsUntilBack) End();
    }

    private void End()
    {
        (_seconds, _secondsBack) = (0, 0);
        _finished.Clear();
        _heroes.Clear();
        _lost.Clear();
        resources.AreRepeatsPaused = false;
    }

    /// <summary>Plays the missed time from one finished task to the next, and returns every task that finished.</summary>
    public async Task<IReadOnlyList<QuestProgress>> PlayAsync(double seconds)
    {
        if (_seconds <= 0) (_before, _placesBefore) = (resources.Store.State, GetPlaces());
        _secondsBack = 0;
        var finished = new List<QuestProgress>();
        resources.OnItemOverflow += NoteLoss;
        try
        {
            for (var left = seconds; left > 0;)
            {
                var step = Math.Min(left, GetSecondsToNextEvent());
                left -= step;
                _seconds += step;
                resources.AreRepeatsPaused = _seconds >= RepeatSeconds;
                resources.Tick(step);
                foreach (var task in await resources.CompleteFinishedTasksAsync())
                {
                    if (task.Item is not TravelTask)
                    {
                        if (!_heroes.TryGetValue(task.Character.Name, out var work)) _heroes[task.Character.Name] = work = [];
                        Note(work, task.Item);
                    }
                    // A party quest finishes for three heroes, but it is one quest.
                    if (task.PartyQuest is null || !finished.Any(f => f.PartyQuest?.Name == task.Name)) finished.Add(task);
                }
            }
        }
        finally
        {
            resources.OnItemOverflow -= NoteLoss;
        }
        foreach (var task in finished.Where(f => f.Item is not TravelTask)) Note(_finished, task.Item);
        return finished;
    }

    // A location without quests isn't shown to the player.
    private List<string> GetPlaces() => [.. resources.UsableLocations.Where(l => l.Quests.Any()).Select(l => l.Name)];

    private double GetSecondsToNextEvent()
    {
        var next = resources.ActiveQuests.Where(q => !q.IsWaiting)
            .Select(q => q.DurationSeconds + resources.GetCompletionPauseSeconds(q) - q.SecondsElapsed)
            .Append(_seconds < RepeatSeconds ? RepeatSeconds - _seconds : double.PositiveInfinity).Min();
        return Math.Max(next, 0.001); // Sums of fractions can end up just short of the end of a task.
    }

    private void NoteLoss(string item, int amount) => _lost[item] = _lost.GetValueOrDefault(item) + amount;

    private static void Note(List<(IGameTask Task, int Runs)> work, IGameTask task)
    {
        var at = work.FindIndex(f => KeyOf(f.Task) == KeyOf(task));
        if (at < 0) work.Add((task, 1));
        else work[at] = (task, work[at].Runs + 1);
    }

    private static string KeyOf(IGameTask task) => task is CadenceUnlock unlock ? $"{unlock.CadenceName}:{unlock.Name}" : task.Name;

    /// <summary>What happened since the absence began.</summary>
    public AwayReport GetReport()
    {
        var now = resources.Store.State;
        var changes = resources.Content.Items.All.Select(i => (Item: i, Change: now.Inventory.GetValueOrDefault(i.Name) - _before.Inventory.GetValueOrDefault(i.Name))).ToList();
        return new AwayReport(
            _seconds,
            [.. _finished.OrderBy(f => f.Task is RefinementData or QuestData { IsAdventure: false }).ThenByDescending(f => f.Runs).Select(f => new WorkDone(f.Task, f.Runs))],
            _heroes.ToDictionary(h => h.Key, h => (IReadOnlyList<WorkDone>)[.. h.Value.OrderByDescending(w => w.Runs).Select(w => new WorkDone(w.Task, w.Runs))]),
            [.. changes.Where(c => c.Change > 0).Select(c => new ItemQuantity(c.Item, c.Change))],
            [.. changes.Where(c => c.Change < 0).Select(c => new ItemQuantity(c.Item, -c.Change))],
            [.. resources.Content.Items.All.Where(i => _lost.ContainsKey(i.Name)).Select(i => new ItemQuantity(i, _lost[i.Name]))],
            [.. GetPlaces().Except(_placesBefore)],
            [.. now.UnlockedCadenceNames.Except(_before.UnlockedCadenceNames).Order()],
            _seconds > RepeatSeconds);
    }
}
