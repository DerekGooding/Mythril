using Mythril.Data;

namespace Mythril.Headless.Simulation;

public enum MilestoneKind { Quest, Ability, Cadence, Location }

/// <summary>Something the player sees for the first time.</summary>
public sealed record Milestone(double Seconds, MilestoneKind Kind, string Name);

/// <summary>A task that was started. The seconds include travel and the pause before the task pays out.</summary>
public sealed record TaskStart(double Seconds, string Character, int Slot, string Task, string PrimaryStat, int DurationSeconds, bool IsRepeat);

/// <summary>One thing the simulated player did: start a task, equip a cadence or junction a spell.</summary>
public sealed record PlayerAction(double Seconds, Character Hero, IGameTask? Task = null, int Slot = 0, bool IsRepeat = false, Cadence? Cadence = null, Stat? Stat = null, Item? Spell = null);

/// <summary>
/// A one-time quest or ability when it was started. Cost and reward are the seconds one hero would have needed to gather
/// those items at that moment, or as soon as they could be gathered. Items that never can count for nothing.
/// </summary>
public sealed record OneTimeTask(double Seconds, string Name, IGameTask Task)
{
    public double CostSeconds { get; set; }
    public double RewardSeconds { get; set; }
}

public sealed record StatSample(double Seconds, IReadOnlyDictionary<string, int> BestStats, int TaskSlots);

/// <summary>The party after the player has made their choices: every stat of every hero, and how many one-time quests are open or running.</summary>
public sealed record PartySample(double Seconds, IReadOnlyList<int[]> HeroStats, int OpenQuests);

public sealed class TaskTotal
{
    public int Runs { get; set; }
    public double WorkerSeconds { get; set; }
    public bool IsOneTime { get; init; }
}

/// <summary>What happened in one simulated playthrough.</summary>
public sealed class PartyRun
{
    /// <summary>When the end quest was finished, or null if it never was.</summary>
    public double? EndSeconds { get; set; }

    /// <summary>When every quest was done and every ability was learned, or null if that never happened.</summary>
    public double? EverythingSeconds { get; set; }

    public double TotalSeconds { get; set; }
    public double IdleWorkerSeconds { get; set; }
    public List<Milestone> Milestones { get; } = [];
    public List<PlayerAction> Actions { get; } = [];
    public List<TaskStart> Starts { get; } = [];
    public List<OneTimeTask> OneTimeTasks { get; } = [];
    public List<StatSample> Stats { get; } = [];
    public List<PartySample> Samples { get; } = [];

    /// <summary>When the player could first see each quest.</summary>
    public Dictionary<string, double> QuestsOpened { get; } = [];

    /// <summary>All the gold the party got, up to the end quest, and what was left of it then.</summary>
    public double GoldEarned { get; set; }
    public double FinalGold { get; set; }

    /// <summary>How many different spells the heroes had equipped at the end quest.</summary>
    public int FinalSpells { get; set; }

    /// <summary>What each hero had equipped at the end quest, by stat.</summary>
    public List<string> FinalEquipment { get; set; } = [];

    public Dictionary<string, TaskTotal> Totals { get; } = [];
    public Dictionary<string, int> FinalInventory { get; set; } = [];

    /// <summary>Quests and abilities the party never finished.</summary>
    public List<string> Unfinished { get; set; } = [];

    /// <summary>The share of the heroes' time that went to one-time quests and research.</summary>
    public double OneTimeShare => Totals.Values.Where(t => t.IsOneTime).Sum(t => t.WorkerSeconds) / Totals.Values.Sum(t => t.WorkerSeconds);

    public double LongestWaitSeconds => Gaps().Select(g => g.To - g.From).FirstOrDefault();

    /// <summary>The longest stretches before the end quest in which nothing new happened, longest first.</summary>
    public IEnumerable<(double From, double To)> Gaps()
    {
        var times = Milestones.Select(m => m.Seconds).Where(t => t <= (EndSeconds ?? TotalSeconds)).Prepend(0).Distinct().Order().ToList();
        return times.Zip(times.Skip(1)).OrderByDescending(g => g.Second - g.First).Select(g => (g.First, g.Second));
    }
}
