using Mythril.Data;

namespace Mythril.Headless.Simulation;

/// <summary>One number that says how the game feels, with the target from docs/progression-review.md if it has one.</summary>
public sealed record PaceMeasure(string Name, double Value, double? Target, bool IsUpperLimit)
{
    /// <summary>Whether the value is worse than an earlier one. A measure that meets its target may move freely.</summary>
    public bool IsWorseThan(double earlier)
    {
        var limit = Target is { } target ? (IsUpperLimit ? Math.Max(target, earlier) : Math.Min(target, earlier)) : earlier;
        return IsUpperLimit ? Value > limit : Value < limit;
    }
}

/// <summary>How even, varied and shared out one simulated playthrough was, as a whole and stage by stage.</summary>
public sealed class PaceMeasures
{
    public sealed record Stage(string Name, double From, double To, IReadOnlyList<PaceMeasure> Measures);

    private sealed record StageTarget(string Name, string EndsWith, double Quests, double Wait, double Open, double Starts, double? BusiestHero, double WeakestHero);

    private static readonly StageTarget[] _targets =
    [
        new("1 Village", "Recruit:J-Str", 5, 4, 2, 30, null, 10),
        new("2 Forest and mines", "Arcanist:J-Magic", 4, 5, 2, 25, null, 10),
        new("3 Library and grove", "Defeat Treant Guardian", 10, 8, 3, 25, 50, 25),
        new("4 Plains to the Sanctum", "Rekindling the Spark", 12, 10, 3, 30, 45, 45),
        new("5 Act 2", "Defeat the Mythril Construct", 23, 10, 3, 40, 45, 100),
        new("6 Act 3", PartySimulator.DefaultEndQuest, 25, 10, 3, 40, 45, 150),
    ];

    private readonly GameContent _content;
    private readonly PartyRun _run;
    private readonly double _end;
    private readonly HashSet<string> _oneTimeQuests;
    private readonly List<PartySample> _minutes = [];

    public IReadOnlyList<PaceMeasure> WholeGame { get; }
    public IReadOnlyList<Stage> Stages { get; }

    /// <summary>Every measure by its full name, as the baseline stores them.</summary>
    public IEnumerable<PaceMeasure> All => WholeGame.Concat(Stages.SelectMany(s => s.Measures.Select(m => m with { Name = $"Stage {s.Name}: {m.Name}" })));

    public PaceMeasures(GameContent content, PartyRun run)
    {
        _content = content;
        _run = run;
        _end = run.EndSeconds ?? run.TotalSeconds;
        _oneTimeQuests = [.. content.Quests.All.Where(q => content.QuestDetails[q].Type is QuestType.Single or QuestType.Unlock).Select(q => q.Name)];
        for (var (minute, next) = (0.0, 0); minute <= _end && run.Samples.Count > 0; minute += 60)
        {
            while (next + 1 < run.Samples.Count && run.Samples[next + 1].Seconds <= minute) next++;
            _minutes.Add(run.Samples[next] with { Seconds = minute });
        }
        Stages = MeasureStages();
        WholeGame = MeasureWholeGame();
    }

    private static double Percent(double part, double whole) => whole > 0 ? Math.Round(100 * part / whole, 1) : 0;

    private static double Minutes(double seconds) => Math.Round(seconds / 60, 1);

    private static double LongestGap(IEnumerable<double> times)
    {
        var list = times.Order().ToList();
        return list.Zip(list.Skip(1), (a, b) => b - a).DefaultIfEmpty(0).Max();
    }

    /// <summary>Who did each one-time quest, and when.</summary>
    public IEnumerable<TaskStart> QuestStarts => _run.Starts.Where(s => s.Seconds < _end && _oneTimeQuests.Contains(s.Task));

    /// <summary>The share of one-time quest time that each hero spent, busiest first.</summary>
    public IReadOnlyList<(string Hero, double Percent)> GetQuestShares(double from = 0, double to = double.PositiveInfinity)
    {
        var perHero = QuestStarts.Where(s => s.Seconds >= from && s.Seconds < to)
            .GroupBy(s => s.Character).Select(g => (Hero: g.Key, Seconds: g.Sum(s => (double)s.DurationSeconds))).ToList();
        return [.. perHero.OrderByDescending(h => h.Seconds).Select(h => (h.Hero, Percent(h.Seconds, perHero.Sum(p => p.Seconds))))];
    }

    private double GetBusiestShare(double from, double to) => GetQuestShares(from, to).Select(h => h.Percent).FirstOrDefault();

    private static double GetNarrowShare(IReadOnlyCollection<PartySample> minutes) => Percent(minutes.Count(m => m.OpenQuests < 2), minutes.Count);

