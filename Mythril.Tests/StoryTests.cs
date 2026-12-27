using Mythril.Blazor.ViewModels;
using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class StoryTests : BunitTestBase
{
    private const string LastQuest = SandboxContent.ChopWood;

    [TestInitialize]
    public void AddStory()
    {
        foreach (var name in new[] { SandboxContent.Prologue, SandboxContent.Tutorial, LastQuest })
        {
            var quest = Quest(name);
            Content.QuestDetails.ByKey[quest] = Content.QuestDetails[quest] with { Story = $"{name} is over." };
        }
        Content.Story.Load([new Act("First", ["It begins."], ["It ends."], null, LastQuest), new Act("Second", ["It goes on."], ["Done."], LastQuest, "Nothing")]);
    }

    private Quest Quest(string name) => Content.Quests.All.First(q => q.Name == name);
    private string Journal => string.Join(", ", ResourceManager.Journal.Select(e => e.Id));

    private async Task FinishAsync(string name)
    {
        var quest = Quest(name);
        await ResourceManager.ReceiveRewards(new QuestData(quest, Content.QuestDetails[quest]));
    }

    [TestMethod]
    public async Task Journal_KeepsTheOrderOfPlay_AndTellsEachPartOnce()
    {
        Assert.AreEqual("act:First", Journal);

        await FinishAsync(SandboxContent.Tutorial);
        await FinishAsync(SandboxContent.Prologue);
        await FinishAsync(LastQuest);
        await FinishAsync(LastQuest); // It can be repeated.

        Assert.AreEqual($"act:First, story:{SandboxContent.Tutorial}, story:{SandboxContent.Prologue}, story:{LastQuest}, act-end:First, act:Second", Journal);
    }

    [TestMethod]
    public async Task OldSave_TellsWhatWasFinishedBefore_InTheOrderOfTheContent()
    {
        GameStore.Dispatch(new SetStateAction(GameState.Initial with { CompletedQuests = [SandboxContent.Tutorial, SandboxContent.Prologue, "Removed Quest"] }));
        Assert.AreEqual($"act:First, story:{SandboxContent.Prologue}, story:{SandboxContent.Tutorial}", Journal);

        await FinishAsync(LastQuest);
        Assert.AreEqual($"act:First, story:{SandboxContent.Prologue}, story:{SandboxContent.Tutorial}, story:{LastQuest}, act-end:First, act:Second", Journal);
    }

    [TestMethod]
    public async Task FinishedQuest_TellsItsStory_WhichLeavesByItselfButStaysNew()
    {
        ResourceManager.MarkJournalSeen();
        var quest = Quest(SandboxContent.Prologue);
        ResourceManager.StartQuest(new QuestData(quest, Content.QuestDetails[quest]), ResourceManager.Characters[0]);

        await DashboardViewModel.TickOnceAsync(100);
        var entry = DashboardViewModel.Story.Current;
        Assert.AreEqual($"{SandboxContent.Prologue} is over.", entry?.Lines.Single());

        await DashboardViewModel.TickOnceAsync(StoryTeller.GetSeconds(entry!) - 1);
        Assert.AreEqual(entry, DashboardViewModel.Story.Current);
        await DashboardViewModel.TickOnceAsync(1);
        Assert.IsNull(DashboardViewModel.Story.Current);
        Assert.IsTrue(ResourceManager.HasUnseenStory);

        ResourceManager.MarkJournalSeen();
        Assert.IsFalse(ResourceManager.HasUnseenStory);
    }

    [TestMethod]
    public async Task NewGame_StartsWithTheOpening_AndAStartedOneDoesNot()
    {
        DashboardViewModel.Story.Restart();
        Assert.AreEqual("It begins.", DashboardViewModel.Story.Current?.Lines.Single());

        DashboardViewModel.CloseStory();
        Assert.IsNull(DashboardViewModel.Story.Current);
        Assert.IsFalse(ResourceManager.HasUnseenStory, "Closing it means it was read.");
        DashboardViewModel.Story.Restart();
        Assert.IsNull(DashboardViewModel.Story.Current);

        await DashboardViewModel.ResetGameAsync();
        Assert.IsNotNull(DashboardViewModel.Story.Current, "A reset game begins again.");

        await FinishAsync(SandboxContent.Prologue);
        DashboardViewModel.Story.Restart();
        Assert.IsNull(DashboardViewModel.Story.Current);
    }

    [TestMethod]
    public void SeveralParts_FollowEachOther()
    {
        DashboardViewModel.Story.Tell([new("a", "A", ["One."]), new("b", "B", ["Two."])]);
        Assert.AreEqual("a", DashboardViewModel.Story.Current?.Id);
        DashboardViewModel.CloseStory();
        Assert.AreEqual("b", DashboardViewModel.Story.Current?.Id);
        DashboardViewModel.Story.Tick(1000);
        Assert.IsNull(DashboardViewModel.Story.Current);
    }
}
