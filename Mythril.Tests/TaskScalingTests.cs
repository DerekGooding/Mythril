using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class TaskScalingTests
{
    [TestMethod]
    [DataRow(10, 3600)]
    [DataRow(25, 2520)]
    [DataRow(45, 1800)]
    [DataRow(80, 1200)]
    [DataRow(255, 450)]
    public void Quests_GetSteadilyFaster(int stat, int seconds) =>
        Assert.AreEqual(seconds, TaskScaling.GetQuestSeconds(3600, stat));

    [TestMethod]
    [DataRow(29, 100)]
    [DataRow(30, 80)]
    [DataRow(74, 80)]
    [DataRow(75, 60)]
    [DataRow(140, 40)]
    [DataRow(209, 40)]
    [DataRow(210, 25)]
    [DataRow(255, 25)]
    public void ResearchAndWorkshop_GetFasterInSteps(int stat, int seconds)
    {
        var material = new Item("Ore", "", ItemType.Material);
        var recipe = new RefinementData(new CadenceAbility("Smelt", ""), material, new Recipe(1, material, 1), "Strength");
        var research = new CadenceUnlock("Smith", new CadenceAbility("Smelt", ""), [], "Strength");

        Assert.AreEqual(seconds, TaskScaling.GetWorkshopSeconds(100, stat));
        Assert.AreEqual(TaskScaling.GetWorkshopSeconds(recipe.BaseDurationSeconds, stat), TaskScaling.GetDurationSeconds(recipe, stat));
        Assert.AreEqual(TaskScaling.GetWorkshopSeconds(research.BaseDurationSeconds, stat), TaskScaling.GetDurationSeconds(research, stat));
    }

    [TestMethod]
    public void NoTask_TakesLessThanASecond()
    {
        Assert.AreEqual(1, TaskScaling.GetQuestSeconds(1, 255));
        Assert.AreEqual(1, TaskScaling.GetWorkshopSeconds(1, 255));
    }
}
