using Mythril.Data;

namespace Mythril.Tests;

/// <summary>A quest that spends the hero's own equipped spells takes as long as it did before they were spent.</summary>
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
}