    private List<Stage> MeasureStages()
    {
        var stages = new List<Stage>();
        var from = 0.0;
        foreach (var target in _targets)
        {
            // Other content, such as that of the tests, has no such stages.
            if (_run.Milestones.FirstOrDefault(m => m.Name == target.EndsWith) is not { } end || end.Seconds <= from) break;
            var to = end.Seconds;
            var minutes = _minutes.Where(m => m.Seconds >= from && m.Seconds < to).ToList();
            var finished = _run.Milestones.Where(m => m.Kind == MilestoneKind.Quest && m.Seconds > from && m.Seconds <= to && _oneTimeQuests.Contains(m.Name)).Select(m => m.Seconds).ToList();
            var open = minutes.Select(m => m.OpenQuests).Order().ToList();
            var starts = _run.Actions.Count(a => a is { Task: not null, IsRepeat: false } && a.Seconds >= from && a.Seconds < to);
            var measures = new List<PaceMeasure>
            {
                new("One-time quests", finished.Count, target.Quests, false),
                new("Longest time without one finishing (min)", Minutes(LongestGap([from, .. finished, to])), target.Wait, true),
                new("One-time quests open, typical", open.Count > 0 ? open[open.Count / 2] : 0, target.Open, false),
                new("Starts by hand per 10 min", Math.Round(starts / ((to - from) / 600), 1), target.Starts, true),
            };
            // The first stage has few quests on purpose.
            if (stages.Count > 0) measures.Add(new("Minutes with three or more one-time quests open (%)", Percent(minutes.Count(m => m.OpenQuests >= 3), minutes.Count), 60, false));
            if (target.BusiestHero is { } share) measures.Add(new("Busiest hero's share of quest time (%)", GetBusiestShare(from, to), share, true));
            measures.Add(new("Weakest hero's best stat at the end", minutes.Count > 0 ? minutes[^1].HeroStats.Min(h => h.Max()) : 0, target.WeakestHero, false));
            stages.Add(new Stage(target.Name, from, to, measures));
            from = to;
        }
        return stages;
    }

    private List<PaceMeasure> MeasureWholeGame()
    {
        var workSeconds = _run.Totals.Values.Sum(t => t.WorkerSeconds);
        var runs = _run.Totals.ToDictionary(t => t.Key, t => t.Value.Runs);
        var repeated = _content.Quests.All.Where(q => _content.QuestDetails[q].Type == QuestType.Recurring).Select(q => q.Name).ToList();
        var largest = repeated.Select(q => _run.Totals.TryGetValue(q, out var t) ? t.WorkerSeconds : 0).DefaultIfEmpty(0).Max();
        // The first stage is crowded on purpose.
        var laterThan = Stages.Count > 0 ? Stages[0].To : 0;
        return
        [
            new("Busiest hero's share of one-time quest time (%)", GetBusiestShare(0, double.PositiveInfinity), 45, true),
            new("Minute by which every hero has a stat of 25", GetMinuteWithStat(25), 30, true),
            new("Minutes with fewer than two one-time quests open (%)", GetNarrowShare(_minutes), 15, true),
            new("The same in the last hour (%)", GetNarrowShare([.. _minutes.TakeLast(60)]), 20, true),
            new("Longest stretch in which no hero's stat rises (min)", GetLongestStandstill(), 20, true),
            new("Gold unspent at the end (%)", Percent(_run.FinalGold, _run.GoldEarned), 25, true),
            new("Largest share of hero time on one repeatable quest (%)", Percent(largest, workSeconds), 8, true),
            new("Repeatable quests run fewer than ten times", repeated.Count(q => runs.GetValueOrDefault(q) < 10), 0, true),
            new("Recipes never used", PartySimulator.GetRecipeNames(_content).Count(r => !runs.ContainsKey(r)), 3, true),
            new("Different spells equipped at the end", _run.FinalSpells, 8, false),
            new("Restarts by hand of the same task", GetRestarts().Values.Sum(), 50, true),
            new("Most new things in one minute, after stage 1",
                _run.Milestones.Where(m => m.Seconds > laterThan && m.Seconds <= _end).GroupBy(m => (int)(m.Seconds / 60)).Select(g => g.Count()).DefaultIfEmpty(0).Max(), 4, true),
            new("Most quests opening in ten minutes, after stage 1",
                _run.QuestsOpened.Values.Where(t => t > laterThan && t <= _end).Select(t => _run.QuestsOpened.Values.Count(u => u >= t && u < t + 600)).DefaultIfEmpty(0).Max(), 6, true),
        ];
    }

    private double GetMinuteWithStat(int value) =>
        Minutes(_minutes.FirstOrDefault(m => m.HeroStats.All(h => h.Max() >= value))?.Seconds ?? _end);

    /// <summary>A stat rises when it gets higher than that hero ever had it. Refilling a spent stack doesn't count.</summary>
    private double GetLongestStandstill()
    {
        if (_minutes.Count == 0) return 0;
        var best = _minutes[0].HeroStats.Select(h => h.ToArray()).ToArray();
        var rises = new List<double> { 0, _end };
        foreach (var minute in _minutes)
        {
            var hasRisen = false;
            for (var hero = 0; hero < best.Length; hero++)
            {
                for (var stat = 0; stat < best[hero].Length; stat++)
                {
                    if (minute.HeroStats[hero][stat] <= best[hero][stat]) continue;
                    best[hero][stat] = minute.HeroStats[hero][stat];
                    hasRisen = true;
                }
            }
            if (hasRisen) rises.Add(minute.Seconds);
        }
        return Minutes(LongestGap(rises));
    }

    /// <summary>How often the player started each task again that the same slot had just finished.</summary>
    public IReadOnlyDictionary<string, int> GetRestarts()
    {
        var last = new Dictionary<(string, int), string>();
        var counts = new Dictionary<string, int>();
        foreach (var action in _run.Actions)
        {
            if (action.Task is not { } task) continue;
            var slot = (action.Hero.Name, action.Slot);
            if (!action.IsRepeat && task is RefinementData or QuestData { Type: QuestType.Recurring } && last.GetValueOrDefault(slot) == task.Name) counts[task.Name] = counts.GetValueOrDefault(task.Name) + 1;
            last[slot] = task.Name;
        }
        return counts;
    }
}
