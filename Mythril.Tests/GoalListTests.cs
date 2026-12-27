using Bunit;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>The list of what there is to do, and where to get what it needs.</summary>
[TestClass]
public class GoalListTests : BunitTestBase
{
    private static string Id(string testId) => $"[data-testid='{testId}']";

    private Item Item(string name) => Content.Items.All.First(i => i.Name == name);

    private void Complete(params string[] quests)
    {
        foreach (var quest in quests) GameStore.Dispatch(new CompleteQuestAction(Content.Quests.All.First(q => q.Name == quest)));
        ResourceManager.UpdateUsableLocations();
    }

    private void Unlock(string cadence) => GameStore.Dispatch(new UnlockCadenceAction(cadence));

    private void SetNeeds(string name, params ItemQuantity[] needs)
    {
        var quest = Content.Quests.All.First(q => q.Name == name);
        Content.QuestDetails.ByKey[quest] = Content.QuestDetails[quest] with { Requirements = needs };
    }

    private IRenderedComponent<WorldScreen> OpenGoals()
    {
        var screen = RenderComponent<WorldScreen>();
        screen.Find(Id("world-open-menu")).Click();
        screen.Find(Id("world-journal")).Click();
        screen.Find(Id("journal-goals")).Click();
        return screen;
    }

    [TestMethod]
    public void OpenGoals_AreTheQuestsThatAreDoneOnce_WithTheirPlace()
    {
        Assert.AreEqual((SandboxContent.Prologue, "Starting Area"), ResourceManager.GetOpenGoals().Select(g => (g.Goal.Task.Name, g.Place)).Single());
        Complete(SandboxContent.Prologue);
        Assert.AreEqual(SandboxContent.Tutorial, ResourceManager.GetOpenGoals().Single().Goal.Task.Name);
        Complete(SandboxContent.Tutorial);
        Assert.IsEmpty(ResourceManager.GetOpenGoals(), "Buy Potion and Chop Wood repeat.");
    }

    [TestMethod]
    public void Sources_AreOnlyWhatThePlayerHasFound()
    {
        Assert.IsEmpty(ResourceManager.GetSources(SandboxContent.Wood));
        Complete(SandboxContent.Prologue, SandboxContent.Tutorial);

        var source = ResourceManager.GetSources(SandboxContent.Wood).Single();
        Assert.AreEqual((SandboxContent.ChopWood, 2, "Forest", true), (source.Task.Name, source.Quantity, source.Place, source.IsKnown));
        Assert.IsEmpty(ResourceManager.GetSources(SandboxContent.Slime), "Hunt Goblins is in no place.");
    }

    [TestMethod]
    public void Sources_SayWhetherARecipeStillHasToBeResearched()
    {
        Assert.IsEmpty(ResourceManager.GetSources(SandboxContent.FireI));
        Unlock(SandboxContent.Apprentice);
        Unlock(SandboxContent.Student);
        var unknown = ResourceManager.GetSources(SandboxContent.FireI).Single();
        Assert.IsFalse(unknown.IsKnown);
        Assert.AreEqual("Apprentice or Student", unknown.Place);

        GameStore.Dispatch(new UnlockAbilityAction($"{SandboxContent.Student}:{SandboxContent.RefineFire}"));
        var known = ResourceManager.GetSources(SandboxContent.FireI).Single();
        Assert.IsTrue(known.IsKnown);
        Assert.AreEqual("Student", known.Place);
    }

    [TestMethod]
    public void MissingItem_LeadsToWhatGivesIt_AndBack()
    {
        Complete(SandboxContent.Prologue);
        SetNeeds(SandboxContent.Tutorial, new ItemQuantity(Item(SandboxContent.Scrap), 2), new ItemQuantity(Item(SandboxContent.Potion), 1));
        InventoryManager.Add(Item(SandboxContent.Scrap), 2);
        var screen = OpenGoals();

        CollectionAssert.AreEqual(new[] { "2/2 Scrap", "0/1 Potion" }, screen.FindAll(Id("goal-need")).Select(n => n.TextContent.Replace("›", "").Trim()).ToArray());
        Assert.IsEmpty(screen.FindAll(Id("goal-item-scrap")), "There is enough of it.");
        screen.Find(Id("goal-item-potion")).Click();
        Assert.HasCount(1, screen.FindAll(Id("item-no-source")));
        Assert.AreEqual("Potion", screen.Find("h2").TextContent);

        screen.Find(Id("world-back")).Click();
        Assert.HasCount(1, screen.FindAll(Id("goals-open")), "Back in the list.");
    }

    [TestMethod]
    public async Task Pin_MovesAGoalToTheTop()
    {
        Complete(SandboxContent.Prologue);
        SetNeeds(SandboxContent.Tutorial, new ItemQuantity(Item(SandboxContent.Potion), 1));
        var screen = OpenGoals();
        Assert.IsEmpty(screen.FindAll(Id("goals-pinned")));

        screen.Find(Id("goal-pin-tutorial")).Click();

        await DashboardViewModel.TickOnceAsync(0.1);
        screen.WaitForAssertion(() => Assert.HasCount(1, screen.FindAll(Id("goals-pinned") + " " + Id("goal-tutorial"))));
        Assert.IsEmpty(screen.FindAll(Id("goals-open")));
    }

    [TestMethod]
    public void RunningTask_TellsItsRewardsAndTheTimeLeft()
    {
        var tutorial = Content.Quests.All.First(q => q.Name == SandboxContent.Tutorial);
        Complete(SandboxContent.Prologue);
        ResourceManager.StartQuest(new QuestData(tutorial, Content.QuestDetails[tutorial]), ResourceManager.Characters[0]);
        CollectionAssert.AreEqual(new[] { SandboxContent.Scrap }, WorldSnapshot.Create(ResourceManager, null).Heroes[0].Task!.Rewards);
        var task = ResourceManager.ActiveQuests.Single();
        Assert.AreEqual(task.DurationSeconds, task.SecondsLeft);
        GameStore.Dispatch(new TickAction(0.5));
        Assert.AreEqual(task.DurationSeconds, ResourceManager.ActiveQuests.Single().SecondsLeft, "A second that has begun counts.");
    }
}
