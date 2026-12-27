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
    ];

    private string Title => _panel switch
    {
        WorldPanel.Location => _location!,
        WorldPanel.Hero => _hero!,
        _ => _panel.ToString(),
    };

    private string Hint => _pick.Current switch
    {
        ItemQuantity { Item: { ItemType: ItemType.Spell } spell } =>
            $"{spell.Name}: {spell.Description} {(_panel == WorldPanel.Hero ? "Junction it to which stat?" : "Who junctions it?")}",
        ItemQuantity stack => $"{stack.Item.Name}: {stack.Item.Description}",
        Cadence cadence => $"Who equips {cadence.Name}?",
        CadenceUnlock unlock => $"Who researches {unlock.Name}?",
        RefinementData recipe => $"Who crafts {recipe.Recipe.OutputItem.Name}?",
        { } quest => $"Who takes on {WorldPick.NameOf(quest)}?",
        null => _panel switch
        {
            WorldPanel.Location => "Pick a quest, or drag one onto a hero.",
            WorldPanel.Cadences => "Equip or research by tapping, or by dragging onto a hero.",
            WorldPanel.Workshop => "Pick a recipe, or drag one onto a hero.",
            WorldPanel.Inventory => "Tap an item to see what it is.",
            WorldPanel.Hero => "Pick magic and then a stat, or drag it there.",
            _ => "Where to?",
        },
    };

    private IEnumerable<QuestData> Quests => ViewModel.Resources.UsableLocations
        .Where(l => l.Name == _location)
        .SelectMany(l => l.Quests)
        .Select(q => new QuestData(q, ViewModel.Resources.GetQuestDetails(q)))
        .OrderBy(q => q.Type == QuestType.Recurring);

    private Character Find(string hero) => ViewModel.Resources.Characters.First(c => c.Name == hero);

    private string CadencesOf(string hero) =>
        string.Join(", ", ViewModel.Junctions.CurrentlyAssigned(Find(hero)).Select(c => c.Name)) is { Length: > 0 } names ? names : "No cadence";

    /// <summary>The heroes who are on this quest or on their way to it.</summary>
    private List<string> WorkersOn(QuestData quest) => [.. ViewModel.Resources.ActiveQuests
        .Where(t => (t.Item is TravelTask travel ? travel.PendingQuest : t.Item as QuestData)?.Name == quest.Name)
        .Select(t => t.Character.Name)];

    internal static string Slug(string name) => name.ToLowerInvariant().Replace(' ', '-');

    private string Describe(LocationData location)
    {
        var quests = location.Quests.Count() switch { 1 => "1 quest", var n => $"{n} quests" };
        var here = _snapshot.Heroes.Where(h => h.Location == location.Name).Select(h => h.Name).ToList();
        return here.Count == 0 ? quests : $"{quests} · {string.Join(", ", here)} here";
    }

    private static string Describe(QuestData quest)
    {
        var needs = quest.Requirements.Select(r => $"{r.Quantity} {r.Item.Name}")
            .Concat((quest.RequiredStats ?? []).Select(s => $"{s.Value} {s.Key}")).ToList();
        var parts = new List<string> { $"{quest.DurationSeconds} s", $"uses {quest.PrimaryStat}" };
        if (quest.Kind is { } kind) parts.Insert(0, kind);
        if (needs.Count > 0) parts.Add("needs " + string.Join(", ", needs));
        if (quest.Rewards.Length > 0) parts.Add("gives " + string.Join(", ", quest.Rewards.Select(r => $"{r.Quantity} {r.Item.Name}")));
        return string.Join(" · ", parts);
    }
}
