using Bunit;
using Microsoft.JSInterop;
using Moq;
using Mythril.Blazor.Components;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>Mountain Crush, Master Slayer and Mass Refine, as the real content defines them.</summary>
[TestClass]
public class TaskBonusTests : BunitTestBase
{
    private Character Owner => ResourceManager.Characters[0];
    private Character Other => ResourceManager.Characters[1];

    [TestInitialize]
    public void UseRealContent()
    {
        ContentLoader.LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        ResourceManager.Initialize();
    }

    private void Give(string cadence, string ability)
    {
        ResourceManager.UnlockAbility(cadence, ability);
        JunctionManager.AssignCadence(Content.Cadences.All.First(c => c.Name == cadence), Owner, ResourceManager.UnlockedAbilities);
    }

    private QuestData Quest(string name)
    {
        var quest = Content.Quests.All.First(q => q.Name == name);
        return new QuestData(quest, Content.QuestDetails[quest]);
    }

    private RefinementData FirstRecipe(string ability)
    {
        var (key, value) = Content.Refinements.ByKey.First(r => r.Key.Name == ability);
        var (input, recipe) = value.Recipes.First();
        return new RefinementData(key, input, recipe, value.PrimaryStat);
    }

    private async Task<Dictionary<string, int>> FinishAsync(QuestData quest, Character hero)
    {
        InventoryManager.Clear();
        await ResourceManager.ReceiveRewards(new QuestProgress(quest, "", 1, hero));
        return GameStore.State.Inventory.ToDictionary();
    }

    [TestMethod]
    public async Task MountainCrush_RaisesMinedMaterials_ButNotGoldOrOtherQuests()
    {
        Give("Geologist", "Mountain Crush");

        Assert.AreEqual(15, (await FinishAsync(Quest("Mine Iron Ore"), Owner))["Iron Ore"]);
        Assert.AreEqual(10, (await FinishAsync(Quest("Mine Iron Ore"), Other))["Iron Ore"], "Only the hero with the cadence.");
        var scrap = await FinishAsync(Quest("Scavenge Scrap"), Owner);
        Assert.AreEqual((3, 50), (scrap["Iron Ore"], scrap["Gold"]));
        Assert.AreEqual(10, (await FinishAsync(Quest("Chop Wood"), Owner))["Log"]);
    }

    [TestMethod]
    public async Task MountainCrush_LeavesOneTimeRewardsAlone()
    {
        Give("Geologist", "Mountain Crush");
        var once = Quest("Mine Iron Ore");
        once = new QuestData(once.Quest, Content.QuestDetails[once.Quest] with { Type = QuestType.Single });
        Assert.AreEqual(10, (await FinishAsync(once, Owner))["Iron Ore"]);
    }

    [TestMethod]
    public async Task MountainCrush_AddsUpWithEssenceHarvest()
    {
        Give("Geologist", "Mountain Crush");
        Give("Mythril Weaver", "Essence Harvest");
        // 25% and 50% of 20, on top of the 20.
        Assert.AreEqual(35, (await FinishAsync(Quest("Shatter the Crystals"), Owner))["Crystal Shards"]);
    }

    [TestMethod]
    public void MasterSlayer_ShortensHuntsOnly()
    {
        Give("Slayer", "Master Slayer");

        Assert.AreEqual(30, ResourceManager.GetTaskDurationSeconds(Quest("Hunt Bats"), Other));
        Assert.AreEqual(23, ResourceManager.GetTaskDurationSeconds(Quest("Hunt Bats"), Owner));
        Assert.AreEqual(ResourceManager.GetTaskDurationSeconds(Quest("Chop Wood"), Other), ResourceManager.GetTaskDurationSeconds(Quest("Chop Wood"), Owner));
    }

