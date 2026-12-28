using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.JSInterop;
using Moq;
using Mythril.Blazor.Services;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>Loads a save after all content that can be renamed was. Nothing may be lost.</summary>
[TestClass]
public class RenamedContentTests
{
    private const string Prefix = "New ";
    private static readonly string[] _renamedTypes = ["Item", "Quest", "Cadence", "Location", "Ability"];

    private static string RenameEverything(string graph)
    {
        var nodes = JsonNode.Parse(graph)!.AsArray();
        foreach (var node in nodes)
        {
            var name = (string)node!["name"]!;
            if (!_renamedTypes.Contains((string)node["type"]!) || name.StartsWith("J-")) continue;
            node["name"] = Prefix + name;
            node["former_names"] = new JsonArray([.. node["former_names"]?.AsArray().Select(n => (JsonNode)(string)n!) ?? [], "An even older " + name, name]);
        }
        return nodes.ToJsonString();
    }

    private static async Task<(TestEngine Game, Func<Task<string>> Save)> LoadAsync(string graph, string save)
    {
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(graph);
        var game = TestEngineFactory.Create(content);
        var stored = save;
        var js = new Mock<IJSRuntime>();
        js.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>())).ReturnsAsync(() => stored);
        js.Setup(j => j.InvokeAsync<Microsoft.JSInterop.Infrastructure.IJSVoidResult>("localStorage.setItem", It.IsAny<object?[]>()))
            .Callback<string, object?[]>((_, args) => stored = (string)args[1]!)
            .ReturnsAsync(Mock.Of<Microsoft.JSInterop.Infrastructure.IJSVoidResult>());
        var persistence = new PersistenceService(js.Object, game.Resources, game.Store, content);
        await persistence.LoadAsync();
        return (game, async () => { await persistence.SaveAsync(); return stored; });
    }

    /// <summary>An old save that also has one task of each kind, and something in every list of names.</summary>
    private static string CreateSave(string file)
    {
        var save = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(Path.Combine(RepoPaths.Root, "Mythril.Tests", "Saves", file)))!;
        save.LastSaveTime = DateTime.Now.AddDays(1); // No time has passed, so both games stay the same.
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        var (ability, refinement) = content.Refinements.ByKey.First();
        var (input, recipe) = refinement.Recipes.First();
        var recipeName = new RefinementData(ability, input, recipe).Name;
        QuestProgressDTO Task(string type, string item) => new() { ItemType = type, ItemName = item, CharacterName = "Himbo", DurationSeconds = 1000, SlotIndex = save.ActiveQuests.Count };
        save.ActiveQuests.Add(Task("Quest", "Hunt Bats"));
        save.ActiveQuests.Add(Task("Refinement", recipeName));
        var research = Task("CadenceUnlock", "Riftstep");
        research.AbilityName = "Mythril Weaver";
        save.ActiveQuests.Add(research);
        var travel = Task("Travel", "Travel to Void Rift");
        (travel.OriginLocation, travel.DestinationLocation, travel.PendingQuestName) = ("Village", "Void Rift", "Spirit Walk");
        save.ActiveQuests.Add(travel);

        save.PinnedItems = ["Gold"];
        save.StarredRecipes = [recipeName];
        save.SeenContent = ["workshop", "loc:Village", "quest:Hunt Bats", "cadence:Slayer", "ability:Slayer:Master Slayer", "story:Prologue", "act:The Quiet Forge", "act-end:The Quiet Forge"];
        save.SurgeRecharge = new() { ["Hunt Bats"] = 1500 };
        save.PinnedGoals = ["quest:Hunt Bats", "ability:Slayer:Master Slayer"];
        save.StoryOrder = ["Visit Starting Town", "Prologue"];
        save.LastFinishedActivities = new() { ["Wifu_0"] = "Hunt Bats", ["Wifu_1"] = recipeName, ["Wifu_2"] = null };
        save.CharacterLocations["Wifu"] = "Crystal Peaks";
        return JsonSerializer.Serialize(save);
    }

    // Everything the two games could tell apart, with the new names turned back into the old ones.
    private static string Describe(TestEngine game)
    {
        var s = game.Store.State;
        var recipes = string.Join('\n', s.ActiveQuests.Select(q => $"{q.Item.GetType().Name} {q.Name} {(q.Item as CadenceUnlock?)?.CadenceName} {(q.Item as TravelTask)?.OriginLocation} {(q.Item as TravelTask)?.PendingQuest?.Name} {q.DurationSeconds} {q.Character.Name}/{q.SlotIndex}"));
        string List(IEnumerable<string> names) => string.Join(", ", names.Select(n => n.Replace(Prefix, "")).Order(StringComparer.Ordinal));
        return string.Join('\n',
            List(s.Inventory.Select(i => $"{i.Key} {i.Value}")), List(s.PinnedItems), List(s.UnlockedCadenceNames), List(s.UnlockedAbilities),
            List(s.CompletedQuests), List(s.UnlockedLocationNames), List(s.StarredRecipes), List(s.SeenContent), List(s.PinnedGoals), List(s.SurgeRecharge.Select(c => $"{c.Key} {Math.Ceiling(c.Value / 60)}")), string.Join(", ", s.StoryOrder).Replace(Prefix, ""),
            List(s.AssignedCadences.Select(c => $"{c.Key} {c.Value}")), List(s.Junctions.Select(j => $"{j.Character.Name} {j.Stat.Name} {j.Magic.Name}")),
            List(s.CharacterLocations.Select(l => $"{l.Key} {l.Value}")), List(s.LastFinishedActivity.Select(a => $"{a.Key} {a.Value}")),
            recipes.Replace(Prefix, ""));
    }

    private static async Task AssertSameAsync(string save, string renamedSave)
    {
        var graph = File.ReadAllText(RepoPaths.ContentGraph);
        var (before, _) = await LoadAsync(graph, save);
        var (after, saveAgain) = await LoadAsync(RenameEverything(graph), renamedSave);

        Assert.HasCount(before.Store.State.ActiveQuests.Count, after.Store.State.ActiveQuests);
        Assert.IsTrue(after.Store.State.ActiveQuests.All(q => q.Name.Contains(Prefix)));
        Assert.IsTrue(after.Store.State.Inventory.Keys.Concat(after.Store.State.CompletedQuests).All(n => n.StartsWith(Prefix)));
        Assert.AreEqual(Describe(before), Describe(after));

        // The next save has the new names, and loads just as well.
        var (again, _) = await LoadAsync(RenameEverything(graph), await saveAgain());
        Assert.AreEqual(Describe(before), Describe(again));
    }

    [TestMethod]
    [DataRow("mid-game.json")]
    [DataRow("end-game.json")]
    public async Task OldSave_KeepsEverything(string file)
    {
        var save = CreateSave(file);
        await AssertSameAsync(save, save);
    }

    [TestMethod]
    public async Task ItemsThatBecameOne_AreAddedUp()
    {
        var graph = JsonNode.Parse(File.ReadAllText(RepoPaths.ContentGraph))!.AsArray();
        graph.First(n => (string)n!["id"]! == "item_gold")!["former_names"] = new JsonArray("Coins");
        var save = JsonSerializer.Serialize(new SaveData { Inventory = new() { ["Gold"] = 5, ["Coins"] = 7 }, LastSaveTime = DateTime.Now });

        var (game, _) = await LoadAsync(graph.ToJsonString(), save);
        Assert.AreEqual(12, game.Store.State.Inventory["Gold"]);
    }

    [TestMethod]
    public void Ability_SharedByTwoCadences_CanBeRenamedInOne()
    {
        var graph = JsonNode.Parse(File.ReadAllText(RepoPaths.ContentGraph))!.AsArray();
        var ability = graph.First(n => (string)n!["id"]! == "ability_arcanist_refine_ice")!;
        (ability["name"], ability["former_names"]) = ("Freeze", new JsonArray("Refine Ice"));
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(graph.ToJsonString());

        Assert.AreEqual("Arcanist:Freeze", content.FormerNames.GetCurrent("Ability", "Arcanist:Refine Ice"));
        Assert.AreEqual("Tide-Caller:Refine Ice", content.FormerNames.GetCurrent("Ability", "Tide-Caller:Refine Ice"));
    }
}
