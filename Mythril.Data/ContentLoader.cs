using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mythril.Data;

public class ContentLoader(GameContent content, HttpClient? http = null)
{
    private static readonly JsonSerializerOptions _options = new()
    {
        Converters = { new JsonStringEnumConverter() },
        PropertyNameCaseInsensitive = true
    };

    public async Task LoadAllAsync(string graphUrl = "data/content_graph.json")
    {
        if (http is null)
            throw new InvalidOperationException("HttpClient is required for LoadAllAsync. Use LoadFromGraphJson for file/string loading.");

        var nodes = await http.GetFromJsonAsync<List<ContentNode>>(graphUrl, _options) ?? [];
        LoadFromNodes(nodes);
    }

    public void LoadFromGraphJson(string graphJson)
    {
        var nodes = JsonSerializer.Deserialize<List<ContentNode>>(graphJson, _options) ?? [];
        LoadFromNodes(nodes);
    }

    public void LoadFromNodes(List<ContentNode> nodes)
    {
        var nodeMap = nodes.ToDictionary(n => n.Id);
        LoadBaseEntities(nodes);

        var (locationList, cadenceList, questDetailDict, questUnlockDict, refinementDict, abilityAugmentsDict) =
            ProcessRelationships(nodes, nodeMap);

        content.Locations.Load(locationList);
        content.Cadences.Load(cadenceList);
        content.QuestDetails.Load(questDetailDict);
        content.QuestUnlocks.Load(questUnlockDict);
        content.Refinements.Load(refinementDict);
        content.AbilityAugments.Load(abilityAugmentsDict);

        content.TravelRoutes.Load(
            from node in nodes
            where node.Type == "Location" && node.OutEdges.ContainsKey("leads_to")
            from edge in node.OutEdges["leads_to"]
            select new TravelRoute(node.Name, nodeMap[edge.TargetId].Name, edge.Quantity));
        content.HiddenCadences.Load(
            from node in nodes
            where node.Type == "Cadence" && node.InEdges.ContainsKey("requires_stat")
            select new HiddenCadenceRule(node.Name, [.. node.InEdges["requires_stat"].Select(e => new StatRequirement(nodeMap[e.TargetId].Name, e.Quantity))]));

        content.Notes.Load(
            from node in nodes
            where node.Type == "Quest" && node.OutEdges.ContainsKey("rewards")
            from reward in node.OutEdges["rewards"]
            let region = nodeMap[reward.TargetId].Data.GetValueOrDefault("wakes")?.ToString()
            where region is not null
            select new Note(node.Name, region));

        content.Story.Load(nodes.Where(n => n.Type == "Act").Select(n => Story.Read(n, nodeMap)));

        LoadQuestCadenceUnlocks(nodes, nodeMap);
        LoadStatAugments(nodes);
        content.FormerNames.Load(nodes, content);
    }

    private void LoadBaseEntities(List<ContentNode> nodes)
    {
        var loadedItems = new List<Item>();
        var loadedStats = new List<Stat>();
        var loadedAbilities = new List<CadenceAbility>();
        var loadedQuests = new List<Quest>();

        foreach (var node in nodes)
        {
            var data = node.Data;
            switch (node.Type)
            {
                case "Item":
                    var itemType = Enum.Parse<ItemType>(data["item_type"].ToString() ?? "Material");
                    loadedItems.Add(new Item(node.Name, data["description"].ToString() ?? "", itemType));
                    break;
                case "Stat":
                    loadedStats.Add(new Stat(node.Name, data["description"].ToString() ?? ""));
                    break;
                case "Ability":
                    var metaDict = new Dictionary<string, string>();
                    if (data.TryGetValue("metadata", out var metaObj) && metaObj is JsonElement metaElem)
                        foreach (var prop in metaElem.EnumerateObject()) metaDict[prop.Name] = prop.Value.ToString();
                    var desc = data.TryGetValue("description", out var dObj) ? dObj?.ToString() ?? "" : "";
                    loadedAbilities.Add(new CadenceAbility(node.Name, desc) { Metadata = metaDict, Effects = [.. (node.Effects ?? [])] });
                    break;
                case "Quest":
                    loadedQuests.Add(new Quest(node.Name, data["description"].ToString() ?? ""));
                    break;
            }
        }

        content.Items.Load(loadedItems);
        content.Stats.Load(loadedStats);
        content.Abilities.Load(loadedAbilities);
        content.Quests.Load(loadedQuests);
    }