    [TestMethod]
    public void MassRefine_MakesThreeBatchesInTheTimeOfTwo_AtFullCost()
    {
        Give("Student", "Refine Fire");
        Give("Mythril Weaver", "Mass Refine");
        var recipe = FirstRecipe("Refine Fire");

        foreach (var (stat, _) in TaskScaling.WorkshopSteps)
        {
            var normal = TaskScaling.GetDurationSeconds(recipe, stat);
            Assert.AreEqual(2 * normal, 3 * TaskBonusService.Shorten(recipe, normal, 50), $"At {stat}.");
        }

        InventoryManager.Add(recipe.InputItem, recipe.Recipe.InputQuantity);
        ResourceManager.StartQuest(recipe, Owner);
        Assert.AreEqual(10, ResourceManager.ActiveQuests.Single().DurationSeconds);
        Assert.AreEqual(0, InventoryManager.GetQuantity(recipe.InputItem));
    }

    /// <summary>Finishes a quest that gives the party something for good.</summary>
    private void Finish(params EffectDefinition[] effects)
    {
        var quest = Content.Quests.All.First(q => q.Name == "Prologue");
        Content.QuestDetails.ByKey[quest] = Content.QuestDetails[quest] with { Effects = effects };
        ResourceManager.RestoreCompletedQuest(quest);
    }

    [TestMethod]
    public async Task PartyBonus_HelpsEveryHero_OnTopOfTheirOwn()
    {
        Give("Slayer", "Master Slayer");
        Give("Geologist", "Mountain Crush");
        Give("Mythril Weaver", "Mass Refine");
        var recipe = FirstRecipe("Refine Fire");
        var road = ResourceManager.GetTravelSeconds(Other, "Greenwood Forest");
        int Seconds(IGameTask task, Character hero) => ResourceManager.GetTaskDurationSeconds(task, hero);
        Assert.AreEqual((23, 30), (Seconds(Quest("Hunt Bats"), Owner), Seconds(Quest("Hunt Bats"), Other)));
        Assert.AreEqual((10, 15), (Seconds(recipe, Owner), Seconds(recipe, Other)));

        Finish(new(EffectType.QuestSpeed, 10, "Hunt"), new(EffectType.MaterialBonus, 25, "Mining"), new(EffectType.WorkshopSpeed, 33), new(EffectType.TravelReduction, 25));

        Assert.AreEqual((21, 27), (Seconds(Quest("Hunt Bats"), Owner), Seconds(Quest("Hunt Bats"), Other)));
        Assert.AreEqual((8, 12), (Seconds(recipe, Owner), Seconds(recipe, Other)));
        Assert.AreEqual((int)Math.Ceiling(road * 0.75), ResourceManager.GetTravelSeconds(Other, "Greenwood Forest"));
        Assert.AreEqual(18, (await FinishAsync(Quest("Mine Iron Ore"), Owner))["Iron Ore"]);
        Assert.AreEqual(13, (await FinishAsync(Quest("Mine Iron Ore"), Other))["Iron Ore"]);
        Assert.AreEqual(10, (await FinishAsync(Quest("Chop Wood"), Other))["Log"], "It isn't mining.");
        Assert.Contains("Everyone: 10% sooner since Prologue", ResourceManager.DescribeBonuses(Quest("Hunt Bats")));
        Assert.Contains("Everyone: 25% more materials since Prologue", ResourceManager.DescribeBonuses(Quest("Mine Iron Ore")));
    }

    [TestMethod]
    [DataRow("Tune the Smith's Hammer", "25% more materials from mining quests", "Mine Iron Ore")]
    [DataRow("Tune the Hunters' Horn", "hunt quests take 10% less time", "Hunt Bats")]
    [DataRow("Tune the Mill Wheel", "33% more workshop batches in the same time", null)]
    [DataRow("Tune the Road Stones", "travel takes 25% less time", null)]
    [DataRow("Tune the Gatherers' Baskets", "25% more materials from gathering quests", "Chop Wood")]
    [DataRow("Tune the Scribes' Lamps", "study quests take 20% less time", "Archive Sifting")]
    public void VillageOffer_SaysWhatItGives_AndGivesItToEveryone(string offer, string text, string? helped)
    {
        var quest = Quest(offer);
        var card = RenderComponent<Mythril.Blazor.World.QuestDetails>(p => p.Add(c => c.Quest, quest));
        Assert.Contains(text, card.Find("[data-testid='quest-party-bonus']").TextContent);
        Assert.AreEqual(1, quest.Requirements.Single(r => r.Item.Name == "Tuning Fork").Quantity);

        var task = helped is null ? (IGameTask)FirstRecipe("Refine Fire") : Quest(helped);
        var road = ResourceManager.GetTravelSeconds(Other, "Greenwood Forest");
        ResourceManager.RestoreCompletedQuest(quest.Quest);
        if (offer == "Tune the Road Stones") Assert.IsLessThan(road, ResourceManager.GetTravelSeconds(Other, "Greenwood Forest"));
        else Assert.Contains(n => n.StartsWith("Everyone: ") && n.EndsWith("since " + offer), ResourceManager.DescribeBonuses(task));
    }

