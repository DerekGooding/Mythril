using Mythril.Data;

namespace Mythril.Tests;

/// <summary>A quest that spends the hero's own equipped spells keeps the time and the requirement the hero had before.</summary>
[TestClass]
public class SpellSpendingTests : ResourceManagerTestBase
{
    private ResourceManager Game => _resourceManager!;
    private Character Hero => Game.Characters[0];

    private QuestData EquipFireAndAskForIt()
    {
        var fire = _items!.All.First(i => i.Name == SandboxContent.FireI);
        var recruit = _cadences!.All.First(c => c.Name == SandboxContent.Recruit);
        Game.UnlockAbility(SandboxContent.Recruit, SandboxContent.JStr);
        Game.JunctionManager.AssignCadence(recruit, Hero, Game.UnlockedAbilities);
        Game.Inventory.Add(fire, 30);
        Game.JunctionManager.JunctionMagic(Hero, _content.Stats.All.First(s => s.Name == SandboxContent.Strength), fire, Game.UnlockedAbilities);

        var quest = _quests!.All.First(q => q.Name == SandboxContent.ChopWood);
        return new QuestData(quest, _questDetails![quest] with { DurationSeconds = 1000, Requirements = [new ItemQuantity(fire, 30)] });
    }

    [TestMethod]
    public void QuestAtHand_KeepsTheTimeFromBeforeTheCost()
    {
        var quest = EquipFireAndAskForIt();
        Game.SetCharacterLocation(Hero, "Forest");
        var strong = Game.GetTaskDurationSeconds(quest, Hero);

        Game.StartQuest(quest, Hero);

        Assert.IsGreaterThan(strong, Game.GetTaskDurationSeconds(quest, Hero), "The hero has to be weaker now for this test to mean anything.");
        Assert.AreEqual(strong, Game.ActiveQuests.Single().DurationSeconds);
    }

    [TestMethod]
    public void QuestElsewhere_KeepsTheTimeFromBeforeTheJourney()
    {
        var quest = EquipFireAndAskForIt();
        var strong = Game.GetTaskDurationSeconds(quest, Hero);

        Game.StartQuest(quest, Hero);
        var travel = Game.ActiveQuests.Single();
        Assert.IsInstanceOfType<TravelTask>(travel.Item);
        Game.ReceiveRewards(travel);

        Assert.AreEqual(strong, Game.ActiveQuests.Single().DurationSeconds);
    }

    private const int Required = 13;

    private QuestData EquipFireAndAskForIt(int requiredStrength)
    {
        var quest = EquipFireAndAskForIt();
        return new QuestData(quest.Quest, _questDetails![quest.Quest] with
        {
            DurationSeconds = 1000,
            Requirements = quest.Requirements,
            RequiredStats = new Dictionary<string, int> { [SandboxContent.Strength] = requiredStrength }
        });
    }

    private void ChangeEquipment()
    {
        var student = _cadences!.All.First(c => c.Name == SandboxContent.Student);
        Game.JunctionManager.AssignCadence(student, Hero, Game.UnlockedAbilities);
        Game.JunctionManager.Unassign(student, Game.UnlockedAbilities);
        Game.Tick(1);
    }

    [TestMethod]
    public void QuestAtHand_GoesOn_WhenEquipmentChangesAfterTheCost()
    {
        var quest = EquipFireAndAskForIt(Required);
        Game.SetCharacterLocation(Hero, "Forest");
        Game.StartQuest(quest, Hero);
        Assert.IsLessThan(Required, Game.JunctionManager.GetStatValue(Hero, SandboxContent.Strength), "The cost has to break the requirement for this test to mean anything.");

        ChangeEquipment();

        Assert.AreEqual(quest.Name, Game.ActiveQuests.Single().Name);
    }

    [TestMethod]
    public void QuestElsewhere_GoesOn_WhenEquipmentChangesOnTheWayAndAfterArrival()
    {
        var quest = EquipFireAndAskForIt(Required);
        Game.StartQuest(quest, Hero);

        ChangeEquipment();
        var travel = Game.ActiveQuests.Single();
        Assert.IsInstanceOfType<TravelTask>(travel.Item);
        Game.ReceiveRewards(travel);
        ChangeEquipment();

        Assert.AreEqual(quest.Name, Game.ActiveQuests.Single().Name);
    }

    [TestMethod]
    public void Repeat_ChecksTheRequirementAgain()
    {
        var quest = EquipFireAndAskForIt(Required);
        Game.SetCharacterLocation(Hero, "Forest");
        Game.StartQuest(quest, Hero);
        Game.ReceiveRewards(Game.ActiveQuests.Single());
        Game.Inventory.Add(quest.Requirements[0].Item, 1);

        var again = new QuestData(quest.Quest, _questDetails![quest.Quest] with { RequiredStats = quest.RequiredStats });
        Game.StartQuest(again, Hero);

        Assert.IsEmpty(Game.ActiveQuests, "The cost of the first run doesn't pay for a second one.");
    }
}
