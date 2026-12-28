using Mythril.Data;

namespace Mythril.Headless.Simulation;

public enum PlayerStyle
{
    /// <summary>Works on whatever is cheapest, which often means saving up for abilities first.</summary>
    BuysFirst,
    /// <summary>Starts every quest they can as soon as they can, and buys with what is left.</summary>
    QuestsFirst
}

/// <summary>
/// Plays the game with three heroes working at once. Every rule (costs, durations, travel, stat gates, junctions, auras,
/// unlocks) is applied by the game's own <see cref="ResourceManager"/>; this class only makes the player's choices.
/// The simulated player never hesitates and always knows the content, so real players take longer.
/// </summary>
public sealed partial class PartySimulator
{
    public const string DefaultEndQuest = "Tune the Great Forge";

    private readonly GameContent _content;
    private readonly GameStore _store;
    private readonly JunctionManager _junctions;
    private readonly Character[] _heroes;
    private readonly HashSet<(string Hero, int Slot)> _running = [];
    private readonly Dictionary<(string Hero, int Slot), string> _lastTask = [];
    private readonly HashSet<(MilestoneKind, string)> _seen = [];
    private readonly HashSet<string> _joined = [];
    private readonly List<Activity> _recipes;
    private readonly PartyRun _run = new();
    private (object? Quests, object? Abilities) _sampledFor;
    private int _openOneTimeQuests;

    public PlayerStyle Style { get; set; }
    public string EndQuest { get; set; } = DefaultEndQuest;
    public double TimeLimitSeconds { get; set; } = 100 * 3600;

    /// <summary>How long the player takes to notice a free hero and choose something, or to repeat a task by hand. Auto-quest doesn't wait for it.</summary>
    public double ReactionSeconds { get; set; }

    /// <summary>The game being played. Tests set up its state before calling <see cref="Run"/>.</summary>
    public ResourceManager Game { get; }

    public PartySimulator(GameContent content)
    {
        _content = content;
        _store = new GameStore(content);
        var inventory = new InventoryManager(_store, content);
        _junctions = new JunctionManager(_store, inventory, content);
        Game = new ResourceManager(_store, content, _junctions, inventory, new PathfindingService(content));
        Game.Initialize();
        _heroes = Game.Characters;
        foreach (var hero in _heroes) Game.SetAutoQuestEnabled(hero, true);
        _recipes = GetRecipes(content);
    }

    /// <summary>Plays on from a saved game. Tasks that were running are dropped.</summary>
    public void StartFrom(GameState state)
    {
        _store.Dispatch(new SetStateAction(state with { ActiveQuests = [], CurrentTime = 0 }));
        Game.UpdateUsableLocations();
        foreach (var hero in _heroes) Game.SetAutoQuestEnabled(hero, true);
    }

    private double Now => _store.State.CurrentTime;

    public PartyRun Run()
    {
        RecordProgress();
        while (Now < TimeLimitSeconds)
        {
            EquipParty();
            RecordProgress();
            AssignIdleHeroes();

            if (Game.ActiveQuests.Count == 0)
            {
                // The party may first have to change spells for a stat gate.
                EquipParty();
                AssignIdleHeroes();
            }
            SampleParty();

            // Heroes who wait for the rest of a party don't make time pass.
            var active = Game.ActiveQuests.Where(q => !q.IsWaiting).ToList();
            if (active.Count == 0) break;
            var next = Now + active.Min(GetSecondsLeft);
            _run.IdleWorkerSeconds += (_heroes.Sum(Game.GetTaskLimit) - active.Count) * (next - Now);
            Game.Tick(Math.Max(0, next - Now));

            var gold = GetGold();
            foreach (var done in Game.CompleteFinishedTasksAsync().GetAwaiter().GetResult()) _running.Remove(Key(done));
            if (_run.EndSeconds == null) _run.GoldEarned += Math.Max(0, GetGold() - gold);
            CancelRepeats(Game, _running);
            // Arriving somewhere starts the waiting quest at once, so its timer has to be picked up here.
            TrackNewTasks(isRepeat: false);
            RecordProgress();

            if (_run.EndSeconds == null)
            {
                _run.FinalGold = GetGold();
                _run.FinalSpells = Game.JunctionManager.Junctions.Select(j => j.Magic.Name).Distinct().Count();
                _run.FinalEquipment = [.. _heroes.Select(h => $"{h.Name}: {string.Join(", ", _junctions.Junctions.Where(j => j.Character.Name == h.Name)
                    .OrderBy(j => j.Stat.Name).Select(j => $"{j.Stat.Name} {_junctions.GetStatValue(h, j.Stat.Name)} with {j.Magic.Name}"))}")];
            }
            if (_run.EndSeconds == null && Game.IsCompleted(EndQuest)) _run.EndSeconds = Now;
            if (GetUnfinished().Count == 0)
            {
                _run.EverythingSeconds = Now;
                break;
            }
        }
        _run.TotalSeconds = Now;
        _run.Unfinished = GetUnfinished();
        _run.FinalInventory = _store.State.Inventory.ToDictionary();
        return _run;
    }

    private List<string> GetUnfinished() =>
    [
        .. _content.Quests.All.Where(q => Game.GetQuestDetails(q).Type != QuestType.Surge && !Game.IsCompleted(q.Name)).Select(q => q.Name),
        .. _content.Cadences.All.SelectMany(c => c.Abilities).Select(a => $"{a.CadenceName}:{a.Name}").Where(a => !_store.State.UnlockedAbilities.Contains(a))
    ];

    private static (string, int) Key(QuestProgress q) => (q.Character.Name, q.SlotIndex);

