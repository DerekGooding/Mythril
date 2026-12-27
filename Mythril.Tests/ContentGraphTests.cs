using System.Text.Json;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>Rules that content_graph.json must follow. The format is described in docs/content-format.md.</summary>
[TestClass]
public class ContentGraphTests
{
    private static readonly JsonElement[] _nodes =
        [.. JsonDocument.Parse(File.ReadAllText(RepoPaths.ContentGraph)).RootElement.EnumerateArray()];

    private static readonly HashSet<string> _statNames = [.. OfType("Stat").Select(Name)];

    private static IEnumerable<JsonElement> OfType(string type) => _nodes.Where(n => n.GetProperty("type").GetString() == type);
    private static string Id(JsonElement node) => node.GetProperty("id").GetString()!;
    private static string Name(JsonElement node) => node.GetProperty("name").GetString()!;

    private static List<JsonElement> Edges(JsonElement node, string direction, string relation) =>
        node.GetProperty(direction).TryGetProperty(relation, out var edges) ? [.. edges.EnumerateArray()] : [];

    // Incoming edges may be plain ids; every other edge is an object with a targetId.
    private static string Target(JsonElement edge) =>
        (edge.ValueKind == JsonValueKind.String ? edge : edge.GetProperty("targetId")).GetString()!;

    private static void AssertNone(IEnumerable<string> problems)
    {
        var list = problems.ToList();
        Assert.IsEmpty(list, string.Join(Environment.NewLine, list));
    }

    [TestMethod]
    public void NodeIds_AreUnique() =>
        AssertNone(_nodes.GroupBy(Id).Where(g => g.Count() > 1).Select(g => $"Duplicate id: {g.Key}"));

    [TestMethod]
    public void Edges_PointToExistingNodes()
    {
        var ids = _nodes.Select(Id).ToHashSet();
        AssertNone(
            from node in _nodes
            from direction in new[] { "in_edges", "out_edges" }
            from relation in node.GetProperty(direction).EnumerateObject()
            from edge in relation.Value.EnumerateArray()
            where !ids.Contains(Target(edge))
            select $"{Id(node)} {relation.Name} -> {Target(edge)} does not exist");
    }

    [TestMethod]
    public void Items_HaveDescriptionAndKnownType() =>
        AssertNone(OfType("Item")
            .Where(i => string.IsNullOrWhiteSpace(i.GetProperty("data").GetProperty("description").GetString())
                || !Enum.IsDefined(typeof(ItemType), i.GetProperty("data").GetProperty("item_type").GetString()!))
            .Select(i => $"{Id(i)} needs a description and a valid item_type"));

    [TestMethod]
    public void Spells_HaveStatAugments() =>
        AssertNone(OfType("Item")
            .Where(i => i.GetProperty("data").GetProperty("item_type").GetString() == nameof(ItemType.Spell)
                && (!i.GetProperty("data").TryGetProperty("augments", out var augments) || augments.GetArrayLength() == 0))
            .Select(i => $"{Id(i)} is a spell but has no augments, so junctioning it would do nothing"));

    [TestMethod]
    public void Quests_UseKnownStats() =>
        AssertNone(
            from quest in OfType("Quest")
            let data = quest.GetProperty("data")
            from stat in StatKeys(data, "required_stats")
                .Concat(StatKeys(data, "stat_rewards"))
                .Append(data.GetProperty("primary_stat").GetString()!)
            where !_statNames.Contains(stat)
            select $"{Id(quest)} uses unknown stat {stat}");

    // An ability for a kind of quest that doesn't exist would do nothing, without an error.
    [TestMethod]
    public void QuestBonuses_AreForAKindThatQuestsHave()
    {
        var kinds = OfType("Quest").Where(q => q.GetProperty("data").TryGetProperty("kind", out _))
            .Select(q => q.GetProperty("data").GetProperty("kind").GetString()!).ToHashSet();
        AssertNone(
            from ability in OfType("Ability")
            where ability.TryGetProperty("effects", out _)
            from effect in ability.GetProperty("effects").EnumerateArray()
            where effect.GetProperty("Type").GetString() is nameof(EffectType.QuestSpeed) or nameof(EffectType.MaterialBonus)
            let target = effect.TryGetProperty("Target", out var t) ? t.GetString() : null
            where target == null || !kinds.Contains(target)
            select $"{Id(ability)} helps with \"{target}\", which no quest is");
    }

    private static IEnumerable<string> StatKeys(JsonElement data, string property) =>
        data.TryGetProperty(property, out var stats) && stats.ValueKind == JsonValueKind.Object
            ? stats.EnumerateObject().Select(s => s.Name)
            : [];

    [TestMethod]
    public void Quests_BelongToExactlyOneLocation()
    {
        var placements = OfType("Location")
            .SelectMany(l => Edges(l, "out_edges", "contains"))
            .CountBy(Target)
            .ToDictionary();
        AssertNone(OfType("Quest")
            .Where(q => placements.GetValueOrDefault(Id(q)) != 1)
            .Select(q => $"{Id(q)} is in {placements.GetValueOrDefault(Id(q))} locations"));
    }

    [TestMethod]
    public void Locations_ExceptVillage_AreGatedByAQuest() =>
        AssertNone(OfType("Location")
            .Where(l => Name(l) != "Village" && Edges(l, "in_edges", "requires_quest").Count == 0)
            .Select(l => $"{Id(l)} is not gated by a quest"));

    [TestMethod]
    public void Prologue_IsTheOnlyStartingQuest_AndGivesStartingGold()
    {
        var gated = OfType("Location")
            .Where(l => Edges(l, "in_edges", "requires_quest").Count > 0)
            .SelectMany(l => Edges(l, "out_edges", "contains").Select(Target))
            .ToHashSet();
        var roots = OfType("Quest")
            .Where(q => Edges(q, "in_edges", "requires_quest").Count == 0 && !gated.Contains(Id(q)))
            .ToList();

        Assert.AreEqual("Prologue", string.Join(", ", roots.Select(Name)));
        var gold = Edges(roots[0], "out_edges", "rewards").Single(r => Target(r) == "item_gold");
        Assert.IsGreaterThanOrEqualTo(100, gold.GetProperty("quantity").GetInt32());
    }

    // The loader keys recipes by ability and first input, so a second match would silently replace the first.
    [TestMethod]
    public void Recipes_DoNotOverwriteEachOther() =>
        AssertNone(OfType("Refinement")
            .GroupBy(r => (Target(Edges(r, "in_edges", "requires_ability")[0]), Target(Edges(r, "out_edges", "consumes")[0])))
            .Where(g => g.Count() > 1)
            .Select(g => $"{string.Join(" and ", g.Select(Id))} share an ability and first input"));

    // The game reads these thresholds from HiddenCadenceRules; the graph repeats them.
    [TestMethod]
    public void HiddenCadences_MatchTheRulesInCode()
    {
        var statById = OfType("Stat").ToDictionary(Id, Name);
        var inGraph = OfType("Cadence")
            .Where(c => Edges(c, "in_edges", "requires_stat").Count > 0)
            .Select(c => $"{Name(c)}: " + string.Join(", ", Edges(c, "in_edges", "requires_stat")
                .Select(e => $"{statById[Target(e)]} {e.GetProperty("quantity").GetInt32()}").Order()))
            .Order().ToList();
        var inCode = HiddenCadenceRules.All
            .Select(r => $"{r.CadenceName}: " + string.Join(", ", r.Requirements.Select(q => $"{q.StatName} {q.MinValue}").Order()))
            .Order().ToList();

        CollectionAssert.AreEqual(inCode, inGraph);
    }
}
