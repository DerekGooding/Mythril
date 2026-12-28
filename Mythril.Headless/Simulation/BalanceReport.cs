using System.Text;
using Mythril.Data;

namespace Mythril.Headless.Simulation;

/// <summary>One simulated playthrough and the supply checks, for reading.</summary>
public sealed class BalanceReport(GameContent content)
{
    /// <summary>How long a person thinks before each new choice. The pace is measured with it.</summary>
    public const double PauseSeconds = 10;

    public PartyRun Run { get; } = new PartySimulator(content).Run();
    public PartyRun RunWithPauses { get; } = new PartySimulator(content) { ReactionSeconds = PauseSeconds }.Run();
    public PartyRun QuestsFirstRun { get; } = new PartySimulator(content) { ReactionSeconds = PauseSeconds, Style = PlayerStyle.QuestsFirst }.Run();
    public PaceMeasures QuestsFirstPace => field ??= new PaceMeasures(content, QuestsFirstRun);
    public PaceMeasures Pace => field ??= new PaceMeasures(content, RunWithPauses);
    public List<string> UnlimitedLoop { get; } = Economy.FindUnlimitedLoop(content);
    public List<string> RunsDry { get; } = Economy.FindActivitiesThatRunDry(content);
    public List<string> Treasures { get; } = Economy.FindTreasures(content);

    private static string Minutes(double? seconds) => seconds is { } s ? $"{s / 60:F1}" : "never";

    private static void AppendPace(StringBuilder text, string player, PartyRun run, PaceMeasures pace)
    {
        text.AppendLine($"\n### {player}\n");
        text.AppendLine($"The end quest is finished after {Minutes(run.EndSeconds)} minutes, and the longest wait for something new is {Minutes(run.LongestWaitSeconds)} minutes. The longest waits: {string.Join(", ", run.Gaps().Take(5).Select(g => $"{Minutes(g.From)} to {Minutes(g.To)} ({string.Join(", ", run.Milestones.Where(m => m.Seconds == g.To).Select(m => m.Name))})"))}. Targets marked with ✗ are missed.");
        text.AppendLine($"One-time quest time by hero: {string.Join(", ", pace.GetQuestShares().Select(h => $"{h.Hero} {h.Percent}%"))}.");
        text.AppendLine($"Equipped at the end: {string.Join("; ", run.FinalEquipment)}.");
        text.AppendLine($"Restarted most by hand: {string.Join(", ", pace.GetRestarts().OrderByDescending(r => r.Value).Take(8).Select(r => $"{r.Key} {r.Value}"))}.");
        AppendMeasures(text, "Whole game", pace.WholeGame);
        text.AppendLine("\n| Minute | Hero | One-time quest | Minutes |\n|---|---|---|---|");
        foreach (var s in pace.QuestStarts) text.AppendLine($"| {Minutes(s.Seconds)} | {s.Character} | {s.Task} | {Minutes(s.DurationSeconds)} |");
        foreach (var stage in pace.Stages) AppendMeasures(text, $"Stage {stage.Name}, minutes {Minutes(stage.From)} to {Minutes(stage.To)}", stage.Measures);
    }

    private static void AppendMeasures(StringBuilder text, string title, IEnumerable<PaceMeasure> measures)
    {
        text.AppendLine($"\n| {title} | Now | Target |\n|---|---|---|");
        foreach (var m in measures)
        {
            var target = m.Target is { } t ? $"{(m.IsUpperLimit ? "at most" : "at least")} {t}{(m.IsWorseThan(t) ? " ✗" : "")}" : "";
            text.AppendLine($"| {m.Name} | {m.Value} | {target} |");
        }
    }

    public string ToMarkdown()
    {
        var text = new StringBuilder();
        text.AppendLine("# Balance report");
        text.AppendLine();
        text.AppendLine($"- End quest finished after {Minutes(Run.EndSeconds)} minutes");
        text.AppendLine($"- Every quest and ability done after {Minutes(Run.EverythingSeconds)} minutes");
        text.AppendLine($"- {Run.OneTimeShare:P0} of the work was one-time quests and research; the rest was repeatable or travel");
        text.AppendLine($"- The player made {Run.Actions.Count(a => a is { IsRepeat: false })} choices, not counting repeats");
        if (Run.Unfinished.Count > 0) text.AppendLine($"- **Never finished:** {string.Join(", ", Run.Unfinished)}");
        text.AppendLine($"- Unlimited loop: {(UnlimitedLoop.Count > 0 ? $"**{string.Join(" + ", UnlimitedLoop)}**" : "none")}");
        text.AppendLine($"- Repeatable work that runs out of ingredients: {(RunsDry.Count > 0 ? string.Join(", ", RunsDry) : "none")}");
        text.AppendLine($"- Treasures, which only use up rare finds: {(Treasures.Count > 0 ? string.Join(", ", Treasures) : "none")}");

        text.AppendLine($"\n## Pace, with {PauseSeconds}-second pauses\n");
        AppendPace(text, "The player who buys first", RunWithPauses, Pace);
        AppendPace(text, "The player who does quests first", QuestsFirstRun, QuestsFirstPace);

        text.AppendLine("\n## Longest waits for something new\n\n| From | To | Minutes |\n|---|---|---|");
        foreach (var (from, to) in Run.Gaps().Take(10)) text.AppendLine($"| {Minutes(from)} | {Minutes(to)} | {Minutes(to - from)} |");

        text.AppendLine($"\n## Best stats in the party\n\n| Minute | Task slots | {string.Join(" | ", content.Stats.All.Select(s => s.Name))} |");
        text.AppendLine($"|---|---|{string.Concat(content.Stats.All.Select(_ => "---|"))}");
        foreach (var group in Run.Stats.GroupBy(s => (int)(s.Seconds / 300)))
        {
            var sample = group.Last();
            text.AppendLine($"| {Minutes(sample.Seconds)} | {sample.TaskSlots} | {string.Join(" | ", content.Stats.All.Select(s => sample.BestStats[s.Name]))} |");
        }

        text.AppendLine("\n## First time each thing appeared\n\n| Minute | Kind | Name |\n|---|---|---|");
        foreach (var m in Run.Milestones) text.AppendLine($"| {Minutes(m.Seconds)} | {m.Kind} | {m.Name} |");

        text.AppendLine("\n## Where the work went\n\n| Task | Runs | Worker minutes |\n|---|---|---|");
        foreach (var (name, total) in Run.Totals.OrderByDescending(t => t.Value.WorkerSeconds)) text.AppendLine($"| {name} | {total.Runs} | {Minutes(total.WorkerSeconds)} |");
        return text.ToString();
    }
}
