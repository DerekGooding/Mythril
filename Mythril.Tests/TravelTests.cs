using Bunit;
using Microsoft.JSInterop;
using Moq;
using Mythril.Blazor.Components;
using Mythril.Blazor.Services;
using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class TravelTests : BunitTestBase
{
    private static readonly TravelRoutes _routes = LoadRoutes();

    private static TravelRoutes LoadRoutes()
    {
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        return content.TravelRoutes;
    }

    [TestMethod]
    public void TravelRoutes_ShortestPaths_AndFallback()
    {
        Assert.AreEqual(0, _routes.GetSeconds("Village", "Village"));
        Assert.AreEqual(10, _routes.GetSeconds("Village", "Greenwood Forest"));
        Assert.AreEqual(45, _routes.GetSeconds("Village", "Void Rift"));
        Assert.AreEqual(45, _routes.GetSeconds("Void Rift", "Village"), "Roads go both ways.");
        Assert.AreEqual(32, _routes.GetSeconds("Greenwood Forest", "Tidal Caverns"));
        Assert.AreEqual(10, _routes.GetSeconds("Starting Area", "Forest"));
    }

    [TestMethod]
    public void TravelService_MobilityAbilities_ApplyCorrectReductions()
    {
        var deepDive = new Cadence("Tide-Caller", "Water", [
            new CadenceUnlock("Tide-Caller", new CadenceAbility("Deep Dive", "") { Effects = [new EffectDefinition(EffectType.TravelReduction, 75, "Water")] }, [], "Speed")
        ]);
        var wayfinder = new Cadence("Student", "Overland", [
            new CadenceUnlock("Student", new CadenceAbility("Wayfinder", "") { Effects = [new EffectDefinition(EffectType.TravelReduction, 50)] }, [], "Speed")
        ]);
        var riftstep = new Cadence("Mythril Weaver", "Instant", [
            new CadenceUnlock("Mythril Weaver", new CadenceAbility("Riftstep", "") { Effects = [new EffectDefinition(EffectType.TravelReduction, 100)] }, [], "Magic")
        ]);

        var unlocked = new HashSet<string> { "Tide-Caller:Deep Dive" };
        // Village -> Tidal Caverns is 22s; 75% off => ceil(5.5) = 6s for Water biome
        Assert.AreEqual(6, TravelService.GetTravelSeconds(_routes, "Village", "Tidal Caverns", "Village", "Water", [deepDive], unlocked));
        // Village -> Greenwood Forest (Forest biome): Deep Dive does NOT apply
        Assert.AreEqual(10, TravelService.GetTravelSeconds(_routes, "Village", "Greenwood Forest", "Village", "Forest", [deepDive], unlocked));

        // Wayfinder halves overland travel (45s -> ceil(22.5) = 23s)
        unlocked.Add("Student:Wayfinder");
        Assert.AreEqual(23, TravelService.GetTravelSeconds(_routes, "Village", "Void Rift", "Village", "Void", [wayfinder], unlocked));

        // Riftstep grants instant 0s teleport
        unlocked.Add("Mythril Weaver:Riftstep");
        Assert.AreEqual(0, TravelService.GetTravelSeconds(_routes, "Village", "Void Rift", "Village", "Void", [riftstep], unlocked));
    }

    [TestMethod]
    public void TravelTask_SpeedStatDoesNotReduceTravelDuration()
    {
        var hero = ResourceManager.Characters[0];
        var chopWood = Content.Quests.All.First(q => q.Name == SandboxContent.ChopWood);
        var questData = new QuestData(chopWood, Content.QuestDetails[chopWood]);

        JunctionManager.AddStatBoost(hero, SandboxContent.Speed, 245); // Speed = 255
        ResourceManager.StartQuest(questData, hero);

        Assert.HasCount(1, ResourceManager.ActiveQuests);
        var active = ResourceManager.ActiveQuests[0];
        Assert.IsInstanceOfType<TravelTask>(active.Item);
        Assert.AreEqual(10, active.DurationSeconds, "Travel duration must ignore Speed stat.");
    }

    [TestMethod]
    public void TravelTask_CompleteUpdatesLocation_AndAutoStartsPendingQuestWithoutDoublePay()
    {
        var hero = ResourceManager.Characters[0];
        var gold = Content.Items.All.First(i => i.Name == SandboxContent.Gold);
        var forestQuest = new Quest("Forest Hunt", "Hunt in Forest");
        var detail = new QuestDetail(15, [new ItemQuantity(gold, 50)], [new ItemQuantity(gold, 100)], QuestType.Recurring);
        var questData = new QuestData(forestQuest, detail);

        // Register quest in Forest location
        var forestLoc = Content.Locations.All.First(l => l.Name == "Forest");
        Content.Locations.Load([
            Content.Locations.All.First(l => l.Name == "Starting Area"),
            forestLoc with { Quests = [.. forestLoc.Quests, forestQuest] }
        ]);
        InventoryManager.Clear();
        InventoryManager.Add(gold, 50);

        ResourceManager.StartQuest(questData, hero);

        Assert.AreEqual(0, InventoryManager.GetQuantity(gold), "Upfront quest cost paid before travel.");
        Assert.IsInstanceOfType<TravelTask>(ResourceManager.ActiveQuests[0].Item);
        Assert.AreEqual("Starting Area", ResourceManager.GetCharacterLocation(hero));

        // Complete travel
        ResourceManager.Tick(10.0);
        var travelProgress = ResourceManager.ActiveQuests[0];
        Assert.IsTrue(travelProgress.IsCompleted);
        ResourceManager.ReceiveRewards(travelProgress);

        Assert.AreEqual("Forest", ResourceManager.GetCharacterLocation(hero));
        Assert.HasCount(1, ResourceManager.ActiveQuests);
        Assert.AreEqual("Forest Hunt", ResourceManager.ActiveQuests[0].Name);
        Assert.AreEqual(0, InventoryManager.GetQuantity(gold), "Pending quest must not double-charge.");
    }

    [TestMethod]
    public void TravelTask_CancelRefundsPendingQuestCosts_AndKeepsOriginLocation()
    {
        var hero = ResourceManager.Characters[0];
        var gold = Content.Items.All.First(i => i.Name == SandboxContent.Gold);
        var forestQuest = new Quest("Forest Expedition", "Costs gold");
        var detail = new QuestDetail(15, [new ItemQuantity(gold, 75)], [], QuestType.Single);
        var questData = new QuestData(forestQuest, detail);

        var forestLoc = Content.Locations.All.First(l => l.Name == "Forest");
        Content.Locations.Load([
            Content.Locations.All.First(l => l.Name == "Starting Area"),
            forestLoc with { Quests = [.. forestLoc.Quests, forestQuest] }
        ]);
        InventoryManager.Clear();
        InventoryManager.Add(gold, 75);

        ResourceManager.StartQuest(questData, hero);
        Assert.AreEqual(0, InventoryManager.GetQuantity(gold));

        ResourceManager.CancelQuest(ResourceManager.ActiveQuests[0]);
        Assert.AreEqual(75, InventoryManager.GetQuantity(gold), "Canceling travel must refund queued quest cost.");
        Assert.AreEqual("Starting Area", ResourceManager.GetCharacterLocation(hero));
        Assert.IsEmpty(ResourceManager.ActiveQuests);
    }

    [TestMethod]
    public async Task PersistenceService_RoundTripsCharacterLocations_AndTravelTask()
    {
        var hero = ResourceManager.Characters[0];
        var chopWood = Content.Quests.All.First(q => q.Name == SandboxContent.ChopWood);
        var questData = new QuestData(chopWood, Content.QuestDetails[chopWood]);

        ResourceManager.SetCharacterLocation(ResourceManager.Characters[1], "Forest");
        ResourceManager.StartQuest(questData, hero);

        string? storedJson = null;
        JSRuntimeMock.Setup(j => j.InvokeAsync<Microsoft.JSInterop.Infrastructure.IJSVoidResult>("localStorage.setItem", It.IsAny<object?[]>()))
            .Callback<string, object?[]>((_, args) => storedJson = args[1]?.ToString())
            .ReturnsAsync(Mock.Of<Microsoft.JSInterop.Infrastructure.IJSVoidResult>());
        JSRuntimeMock.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>()))
            .ReturnsAsync(() => storedJson ?? string.Empty);

        var persistence = new PersistenceService(JSRuntimeMock.Object, ResourceManager, GameStore, Content);
        await persistence.SaveAsync();
        Assert.IsFalse(string.IsNullOrEmpty(storedJson));

        GameStore.Dispatch(new SetStateAction(GameState.Initial));
        await persistence.LoadAsync();

        Assert.AreEqual("Forest", ResourceManager.GetCharacterLocation(ResourceManager.Characters[1]));
        Assert.HasCount(1, ResourceManager.ActiveQuests);
        var restored = ResourceManager.ActiveQuests[0].Item as TravelTask;
        Assert.IsNotNull(restored);
        Assert.AreEqual("Starting Area", restored.OriginLocation);
        Assert.AreEqual("Forest", restored.DestinationLocation);
        Assert.AreEqual(SandboxContent.ChopWood, restored.PendingQuest?.Quest.Name);
    }

    [TestMethod]
    public void UI_RendersLocationBadge_TravelIndicator_AndStationedParty()
    {
        var hero = ResourceManager.Characters[0];
        var chopWood = Content.Quests.All.First(q => q.Name == SandboxContent.ChopWood);
        var questData = new QuestData(chopWood, Content.QuestDetails[chopWood]);

        // 1. CharacterDisplay location badge
        var charCut = RenderComponent<CharacterDisplay>(p => p
            .Add(x => x.Character, hero)
            .Add(x => x.QuestProgresses, []));
        Assert.Contains("Starting Area", charCut.Find("[data-testid='character-location-badge']").TextContent);

        // 2. QuestProgressCard travel indicator and suppressed stat badge
        var travel = new TravelTask("Starting Area", "Forest", 10, questData);
        var progress = new QuestProgress(travel, travel.Description, 10, hero);
        var cardCut = RenderComponent<QuestProgressCard>(p => p.Add(x => x.QuestProgress, progress));
        Assert.Contains("🧭", cardCut.Find("[data-testid='travel-task-indicator']").TextContent);
        Assert.DoesNotContain("⚡", cardCut.Markup);

        // 3. HandPanel stationed party icons
        var handCut = RenderComponent<HandPanel>(p => p.Add(x => x.Locations, ResourceManager.UsableLocations.ToList()));
        Assert.IsNotNull(handCut.Find("[data-testid='location-stationed-party']"));
    }
}
