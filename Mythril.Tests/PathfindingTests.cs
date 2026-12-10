using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class PathfindingTests
{
    private PathfindingService? _pathfinding;
    private Quests? _quests;

    [TestInitialize]
    public void Setup()
    {
        var content = SandboxContent.Create();
        _quests = content.Quests;
        _pathfinding = new PathfindingService(content);
    }

    [TestMethod]
    public void GetPrerequisitePath_ReturnsTarget()
    {
        var target = SandboxContent.Prologue;
        var path = _pathfinding!.GetPrerequisitePath(target, [], []);

        Assert.Contains(target, path);
    }

    [TestMethod]
    public void GetPrerequisitePath_ReturnsPrerequisites()
    {
        // Buy Potion -> Tutorial -> Prologue
        var target = SandboxContent.BuyPotion;
        var path = _pathfinding!.GetPrerequisitePath(target, [], []);

        Assert.Contains(target, path);
        Assert.Contains(SandboxContent.Tutorial, path);
        Assert.Contains(SandboxContent.Prologue, path, "Path should contain prerequisite quest.");
    }

    [TestMethod]
    public void GetPrerequisitePath_RespectsCompletedQuests()
    {
        var target = SandboxContent.BuyPotion;
        var completed = new HashSet<string> { SandboxContent.Tutorial };
        var path = _pathfinding!.GetPrerequisitePath(target, completed, []);

        Assert.Contains(target, path);
        Assert.DoesNotContain(SandboxContent.Prologue, path, "Should not contain quests before already completed ones.");
    }

    [TestMethod]
    public void GetPrerequisitePath_HandlesAbilities()
    {
        var target = $"{SandboxContent.Recruit}:{SandboxContent.AutoQuestI}";
        var path = _pathfinding!.GetPrerequisitePath(target, [], []);

        Assert.Contains(target, path);
        // Recruit is unlocked by Prologue
        Assert.Contains(SandboxContent.Prologue, path, "Should contain the quest that unlocks the cadence.");
    }
}