    private (List<Location>, List<Cadence>, Dictionary<Quest, QuestDetail>, Dictionary<Quest, Quest[]>, Dictionary<CadenceAbility, (string, Dictionary<Item, Recipe>)>, Dictionary<CadenceAbility, Stat>)
    ProcessRelationships(List<ContentNode> nodes, Dictionary<string, ContentNode> nodeMap)
    {
        var locationList = new List<Location>();
        var cadenceList = new List<Cadence>();
        var questDetailDict = new Dictionary<Quest, QuestDetail>();
        var questUnlockDict = new Dictionary<Quest, Quest[]>();
        var refinementDict = new Dictionary<CadenceAbility, (string PrimaryStat, Dictionary<Item, Recipe> Recipes)>();
        var abilityAugmentsDict = new Dictionary<CadenceAbility, Stat>();
        var abilityKeys = (
            from cadence in nodes
            where cadence.Type == "Cadence" && cadence.OutEdges.ContainsKey("provides_ability")
            from edge in cadence.OutEdges["provides_ability"]
            select (edge.TargetId, Key: $"{cadence.Name}:{nodeMap[edge.TargetId].Name}")).ToDictionary(a => a.TargetId, a => a.Key);

        foreach (var node in nodes)
        {
            if (node.Type == "Ability")
            {
                var ability = content.Abilities.All.First(a => a.Name == node.Name);
                var statName = node.Data.TryGetValue("primary_stat", out var ps) ? ps.ToString() ?? "Magic" : "Magic";
                abilityAugmentsDict[ability] = content.Stats.All.First(s => s.Name == statName);
            }
            else if (node.Type == "Location")
            {
                var questsInLoc = node.OutEdges.TryGetValue("contains", out var edges)
                    ? edges.ConvertAll(e => content.Quests.All.First(q => q.Name == nodeMap[e.TargetId].Name)) : [];
                var reqQuest = node.InEdges.TryGetValue("requires_quest", out var inEdges) && inEdges.Count != 0 ? nodeMap[inEdges[0].TargetId].Name : null;
                locationList.Add(new Location(node.Name, questsInLoc, reqQuest, node.Data["region_type"].ToString())
                {
                    Map = node.Data.TryGetValue("map", out var map) && map is JsonElement places ? places.Deserialize<Dictionary<string, MapPlace>>(_options) : null
                });
            }
            else if (node.Type == "Cadence")
            {
                var unlocks = new List<CadenceUnlock>();
                if (node.OutEdges.TryGetValue("provides_ability", out var edges))
                {
                    foreach (var edge in edges)
                    {
                        var abNode = nodeMap[edge.TargetId];
                        var baseAbility = content.Abilities.All.First(a => a.Name == abNode.Name);
                        var ability = baseAbility with { Effects = [.. (abNode.Effects ?? [])] };
                        var reqs = abNode.OutEdges.TryGetValue("consumes", out var costs)
                            ? costs.Select(c => new ItemQuantity(content.Items.All.First(i => i.Name == nodeMap[c.TargetId].Name), c.Quantity)).ToArray()
                            : [];
                        unlocks.Add(new CadenceUnlock(node.Name, ability, reqs, abNode.Data.TryGetValue("primary_stat", out var ps) ? ps.ToString() ?? "Magic" : "Magic"));
                    }
                }
                cadenceList.Add(new Cadence(node.Name, node.Data["description"].ToString() ?? "", [.. unlocks]));
            }
            else if (node.Type == "Quest")
            {
                var quest = content.Quests.All.First(q => q.Name == node.Name);
                if (node.InEdges.TryGetValue("requires_quest", out var inEdges))
                    questUnlockDict[quest] = [.. inEdges.Select(e => content.Quests.All.First(q => q.Name == nodeMap[e.TargetId].Name))];

                var reqs = node.OutEdges.TryGetValue("consumes", out var costs) ? costs.Select(c => new ItemQuantity(content.Items.All.First(i => i.Name == nodeMap[c.TargetId].Name), c.Quantity)).ToArray() : [];
                var rews = node.OutEdges.TryGetValue("rewards", out var rewards) ? rewards.Select(r => new ItemQuantity(content.Items.All.First(i => i.Name == nodeMap[r.TargetId].Name), r.Quantity)).ToArray() : [];

                var reqStats = node.Data.TryGetValue("required_stats", out var rs) && rs is JsonElement rsElem && rsElem.ValueKind == JsonValueKind.Object
                    ? rsElem.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32()) : null;
                var statRews = node.Data.TryGetValue("stat_rewards", out var sr) && sr is JsonElement srElem && srElem.ValueKind == JsonValueKind.Object
                    ? srElem.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32()) : null;

                var questEffects = node.Effects ?? [];
                questDetailDict[quest] = new QuestDetail(int.Parse(node.Data["duration"].ToString() ?? "10"), reqs, rews,
                    Enum.Parse<QuestType>(node.Data.TryGetValue("quest_type", out var qt) ? qt.ToString() ?? "Single" : "Single"),
                    node.Data["primary_stat"].ToString() ?? "Vitality", reqStats, statRews, [.. questEffects],
                    node.Data.TryGetValue("kind", out var kind) ? kind.ToString() : null,
                    node.Data.TryGetValue("story", out var story) ? story.ToString() : null,
                    IsTrue("party"), IsTrue("boss"),
                    node.InEdges.TryGetValue("requires_ability", out var openers) && openers.Count > 0 ? [.. openers.Select(e => abilityKeys[e.TargetId])] : null);

                bool IsTrue(string key) => node.Data.TryGetValue(key, out var value) && value is JsonElement { ValueKind: JsonValueKind.True };
            }
            else if (node.Type == "Refinement" && node.InEdges.TryGetValue("requires_ability", out var abIds) && abIds.Count > 0)
            {
                var abNode = nodeMap[abIds[0].TargetId];
                var ability = content.Abilities.All.First(a => a.Name == abNode.Name);
                if (!refinementDict.ContainsKey(ability))
                    refinementDict[ability] = (node.Data.TryGetValue("primary_stat", out var ps) ? ps.ToString() ?? "Strength" : "Strength", []);

                if (node.OutEdges.TryGetValue("consumes", out var ins) && ins.Count > 0 &&
                    node.OutEdges.TryGetValue("produces", out var outs) && outs.Count > 0)
                {
                    var extras = ins.Count > 1
                        ? ins.Skip(1).Select(c => new ItemQuantity(content.Items.All.First(i => i.Name == nodeMap[c.TargetId].Name), c.Quantity)).ToArray()
                        : null;
                    refinementDict[ability].Recipes[content.Items.All.First(i => i.Name == nodeMap[ins[0].TargetId].Name)] =
                        new Recipe(ins[0].Quantity, content.Items.All.First(i => i.Name == nodeMap[outs[0].TargetId].Name), outs[0].Quantity, extras);
                }
            }
        }
        return (locationList, cadenceList, questDetailDict, questUnlockDict, refinementDict, abilityAugmentsDict);
    }

    private void LoadQuestCadenceUnlocks(List<ContentNode> nodes, Dictionary<string, ContentNode> nodeMap)
    {
        var dict = new Dictionary<Quest, Cadence[]>();
        foreach (var node in nodes.Where(n => n.Type == "Quest" && n.OutEdges.ContainsKey("unlocks_cadence")))
        {
            var quest = content.Quests.All.First(q => q.Name == node.Name);
            dict[quest] = [.. node.OutEdges["unlocks_cadence"].Select(e => content.Cadences.All.First(c => c.Name == nodeMap[e.TargetId].Name))];
        }
        content.QuestToCadenceUnlocks.Load(dict);
    }

    private void LoadStatAugments(List<ContentNode> nodes)
    {
        var dict = new Dictionary<Item, StatAugment[]>();
        foreach (var node in nodes.Where(n => n.Type == "Item"))
        {
            if (!node.Data.TryGetValue("augments", out var augObj) || augObj is not JsonElement augElem || augElem.ValueKind != JsonValueKind.Array)
                continue;
            var item = content.Items.All.FirstOrDefault(x => x.Name == node.Name);
            if (item.Name == null) continue;
            var dtos = JsonSerializer.Deserialize<List<StatAugmentEntryDTO>>(augElem.GetRawText(), _options) ?? [];
            dict[item] = [.. dtos.Select(a => new StatAugment(content.Stats.All.First(s => s.Name == a.Stat), a.ModifierAtFull))];
        }
        content.StatAugments.Load(dict);
    }
}