    [TestMethod]
    public void EveryTuningFork_HasAnOffer_AndIsFoundFromTheGoalsList()
    {
        var details = Content.QuestDetails.ByKey;
        var givers = details.Where(d => d.Value.Rewards.Any(r => r.Item.Name == "Tuning Fork")).Select(d => d.Key).ToList();
        Assert.HasCount(6, givers);
        Assert.HasCount(6, details.Values.Where(d => d.Requirements.Any(r => r.Item.Name == "Tuning Fork")).ToList());

        ResourceManager.UnlockAbility("Recruit", "J-Str");
        foreach (var name in new[] { "Prologue", "Help Around the Village", "Visit Starting Town", "Learn about Greenwood Forest", "Learn about the Mines", "Hunt Goblins", "Scatter the Goblin Camp" })
            ResourceManager.RestoreCompletedQuest(Quest(name).Quest);
        Assert.Contains(g => g.Goal.Task.Name == "Trail the Goblins North" && g.Place == "Greenwood Forest", ResourceManager.GetOpenGoals());
        var source = ResourceManager.GetSources("Tuning Fork").Single();
        Assert.AreEqual(("Trail the Goblins North", "Greenwood Forest", 1), (source.Task.Name, source.Place, source.Quantity));

        ResourceManager.RestoreCompletedQuest(Quest("Trail the Goblins North").Quest);
        Assert.HasCount(3, ResourceManager.GetOpenGoals().Where(g => g.Goal.Task.Name.StartsWith("Tune the ")).ToList());
    }

    [TestMethod]
    public void PartyBonus_ComesOnlyWithTheFinishedQuest()
    {
        var quest = Content.Quests.All.First(q => q.Name == "Prologue");
        Content.QuestDetails.ByKey[quest] = Content.QuestDetails[quest] with { Effects = [new(EffectType.QuestSpeed, 10, "Hunt")] };
        Assert.AreEqual(30, ResourceManager.GetTaskDurationSeconds(Quest("Hunt Bats"), Other));
    }

    [TestMethod]
    public void QuestThatWaitsForAnAbility_OpensWithTheFirstOfThem()
    {
        var graph = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(RepoPaths.ContentGraph))!.AsArray();
        graph.Single(n => (string?)n!["id"] == "quest_prologue")!["in_edges"]!["requires_ability"] = new System.Text.Json.Nodes.JsonArray("ability_recruit_j_str", "ability_apprentice_j_str");
        ContentLoader.LoadFromGraphJson(graph.ToJsonString());
        ResourceManager.Initialize();
        bool IsShown() => ResourceManager.UsableLocations.Any(l => l.Quests.Any(q => q.Name == "Prologue"));

