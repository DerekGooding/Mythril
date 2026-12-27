using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

/// <summary>Plays the real content with the simulated party.</summary>
[TestClass]
public class BalanceTests
{
    private static GameContent _content = null!;
    private static PartyRun _run = null!;

    [ClassInitialize]
    public static void PlayOnce(TestContext _)
    {
        _content = new GameContent();
        new ContentLoader(_content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        _run = new PartySimulator(_content).Run();
    }

    [TestMethod]
    public void EveryQuestAndAbility_CanBeFinished() =>
        Assert.IsEmpty(_run.Unfinished, $"The simulated party never finished: {string.Join(", ", _run.Unfinished)}");

    [TestMethod]
    public void Pacing_MatchesTheBaseline()
    {
        var baseline = PacingBaseline.Read();

        Assert.IsGreaterThanOrEqualTo(baseline.Quests, _content.Quests.All.Length, $"Quests were removed. {PacingBaseline.HowToUpdate}");
        Assert.IsNotNull(_run.EndSeconds, "The end quest was never finished.");
        Assert.AreEqual(baseline.EndQuestMinutes, _run.EndSeconds.Value / 60, baseline.EndQuestMinutes * PacingBaseline.Tolerance, PacingBaseline.HowToUpdate);
    }

    [TestMethod]
    public void NoLoop_MakesUnlimitedGoods()
    {
        var loop = Economy.FindUnlimitedLoop(_content);
        Assert.IsEmpty(loop, string.Join(" + ", loop));
    }

    [TestMethod]
    public void Report_CoversTheRun()
    {
        var report = new BalanceReport(SandboxContent.Create()).ToMarkdown();
        Assert.Contains("| Quest | Prologue |", report);
        Assert.Contains("Unlimited loop: none", report);
    }

    // The simulator jumps from one finished task to the next. The game moves in small steps.
    [TestMethod]
    public void WholeRun_PlaysOutTheSameInTheGameLoop()
    {
        var played = GameReplay.Play(_content, _run);

        Assert.IsEmpty(_content.Quests.All.Where(q => _content.QuestDetails[q].Type != QuestType.Surge && !played.CompletedQuests.Contains(q.Name)));
    }
}
