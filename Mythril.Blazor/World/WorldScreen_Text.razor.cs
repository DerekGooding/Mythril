using Mythril.Data;

namespace Mythril.Blazor.World;

/// <summary>What the panels of the world screen say.</summary>
public sealed partial class WorldScreen
{
    private IEnumerable<(WorldPanel Panel, string Label, bool IsNew)> Tabs =>
    [
        (WorldPanel.Locations, "Locations", ViewModel.Resources.HasAnyUnseenLocation),
        (WorldPanel.Inventory, "Inventory", false),
        (WorldPanel.Cadences, "Cadences", ViewModel.Resources.HasUnseenCadence || ViewModel.Resources.HasAnyUnseenCadence),
        (WorldPanel.Workshop, "Workshop", ViewModel.Resources.HasUnseenWorkshop),
        (WorldPanel.Menu, "Menu", ViewModel.Resources.HasUnseenStory),
    ];

    private string Title => _trail.Count > 0 ? TitleOf(_trail[^1]) : "";

    private string TitleOf(WorldView view) => view.Panel switch
    {
        WorldPanel.Location or WorldPanel.Item => view.Name!,
        WorldPanel.Hero => ViewModel.Resources.GetHeroName(view.Name!),
        _ => view.Panel.ToString(),
    };

    /// <summary>What to do with the thing that was picked. It doesn't change during a drag, so that nothing moves under the finger.</summary>
    private string Hint => _pick.IsDragged ? Invitation : _pick.Current switch
    {
        ItemQuantity { Item: { ItemType: ItemType.Spell } spell } =>
            $"{spell.Name}: {spell.Description} {(_panel == WorldPanel.Hero ? "Junction it to which stat?" : "Who junctions it?")}",
        ItemQuantity stack => $"{stack.Item.Name}: {stack.Item.Description}",
        Cadence cadence => $"Who equips {cadence.Name}?",
        CadenceUnlock unlock => $"Who researches {unlock.Name}?",
        RefinementData recipe => $"Who crafts {recipe.Recipe.OutputItem.Name}?",
        QuestData { IsParty: true } party => $"Who {(ViewModel.Resources.IsGathering(party) ? "else " : "")}joins {party.Name}? Tap every hero.",
        { } quest => $"Who takes on {WorldPick.NameOf(quest)}?",
        null => Invitation,
    };

    /// <summary>What to do in the open panel while nothing is picked.</summary>
    private string Invitation => _panel switch
    {
        WorldPanel.Location => "Pick a quest, or drag one onto a hero.",
        WorldPanel.Cadences => "Tap a cadence to see what it teaches. Any free hero can research its abilities, but only the hero who has it equipped can use them.",
        WorldPanel.Workshop => "Pick a recipe, or drag one onto a hero. Refine abilities, which you research in Cadences, teach new ones.",
        WorldPanel.Inventory => "Tap an item to see what it is.",
        WorldPanel.Hero => "Pick magic and then a stat, or drag it there.",
        _ => "Where to?",
    };

    /// <summary>What a new player should do first, while the map itself doesn't say it.</summary>
    private string? Tip => _panel == WorldPanel.None && Store.State.CompletedQuests.Count == 0 && Store.State.ActiveQuests.Count == 0
        ? "Tap the Village to find your first quest." : null;

    private IEnumerable<QuestData> Quests => ViewModel.Resources.UsableLocations
        .Where(l => l.Name == _location)
        .SelectMany(l => l.Quests)
        .Select(q => new QuestData(q, ViewModel.Resources.GetQuestDetails(q)))
        .OrderBy(q => q.Type == QuestType.Recurring);

    private Character Find(string hero) => ViewModel.Resources.Characters.First(c => c.Name == hero);

    private string CadencesOf(string hero) =>
        string.Join(", ", ViewModel.Junctions.CurrentlyAssigned(Find(hero)).Select(c => c.Name)) is { Length: > 0 } names ? names : "No cadence";

    /// <summary>The heroes who are on this quest or on their way to it, and how long that still takes.</summary>
    private List<string> WorkersOn(QuestData quest) => [.. ViewModel.Resources.ActiveQuests
        .Where(t => (t.Item is TravelTask travel ? travel.PendingQuest : t.Item as QuestData)?.Name == quest.Name)
        .Select(t => $"{ViewModel.Resources.GetHeroName(t.Character)}{(t.Item is TravelTask ? ", walking" : t.IsWaiting ? "" : $", {DescribeTime(t.SecondsLeft)} left")}")];

    internal static string DescribeTime(int seconds) => seconds switch
    {
        < 120 => $"{seconds} s",
        < 3600 => $"{seconds / 60} min {seconds % 60:00} s",
        _ => $"{seconds / 3600} h {seconds % 3600 / 60:00} min",
    };

    /// <summary>How long a task takes, and who that is about unless all heroes are equally fast.</summary>
    internal static (string Time, string For) DescribeFastest(ResourceManager resources, IGameTask task)
    {
        var seconds = resources.Characters.Select(c => resources.GetTaskDurationSeconds(task, c)).ToList();
        return (DescribeTime(seconds.Min()), seconds.Min() == seconds.Max() ? "" : " for your fastest hero");
    }

    internal static string Slug(string name) => name.ToLowerInvariant().Replace(' ', '-').Replace("'", "");

    private string Describe(LocationData location)
    {
        var quests = location.Quests.Count() switch { 0 => "Nothing to do now", 1 => "1 quest", var n => $"{n} quests" };
        var here = _snapshot.Heroes.Where(h => h.Location == location.Name).Select(h => h.Label).ToList();
        return here.Count == 0 ? quests : $"{quests} · {string.Join(", ", here)} here";
    }
}
