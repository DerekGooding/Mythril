using Bunit;
using Mythril.Blazor.Components;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>What confused a player from a new game to the end of the second act.</summary>
[TestClass]
public class PlayThroughTests : BunitTestBase
{
    private Quest Quest(string name) => Content.Quests.All.First(q => q.Name == name);

    /// <summary>.NET orders a set of names differently each time the game is opened, and the lists used to follow it.</summary>
    [TestMethod]
    public void Lists_KeepTheOrderOfTheContent()
    {
        string[] names = [.. Enumerable.Range(1, 12).Select(i => $"Thing {i}")];
        Content.Cadences.Load(names.Select(n => new Cadence(n, "", [])));
        Content.Items.Load(names.Select(n => new Item(n, "", ItemType.Spell)));
        foreach (var name in names.Reverse())
        {
            GameStore.Dispatch(new UnlockCadenceAction(name));
            GameStore.Dispatch(new AddResourceAction(name, 1));
            GameStore.Dispatch(new TogglePinAction(name));
        }

        Assert.AreSequenceEqual(names, ResourceManager.UnlockedCadences.Select(c => c.Name));
        Assert.AreSequenceEqual(names, ResourceManager.Inventory.GetSpells().Select(i => i.Item.Name));
        Assert.AreSequenceEqual(names, ResourceManager.Inventory.GetPinnedItems().Select(i => i.Item.Name));
    }

    

    [TestMethod]
    public void Quest_PromisesALocation_OnlyWhenThereIsSomethingToDo()
    {
        // The place becomes usable with the first quest, but all it has needs the second.
        const string first = SandboxContent.Prologue, second = SandboxContent.Tutorial, there = SandboxContent.HuntGoblins;
        Content.Locations.Load([new Location("Village", [Quest(first), Quest(second)]), new Location("Forest", [Quest(there)], first)]);
        Content.QuestUnlocks.ByKey[Quest(second)] = [Quest(first)];
        Content.QuestUnlocks.ByKey[Quest(there)] = [Quest(second)];

        Assert.DoesNotContain("unlock new location", ResourceManager.GetForwardUnlocks(Quest(first)));

        GameStore.Dispatch(new CompleteQuestAction(Quest(first)));
        Assert.Contains("unlock new location", ResourceManager.GetForwardUnlocks(Quest(second)));
    }

    [TestMethod]
    public void QuestThatNeedsMoreMagicThanFits_TellsTheLimit()
    {
        var fire = Content.Items.All.First(i => i.Name == SandboxContent.FireI);
        var quest = Quest(SandboxContent.HuntGoblins);
        IRenderedComponent<Blazor.World.QuestDetails> Show(int amount) => RenderComponent<Blazor.World.QuestDetails>(p => p
            .Add(q => q.Quest, new QuestData(quest, Content.QuestDetails[quest] with { Requirements = [new ItemQuantity(fire, amount)] })));

        Assert.Contains("50 Fire I (you have 0 and can hold 30)", Show(50).Markup);
        Assert.Contains("30 Fire I (you have 0)", Show(30).Markup);
    }

    [TestMethod]
    public void Recipe_NamesTheCadenceThatItNeeds()
    {
        ResourceManager.UnlockCadence(Cadences.All.First(c => c.Name == SandboxContent.Student));
        ResourceManager.UnlockAbility(SandboxContent.Student, SandboxContent.RefineFire);
        var workshop = RenderComponent<Workshop>(p => p.Add(w => w.UnlockedAbilities, [$"{SandboxContent.Student}:{SandboxContent.RefineFire}"]));

        Assert.AreEqual($"Equip {SandboxContent.Student} to craft", workshop.Find("[data-testid='refinement-needs-cadence']").TextContent);
    }

    [TestMethod]
    public void Cadence_OpensWithAButton_ThatTellsItsState()
    {
        var cadence = Cadences.All.First(c => c.Name == SandboxContent.Student);
        var expander = RenderComponent<CadenceDragExpander>(p => p.Add(e => e.Cadence, cadence));
        AngleSharp.Dom.IElement Button() => expander.Find("button.expander-toggle");

        Assert.AreEqual("false", Button().GetAttribute("aria-expanded"));
        Button().Click();
        Assert.AreEqual("true", Button().GetAttribute("aria-expanded"));
        expander.Find(".expander-header").Click();
        Assert.AreEqual("false", Button().GetAttribute("aria-expanded"));
    }
}
