using Bunit;
using Mythril.Blazor.Components;
using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class LocationAuraTests : BunitTestBase
{
    private Cadence RegisterAuraCadence(string cadenceName, string abilityName, string target, int value)
    {
        var ability = new CadenceAbility(abilityName, "Aura")
        {
            Effects = [new EffectDefinition(EffectType.LocationAura, value, target)]
        };
        var cadence = new Cadence(cadenceName, "Aura Cadence", [new CadenceUnlock(cadenceName, ability, [], "Magic")]);
        Content.Cadences.Load([.. Content.Cadences.All.Where(c => c.Name != cadenceName), cadence]);
        ResourceManager.UnlockCadence(cadence);
        ResourceManager.UnlockAbility(cadenceName, abilityName);
        return cadence;
    }

    [TestMethod]
    public void DropBonusAura_BoostsRewardsForCoLocatedAlly_NotRemoteCharacter()
    {
        var hero = ResourceManager.Characters[0];
        var wifu = ResourceManager.Characters[1];
        var gold = Content.Items.All.First(i => i.Name == SandboxContent.Gold);
        var weaver = RegisterAuraCadence("Mythril Weaver", "Essence Harvest", LocationAuraService.DropBonusTarget, 25);

        // Wifu carries Essence Harvest in Starting Area
        JunctionManager.AssignCadence(weaver, wifu, ResourceManager.UnlockedAbilities);

        var quest = new Quest("Loot Run", "Drops 10 Gold");
        var detail = new QuestDetail(10, [], [new ItemQuantity(gold, 10)], QuestType.Recurring);
        var questData = new QuestData(quest, detail);

        // Hero is also in Starting Area -> gets 10 + ceil(2.5) = 13 Gold
        InventoryManager.Clear();
        var progressCoLocated = new QuestProgress(questData, questData.Description, 10, hero);
        ResourceManager.ReceiveRewards(progressCoLocated);
        Assert.AreEqual(13, InventoryManager.GetQuantity(gold), "Co-located ally should receive +25% drop bonus.");

        // Move Hero to Forest (away from Wifu) -> gets base 10 Gold
        ResourceManager.SetCharacterLocation(hero, "Forest");
        InventoryManager.Clear();
        var progressRemote = new QuestProgress(questData, questData.Description, 10, hero);
        ResourceManager.ReceiveRewards(progressRemote);
        Assert.AreEqual(10, InventoryManager.GetQuantity(gold), "Remote character should not receive aura bonus.");
    }

    [TestMethod]
    public void StatGateReductionAura_LowersGateForCoLocatedAlly()
    {
        var hero = ResourceManager.Characters[0];
        var wifu = ResourceManager.Characters[1];
        var sentinel = RegisterAuraCadence("The Sentinel", "Bastion", LocationAuraService.StatGateReductionTarget, 10);

        var gatedQuest = new Quest("Gated Trial", "Requires 100 Strength");
        var detail = new QuestDetail(10, [], [], QuestType.Single, RequiredStats: new() { [SandboxContent.Strength] = 100 });
        var questData = new QuestData(gatedQuest, detail);

        // Hero has 90 Strength (10 base + 80 boost) -> cannot meet 100 gate alone
        JunctionManager.AddStatBoost(hero, SandboxContent.Strength, 80);
        Assert.IsFalse(ResourceManager.MeetsRequirements(questData, hero));
        Assert.IsFalse(ResourceManager.CanAfford(questData, hero));

        // Assign Bastion (-10% gate => 90) to Wifu in the same location
        JunctionManager.AssignCadence(sentinel, wifu, ResourceManager.UnlockedAbilities);
        Assert.IsTrue(ResourceManager.MeetsRequirements(questData, hero), "Co-located Bastion should lower 100 gate to 90.");
        Assert.IsTrue(ResourceManager.CanAfford(questData, hero));

        // Move Wifu away -> Hero no longer meets gate
        ResourceManager.SetCharacterLocation(wifu, "Forest");
        Assert.IsFalse(ResourceManager.MeetsRequirements(questData, hero));
    }

    [TestMethod]
    public void QuestSpeedAura_ReducesQuestDuration_WithoutAffectingTravel()
    {
        var hero = ResourceManager.Characters[0];
        var wifu = ResourceManager.Characters[1];
        var slayer = RegisterAuraCadence("Slayer", "Lethal Cadence", LocationAuraService.QuestSpeedTarget, 15);
        JunctionManager.AssignCadence(slayer, wifu, ResourceManager.UnlockedAbilities);

        // Station both in Forest and start ChopWood (base 20s -> ceil(20 * 0.85) = 17s)
        ResourceManager.SetCharacterLocation(hero, "Forest");
        ResourceManager.SetCharacterLocation(wifu, "Forest");
        var chopWood = Content.Quests.All.First(q => q.Name == SandboxContent.ChopWood);
        var questData = new QuestData(chopWood, Content.QuestDetails[chopWood]);

        ResourceManager.StartQuest(questData, hero);
        Assert.AreEqual(17, ResourceManager.ActiveQuests[0].DurationSeconds);

        // Starting a quest from Starting Area still has full 10s travel duration
        ResourceManager.CancelQuest(ResourceManager.ActiveQuests[0]);
        ResourceManager.SetCharacterLocation(hero, "Starting Area");
        ResourceManager.StartQuest(questData, hero);
        Assert.IsInstanceOfType<TravelTask>(ResourceManager.ActiveQuests[0].Item);
        Assert.AreEqual(10, ResourceManager.ActiveQuests[0].DurationSeconds);
    }

    [TestMethod]
    public void AuraStacking_SameTargetTakesMax_DistinctTargetsCoexist()
    {
        var hero = ResourceManager.Characters[0];
        var wifu = ResourceManager.Characters[1];
        var auraA = RegisterAuraCadence("AuraA", "DropsSmall", LocationAuraService.DropBonusTarget, 10);
        var auraB = RegisterAuraCadence("AuraB", "DropsLarge", LocationAuraService.DropBonusTarget, 25);
        var auraC = RegisterAuraCadence("AuraC", "SpeedAura", LocationAuraService.QuestSpeedTarget, 15);

        JunctionManager.AssignCadence(auraA, hero, ResourceManager.UnlockedAbilities);
        JunctionManager.AssignCadence(auraB, wifu, ResourceManager.UnlockedAbilities);
        JunctionManager.AssignCadence(auraC, wifu, ResourceManager.UnlockedAbilities);

        Assert.AreEqual(25, LocationAuraService.GetAuraBonus(GameStore.State, Content, "Starting Area", LocationAuraService.DropBonusTarget));
        Assert.AreEqual(15, LocationAuraService.GetAuraBonus(GameStore.State, Content, "Starting Area", LocationAuraService.QuestSpeedTarget));
    }

    [TestMethod]
    public void HandPanel_RendersActiveLocationAuraBadge()
    {
        var wifu = ResourceManager.Characters[1];
        var weaver = RegisterAuraCadence("Mythril Weaver", "Essence Harvest", LocationAuraService.DropBonusTarget, 25);
        JunctionManager.AssignCadence(weaver, wifu, ResourceManager.UnlockedAbilities);

        var cut = RenderComponent<HandPanel>(p => p.Add(x => x.Locations, ResourceManager.UsableLocations.ToList()));
        var badge = cut.Find("[data-testid='location-aura-badge']");
        Assert.Contains("Essence Harvest", badge.TextContent);
        Assert.Contains("+25% Drops", badge.TextContent);
    }
}
