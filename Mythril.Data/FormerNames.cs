namespace Mythril.Data;

/// <summary>What renamed content was called before. Saves refer to content by name, so older ones contain these.</summary>
public class FormerNames
{
    private readonly Dictionary<(string Type, string Name), string> _current = [];

    /// <summary>The name that content of this type has now. Names that never changed come back as they are.</summary>
    /// <param name="type">A node type of the content file. An ability is "Cadence:Ability", and a refinement is the name of its task.</param>
    public string GetCurrent(string type, string name) => _current.GetValueOrDefault((type, name), name);

    public void Load(List<ContentNode> nodes, GameContent content)
    {
        _current.Clear();
        foreach (var node in nodes) foreach (var name in node.FormerNames) _current[(node.Type, name)] = node.Name;
        if (_current.Count == 0) return;

        IEnumerable<string> NamesOf(string type, string name) =>
            nodes.Where(n => n.Type == type && n.Name == name).SelectMany(n => n.FormerNames).Append(name).Distinct();

        var byId = nodes.ToDictionary(n => n.Id);
        foreach (var cadence in nodes.Where(n => n.Type == "Cadence"))
        {
            foreach (var ability in cadence.OutEdges.GetValueOrDefault("provides_ability", []).Select(e => byId[e.TargetId]))
                foreach (var oldCadence in cadence.FormerNames.Append(cadence.Name))
                    foreach (var oldAbility in ability.FormerNames.Append(ability.Name))
                        Add("Ability", $"{oldCadence}:{oldAbility}", $"{cadence.Name}:{ability.Name}");
        }

        // Two cadences can share an ability. When only one of them renames it, the other still has the old recipes.
        var recipesNow = content.Refinements.ByKey.SelectMany(r => r.Value.Recipes.Select(x => new RefinementData(r.Key, x.Key, x.Value).Name)).ToHashSet();
        foreach (var (ability, refinement) in content.Refinements.ByKey)
        {
            foreach (var (input, recipe) in refinement.Recipes)
            {
                var current = new RefinementData(ability, input, recipe);
                foreach (var oldAbility in NamesOf("Ability", ability.Name))
                    foreach (var oldInput in NamesOf("Item", input.Name))
                        foreach (var oldOutput in NamesOf("Item", recipe.OutputItem.Name))
                        {
                            var old = new RefinementData(ability with { Name = oldAbility }, input with { Name = oldInput },
                                recipe with { OutputItem = recipe.OutputItem with { Name = oldOutput } });
                            if (!recipesNow.Contains(old.Name)) Add("Refinement", old.Name, current.Name);
                        }
            }
        }

        void Add(string type, string old, string current)
        {
            if (old != current) _current[(type, old)] = current;
        }
    }

    /// <summary>Changes every name in the save to the current one.</summary>
    public void Update(SaveData save)
    {
        if (_current.Count == 0) return;

        string Item(string name) => GetCurrent("Item", name);
        string Quest(string name) => GetCurrent("Quest", name);
        string Cadence(string name) => GetCurrent("Cadence", name);
        string Location(string name) => GetCurrent("Location", name);

        save.Inventory = save.Inventory.GroupBy(i => Item(i.Key)).ToDictionary(g => g.Key, g => g.Sum(i => i.Value));
        save.PinnedItems = save.PinnedItems.ConvertAll(Item);
        save.UnlockedCadences = save.UnlockedCadences.ConvertAll(Cadence);
        save.UnlockedAbilities = save.UnlockedAbilities.ConvertAll(a => GetCurrent("Ability", a));
        save.CompletedQuests = save.CompletedQuests.ConvertAll(Quest);
        save.StoryOrder = save.StoryOrder.ConvertAll(Quest);
        save.SurgeRecharge = save.SurgeRecharge.ToDictionary(s => Quest(s.Key), s => s.Value);
        save.UnlockedLocations = save.UnlockedLocations.ConvertAll(Location);
        save.StarredRecipes = save.StarredRecipes.ConvertAll(r => GetCurrent("Refinement", r));
        save.SeenContent = save.SeenContent.ConvertAll(UpdateSeen);
        save.PinnedGoals = save.PinnedGoals.ConvertAll(UpdateSeen);
        save.CharacterLocations = save.CharacterLocations.ToDictionary(l => l.Key, l => Location(l.Value));
        // This is a quest or a recipe. Auto-quest never repeats anything else.
        save.LastFinishedActivities = save.LastFinishedActivities.ToDictionary(a => a.Key, a => a.Value is { } name ? GetCurrent("Refinement", Quest(name)) : null);
        foreach (var assigned in save.AssignedCadences) assigned.CadenceName = Cadence(assigned.CadenceName);
        foreach (var junction in save.Junctions) junction.MagicName = Item(junction.MagicName);
        foreach (var task in save.ActiveQuests) UpdateTask(task);

        string UpdateSeen(string id) => id.Split(':', 2) switch
        {
            ["loc", var name] => $"loc:{Location(name)}",
            ["quest", var name] => $"quest:{Quest(name)}",
            ["story", var name] => $"story:{Quest(name)}",
            ["act" or "act-end", var name] => $"{id.Split(':')[0]}:{GetCurrent("Act", name)}",
            ["cadence", var name] => $"cadence:{Cadence(name)}",
            ["ability", var name] => $"ability:{GetCurrent("Ability", name)}",
            _ => id
        };

        void UpdateTask(QuestProgressDTO task)
        {
            task.OriginLocation = Location(task.OriginLocation);
            task.DestinationLocation = Location(task.DestinationLocation);
            task.PendingQuestName = Quest(task.PendingQuestName);
            switch (task.ItemType)
            {
                case "Quest": task.ItemName = Quest(task.ItemName); break;
                case "Refinement": task.ItemName = GetCurrent("Refinement", task.ItemName); break;
                case "CadenceUnlock":
                    var ability = GetCurrent("Ability", $"{task.AbilityName}:{task.ItemName}").Split(':', 2);
                    (task.AbilityName, task.ItemName) = (ability[0], ability[1]);
                    break;
            }
        }
    }
}