    private double GetSecondsLeft(QuestProgress q) => q.DurationSeconds - q.SecondsElapsed + Game.GetCompletionPauseSeconds(q);

    /// <summary>
    /// Undoes what auto-quest has just restarted, at no cost. The simulated player decides anew after every task and
    /// starts the same one again when it is still the best.
    /// </summary>
    public static void CancelRepeats(ResourceManager game, IReadOnlySet<(string Hero, int Slot)> running)
    {
        foreach (var repeat in game.ActiveQuests.Where(q => q.IsRepeat && !running.Contains(Key(q)))) game.CancelQuest(repeat);
    }

    private bool Start(IGameTask task, Character hero)
    {
        var used = Game.ActiveQuests.Where(q => q.Character.Name == hero.Name).Select(q => q.SlotIndex).ToHashSet();
        var free = Enumerable.Range(0, Game.GetTaskLimit(hero)).Where(s => !used.Contains(s)).ToList();
        if (free.Count == 0) return false;

        var repeatSlot = free.FindIndex(s => _lastTask.GetValueOrDefault((hero.Name, s)) == task.Name);
        var slot = repeatSlot >= 0 ? free[repeatSlot] : free[0];
        var before = Game.ActiveQuests.Count;
        var isRepeat = repeatSlot >= 0 && Game.RepeatsByItself(task, hero, slot);
        Game.StartQuest(task, hero, isRepeat ? 0 : -ReactionSeconds, slot, isRepeat: isRepeat);
        if (Game.ActiveQuests.Count == before) return false;

        _run.Actions.Add(new PlayerAction(Now, hero, task, slot, isRepeat));
        _lastTask[(hero.Name, slot)] = task.Name;
        if (task is QuestData { IsParty: true } party && !_joined.Add(party.Name))
        {
            // The first hero to join has already counted it.
        }
        else if (task is QuestData { Type: not QuestType.Recurring } quest)
            AddOneTimeTask(new OneTimeTask(Now, quest.Name, quest), quest.Requirements, quest.Rewards);
        else if (task is CadenceUnlock unlock)
            AddOneTimeTask(new OneTimeTask(Now, $"{unlock.CadenceName}:{unlock.Name}", unlock), unlock.Requirements, []);
        TrackNewTasks(isRepeat);
        return true;
    }

    private void TrackNewTasks(bool isRepeat)
    {
        foreach (var q in Game.ActiveQuests.Where(q => !q.IsWaiting && _running.Add(Key(q))))
        {
            var seconds = GetSecondsLeft(q);
            _run.Starts.Add(new TaskStart(Now, q.Character.Name, q.SlotIndex, q.Name, q.PrimaryStat, q.DurationSeconds, isRepeat));

            var name = q.Item is TravelTask ? "Travel" : q.Item is CadenceUnlock u ? $"Research {u.CadenceName}: {u.Name}" : q.Name;
            if (!_run.Totals.TryGetValue(name, out var total))
            {
                var isOneTime = q.Item is CadenceUnlock || q.Item is QuestData { Type: not QuestType.Recurring };
                _run.Totals[name] = total = new TaskTotal { IsOneTime = isOneTime };
            }
            total.Runs++;
            total.WorkerSeconds += seconds;
        }
    }

    private double GetGold() => _content.Items.All.Where(i => i.ItemType == ItemType.Currency).Sum(i => (double)Game.Inventory.GetQuantity(i));

    private void SampleParty()
    {
        var (completed, abilities) = (_store.State.CompletedQuests, _store.State.UnlockedAbilities);
        if (!ReferenceEquals(_sampledFor.Quests, completed) || !ReferenceEquals(_sampledFor.Abilities, abilities))
        {
            _sampledFor = (completed, abilities);
            foreach (var quest in OpenQuests) _run.QuestsOpened.TryAdd(quest.Name, Now);
            _openOneTimeQuests = OpenQuests.Count(q => q.Type != QuestType.Recurring && !Game.IsCompleted(q.Name));
        }
        var stats = _heroes.Select(h => _content.Stats.All.Select(s => _junctions.GetStatValue(h, s.Name)).ToArray()).ToArray();
        if (_run.Samples.Count > 0 && _run.Samples[^1] is var last && last.OpenQuests == _openOneTimeQuests && last.HeroStats.Zip(stats).All(p => p.First.SequenceEqual(p.Second))) return;
        _run.Samples.Add(new PartySample(Now, stats, _openOneTimeQuests));
    }

    // A change of equipment can make the game cancel tasks.
    private void ForgetCancelledTasks()
    {
        var active = Game.ActiveQuests.Select(Key).ToHashSet();
        _running.IntersectWith(active);
    }

    private void RecordProgress()
    {
        var state = _store.State;
        void Record(MilestoneKind kind, IEnumerable<string> names)
        {
            foreach (var name in names.Order(StringComparer.Ordinal))
                if (_seen.Add((kind, name))) _run.Milestones.Add(new Milestone(Now, kind, name));
        }
        Record(MilestoneKind.Quest, state.CompletedQuests);
        Record(MilestoneKind.Ability, state.UnlockedAbilities);
        Record(MilestoneKind.Cadence, state.UnlockedCadenceNames);
        // A location without quests isn't shown to the player.
        Record(MilestoneKind.Location, Game.UsableLocations.Where(l => l.Quests.Count > 0).Select(l => l.Name));

        var best = _content.Stats.All.ToDictionary(s => s.Name, s => _heroes.Max(h => _junctions.GetStatValue(h, s.Name)));
        if (_run.Stats.Count == 0 || best.Any(b => _run.Stats[^1].BestStats[b.Key] != b.Value))
            _run.Stats.Add(new StatSample(Now, best, _heroes.Sum(Game.GetTaskLimit)));
    }
}
