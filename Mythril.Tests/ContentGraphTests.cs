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
            from ability in OfType("Ability").Concat(OfType("Quest"))
            where ability.TryGetProperty("effects", out _)
            from effect in ability.GetProperty("effects").EnumerateArray()
            where effect.GetProperty("Type").GetString() is nameof(EffectType.QuestSpeed) or nameof(EffectType.MaterialBonus)
            let target = effect.TryGetProperty("Target", out var t) ? t.GetString() : null
            where target == null || !kinds.Contains(target)
            select $"{Id(ability)} helps with \"{target}\", which no quest is");
    }

    [TestMethod]
    public void QuestEffects_AreThoseThatHelpTheWholeParty()
    {
        string[] known = [nameof(EffectType.QuestSpeed), nameof(EffectType.MaterialBonus), nameof(EffectType.WorkshopSpeed), nameof(EffectType.TravelReduction)];
        AssertNone(
            from quest in OfType("Quest")
            where quest.TryGetProperty("effects", out _)
            from effect in quest.GetProperty("effects").EnumerateArray()
            where !known.Contains(effect.GetProperty("Type").GetString()) || quest.GetProperty("data").GetProperty("quest_type").GetString() != nameof(QuestType.Single)
            select $"{Id(quest)} has the effect {effect}, which does nothing or comes from work that repeats");
    }

    private static IEnumerable<string> StatKeys(JsonElement data, string property) =>
        data.TryGetProperty(property, out var stats) && stats.ValueKind == JsonValueKind.Object
            ? stats.EnumerateObject().Select(s => s.Name)
            : [];

    [TestMethod]
    public void OneTimeQuests_TellSomething_InOneOrTwoShortSentences() =>
        AssertNone(
            from quest in OfType("Quest")
            let story = quest.GetProperty("data").TryGetProperty("story", out var s) ? s.GetString()! : ""
            where quest.GetProperty("data").GetProperty("quest_type").GetString() is nameof(QuestType.Single) or nameof(QuestType.Unlock) || story != ""
            where story.Length is < 20 or > 200 || !story.EndsWith('.')
            select $"{Id(quest)} needs a story of 20 to 200 characters, and has {story.Length}");

    [TestMethod]
    public void PartyQuests_AreDoneOnce_AndHaveOneStatForEachHero()
    {
        var parties = OfType("Quest").Where(q => q.GetProperty("data").TryGetProperty("party", out _)).ToList();
        Assert.IsNotEmpty(parties);
        AssertNone(parties.Where(q => q.GetProperty("data").GetProperty("quest_type").GetString() != nameof(QuestType.Single)).Select(q => $"{Id(q)} can be repeated"));
        AssertNone(parties.Where(q => q.GetProperty("data").GetProperty("required_stats").EnumerateObject().Count() != PartyQuests.Size)
            .Select(q => $"{Id(q)} doesn't require {PartyQuests.Size} stats"));
    }

    // The simulator doesn't do them, so the pacing would no longer hold.
    [TestMethod]
    public void SurgeQuests_AreABonus_ThatNothingNeeds()
    {
        var surges = OfType("Quest").Where(q => q.GetProperty("data").GetProperty("quest_type").GetString() == nameof(QuestType.Surge)).ToList();
        var ids = surges.Select(Id).ToHashSet();
        AssertNone(
            from node in _nodes
            from edge in Edges(node, "in_edges", "requires_quest")
            where ids.Contains(Target(edge))
            select $"{Id(node)} needs {Target(edge)}");
        AssertNone(surges.Where(s => Edges(s, "out_edges", "unlocks_cadence").Count > 0).Select(s => $"{Id(s)} unlocks a cadence"));

        var found = _nodes.Where(n => !ids.Contains(Id(n))).SelectMany(n => Edges(n, "out_edges", "rewards").Concat(Edges(n, "out_edges", "produces"))).Select(Target).ToHashSet();
        AssertNone(
            from surge in surges
            from reward in Edges(surge, "out_edges", "rewards")
            where !found.Contains(Target(reward))
            select $"{Id(surge)} is the only source of {Target(reward)}");
    }

    // Players name the heroes, so a text can't. Nobody else in the story has a name that could be mixed up with theirs.
    [TestMethod]
    public void Texts_DoNotNameTheHeroes()
    {
        string[] names = ["Protagonist", "Wifu", "Himbo", .. new[] { "Protagonist", "Wifu", "Himbo" }.Select(HeroNames.GetDefault)];
        AssertNone(
            from node in _nodes
            from word in node.GetProperty("data").GetRawText().Split(' ', '"', '.', ',', '\'')
            where names.Contains(word)
            select $"{Id(node)} says {word}");
    }

    [TestMethod]
    public void Acts_OpenAndClose_WithAFewShortLines()
    {
        Assert.AreNotEqual(0, OfType("Act").Count());
        AssertNone(
            from act in OfType("Act")
            from part in new[] { "opening", "closing" }
            let lines = act.GetProperty("data").GetProperty(part).EnumerateArray().Select(l => l.GetString()!).ToList()
            where lines.Count is < 1 or > 4 || lines.Any(l => l.Length is 0 or > 120)
            select $"{Id(act)} needs one to four lines for its {part}");
    }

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

    [TestMethod]
    public void HiddenCadences_AreDiscoveredAtTheirThresholds()
    {
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));

        string At(int strength, int speed) => string.Join(", ", content.HiddenCadences.GetEligible(s => s switch { "Strength" => strength, "Speed" => speed, _ => 10 }).Order());

        Assert.AreEqual("", At(59, 59));
        Assert.AreEqual("Geologist", At(60, 59));
        Assert.AreEqual("Geologist, Tide-Caller", At(99, 100));
        Assert.AreEqual("Geologist, Slayer, Tide-Caller", At(100, 100));
    }

    // Nobody could get one that has neither, and the game wouldn't say so.
    [TestMethod]
    public void Cadences_AreGivenByAQuestOrFoundByStats()
    {
        var given = OfType("Quest").SelectMany(q => Edges(q, "out_edges", "unlocks_cadence")).Select(Target).ToHashSet();
        AssertNone(OfType("Cadence")
            .Where(c => !given.Contains(Id(c)) && !Edges(c, "in_edges", "requires_stat").Any(e => e.GetProperty("quantity").GetInt32() > TaskScaling.BaseStat))
            .Select(c => $"{Id(c)} can't be unlocked"));
    }

    // Otherwise a save with that name could mean either of two things.
    [TestMethod]
    public void FormerNames_AreNotInUse()
    {
        string[] FormerOf(JsonElement node) => node.TryGetProperty("former_names", out var names) ? [.. names.EnumerateArray().Select(n => n.GetString()!)] : [];
        // Cadences may share the name of an ability, so an ability is only compared with those of the same cadence.
        var cadenceOf = OfType("Cadence").SelectMany(c => Edges(c, "out_edges", "provides_ability").Select(e => (Ability: Target(e), Cadence: Id(c)))).ToDictionary(x => x.Ability, x => x.Cadence);
        AssertNone(_nodes
            .SelectMany(n => FormerOf(n).Append(Name(n)).Select(name => (Type: n.GetProperty("type").GetString(), Cadence: cadenceOf.GetValueOrDefault(Id(n)), Name: name)))
            .GroupBy(n => n).Where(g => g.Count() > 1 && _nodes.Any(n => FormerOf(n).Contains(g.Key.Name)))
            .Select(g => $"{g.Key.Type} name used twice: {g.Key.Name}"));
        // The code refers to these by name.
        AssertNone(_nodes.Where(n => FormerOf(n).Length > 0 && (n.GetProperty("type").GetString() == "Stat" || FormerOf(n).Any(f => f.StartsWith("J-"))))
            .Select(n => $"{Id(n)} can't be renamed"));
    }

    [TestMethod]
    public void Locations_AreAllConnectedByRoads()
    {
        var roads = OfType("Location").SelectMany(l => Edges(l, "out_edges", "leads_to").Select(e => (From: Id(l), To: Target(e), Seconds: e.GetProperty("quantity").GetInt32()))).ToList();
        AssertNone(roads.Where(r => r.Seconds < 1).Select(r => $"{r.From} to {r.To} takes no time"));

        var reached = new HashSet<string> { "location_village" };
        while (roads.Any(r => reached.Contains(r.From) != reached.Contains(r.To)))
            foreach (var (from, to, _) in roads.Where(r => reached.Contains(r.From) || reached.Contains(r.To)).ToList()) reached.UnionWith([from, to]);
        AssertNone(OfType("Location").Select(Id).Except(reached).Select(l => $"No road leads to {l}"));
    }

    [TestMethod]
    public void MapPlaces_HaveBothLayoutsAndRoomForThreeHeroes()
    {
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        var onMap = content.Locations.All.Where(l => l.Map != null).ToList();

        Assert.IsNotEmpty(onMap);
        foreach (var location in onMap)
        {
            CollectionAssert.AreEquivalent(new[] { "landscape", "portrait" }, location.Map!.Keys.ToList(), location.Name);
            Assert.IsTrue(location.Map.Values.All(p => p.Road > 0 && p.Spots.Length == 3 && p.Spots.All(s => s.Length == 2)), location.Name);
        }
    }
}