        Assert.IsFalse(IsShown());
        Assert.Contains("Recruit:J-Str", new PathfindingService(Content).GetPrerequisitePath("Prologue", [], []));
        ResourceManager.UnlockAbility("Apprentice", "J-Str");
        Assert.IsTrue(IsShown());
    }

    [TestMethod]
    public void Bonus_NeedsTheEquippedCadence()
    {
        ResourceManager.UnlockAbility("Slayer", "Master Slayer");
        Assert.AreEqual(30, ResourceManager.GetTaskDurationSeconds(Quest("Hunt Bats"), Owner));
        Assert.IsEmpty(ResourceManager.DescribeBonuses(Quest("Hunt Bats")));
    }

    [TestMethod]
    public void WorldScreen_ShowsTheBonusBeforeAssigning()
    {
        Give("Slayer", "Master Slayer");
        ResourceManager.RestoreCompletedQuest(Content.Quests.All.First(q => q.Name == "Learn about the Mines"));
        JSRuntimeMock.Setup(j => j.InvokeAsync<IJSObjectReference>("import", It.IsAny<object?[]>())).ReturnsAsync(new Mock<IJSObjectReference>().Object);

        var screen = RenderComponent<WorldScreen>();
        screen.Find("[data-testid='world-open-locations']").Click();
        screen.Find("[data-testid='world-list-forgotten-mines']").Click();

        var hunt = screen.Find("[data-testid='world-quest-hunt-bats']").TextContent;
        Assert.Contains("hunt, repeats", hunt);
        Assert.Contains("23 s for your fastest hero", hunt);
        Assert.Contains($"{ResourceManager.GetHeroName(Owner)}: 23 s with Master Slayer", hunt);
    }

    private void Raise(Character hero, string stat, int to) =>
        GameStore.Dispatch(new AddStatBoostAction(hero.Name, stat, to - JunctionManager.GetStatValue(hero, stat)));

    private AngleSharp.Dom.IElement NeedsOf(string quest) =>
        RenderComponent<Mythril.Blazor.World.QuestDetails>(p => p.Add(d => d.Quest, Quest(quest))).Find("[data-testid='quest-needs']");

    // A pin and the quest itself have to agree on what is missing.
    private IEnumerable<GoalNeed> PinnedStats(string quest) => ResourceManager.GetNeeds(Quest(quest)).Where(n => n.Hero is not null);

    [TestMethod]
    public void Needs_CountBastion_LikeTheQuestItself()
    {
        Give("The Sentinel", "Bastion");
        Raise(Owner, "Vitality", 72); // 80 less a tenth

        Assert.IsTrue(ResourceManager.MeetsRequirements(Quest("Open the Locked Wing"), Owner));
        var needs = NeedsOf("Open the Locked Wing").TextContent;
        Assert.Contains("72 Vitality", needs);
        Assert.DoesNotContain("your best is", needs);
        Assert.AreEqual(new GoalNeed("Vitality", 72, 72, Owner), PinnedStats("Open the Locked Wing").Single());
    }

    [TestMethod]
    public void Needs_SayWhenOneHeroMustHaveEveryStat()
    {
        Raise(Owner, "Speed", 200);
        Raise(Other, "Spirit", 130);
        Assert.Contains("all on one hero", NeedsOf("Step Through").TextContent);
        Assert.IsFalse(PinnedStats("Step Through").All(n => n.IsMet));

        Raise(Owner, "Spirit", 130);
        Assert.DoesNotContain("all on one hero", NeedsOf("Step Through").TextContent);
        Assert.IsTrue(PinnedStats("Step Through").All(n => n.IsMet && n.Hero == Owner));
    }

    [TestMethod]
    public void Cards_ShowTheBonusBeforeAssigning()
    {
        Give("Slayer", "Master Slayer");
        Give("Geologist", "Mountain Crush");
        Give("Mythril Weaver", "Mass Refine");
        Give("Student", "Refine Fire");

        var hunt = RenderComponent<QuestCard>(p => p.Add(x => x.QuestData, Quest("Hunt Bats")));
        Assert.AreEqual("Hunt", hunt.Find("[data-testid='quest-kind']").TextContent);
        Assert.AreEqual("23 s", hunt.Find("[data-testid='quest-duration']").TextContent);
        Assert.AreEqual($"{ResourceManager.GetHeroName(Owner)}: 23 s with Master Slayer", hunt.Find("[data-testid='hero-bonus']").TextContent);

        var mine = RenderComponent<QuestCard>(p => p.Add(x => x.QuestData, Quest("Scavenge Scrap")));
        Assert.AreEqual($"{ResourceManager.GetHeroName(Owner)}: 3 Iron Ore, 50 Gold with Mountain Crush", mine.Find("[data-testid='hero-bonus']").TextContent);

        var craft = RenderComponent<RefinementCard>(p => p.Add(x => x.Refinement, FirstRecipe("Refine Fire")));
        Assert.AreEqual("10 s", craft.Find("[data-testid='refinement-duration']").TextContent);
        Assert.AreEqual($"{ResourceManager.GetHeroName(Owner)}: 10 s with Mass Refine", craft.Find("[data-testid='hero-bonus']").TextContent);
    }
}
