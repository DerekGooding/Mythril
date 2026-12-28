using Mythril.Data;

namespace Mythril.Headless.Simulation;

// The game's answers, remembered until something they depend on changes. Without this a run takes several times longer.
public sealed partial class PartySimulator
{
    private readonly Dictionary<(string Task, string Hero), (int Seconds, bool IsAllowed, ItemQuantity[]? Rewards)> _answers = [];
    private int[] _answeredStats = [];
    private (object Cadences, object Abilities, object Locations, object Quests) _answeredState;

    private readonly Dictionary<string, bool> _opensContent = [];
    private (object? Quests, object? Abilities) _questsKnownFor;
    private List<QuestData> _openQuests = [];
    private List<Activity> _repeatable = [];

    /// <summary>
    /// Every quest the player can see now, including recurring ones they have done before. Surge quests are left out: they
    /// are a bonus for players who come back often, so the pacing must hold without them.
    /// </summary>
    private List<QuestData> OpenQuests
    {
        get
        {
            LookUpQuests();
            return _openQuests;
        }
    }

    /// <summary>The open recurring quests and every recipe.</summary>
    private List<Activity> Repeatable
    {
        get
        {
            LookUpQuests();
            return _repeatable;
        }
    }

    private void LookUpQuests()
    {
        var (completed, abilities) = (_store.State.CompletedQuests, _store.State.UnlockedAbilities);
        if (ReferenceEquals(_questsKnownFor.Quests, completed) && ReferenceEquals(_questsKnownFor.Abilities, abilities)) return;
        _questsKnownFor = (completed, abilities);
        _opensContent.Clear();
        _openQuests = [.. Game.UsableLocations.SelectMany(l => l.Quests).Select(q => new QuestData(q, Game.GetQuestDetails(q))).Where(q => q.Type != QuestType.Surge)];
        _repeatable = [.. _openQuests.Where(q => q.Type == QuestType.Recurring).Select(q => new Activity(q, q.Requirements, q.Rewards)), .. _recipes];
    }

    /// <summary>Whether finishing the quest opens something at once. Nobody hurries for what stays closed until much later.</summary>
    private bool OpensContent(QuestData quest)
    {
        LookUpQuests();
        if (!_opensContent.TryGetValue(quest.Name, out var opens))
            _opensContent[quest.Name] = opens = _content.QuestToCadenceUnlocks[quest.Quest].Length > 0
                || _content.Locations.All.Any(l => l.RequiredQuest == quest.Name)
                || _content.QuestUnlocks.ByKey.Values.Any(needed => needed.Any(q => q.Name == quest.Name)
                    && needed.All(q => q.Name == quest.Name || Game.IsCompleted(q.Name)));
        return opens;
    }

    private int GetSeconds(IGameTask task, Character hero) => Ask(task, hero).Seconds;

    /// <summary>Whether the hero has the stats or ability for the task. Doesn't look at its cost.</summary>
    private bool IsAllowed(IGameTask task, Character hero) => Ask(task, hero).IsAllowed;

    private void RefreshAnswers()
    {
        var state = _store.State;
        var stats = _heroes.SelectMany(h => _content.Stats.All.Select(s => _junctions.GetStatValue(h, s.Name))).ToArray();
        var isSame = ReferenceEquals(_answeredState.Cadences, state.AssignedCadences)
            && ReferenceEquals(_answeredState.Abilities, state.UnlockedAbilities)
            && ReferenceEquals(_answeredState.Locations, state.CharacterLocations)
            && ReferenceEquals(_answeredState.Quests, state.CompletedQuests)
            && stats.AsSpan().SequenceEqual(_answeredStats);
        if (isSame) return;
        _answers.Clear();
        _answeredStats = stats;
        _answeredState = (state.AssignedCadences, state.UnlockedAbilities, state.CharacterLocations, state.CompletedQuests);
    }

    /// <summary>What a run of the activity gives when this hero does it.</summary>
    private ItemQuantity[] GetOutputs(Activity activity, Character hero) => Ask(activity.Task, hero).Rewards ?? activity.Outputs;

    private (int Seconds, bool IsAllowed, ItemQuantity[]? Rewards) Ask(IGameTask task, Character hero)
    {
        var key = (task is CadenceUnlock unlock ? $"{unlock.CadenceName}:{unlock.Name}" : task.Name, hero.Name);
        if (!_answers.TryGetValue(key, out var answer))
            _answers[key] = answer = (Game.GetTaskDurationSeconds(task, hero), Game.MeetsRequirements(task, hero), task is QuestData quest ? Game.GetRewards(quest, hero) : null);
        return answer;
    }
}
