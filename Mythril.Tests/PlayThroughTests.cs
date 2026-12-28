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
            GameStore.Dispatch(new AssignCadenceAction(name, ResourceManager.Characters[0].Name));
        }

        Assert.AreSequenceEqual(names, ResourceManager.UnlockedCadences.Select(c => c.Name));
        Assert.AreSequenceEqual(names, JunctionManager.CurrentlyAssigned(ResourceManager.Characters[0]).Select(c => c.Name));
        Assert.AreSequenceEqual(names, ResourceManager.Inventory.GetSpells().Select(i => i.Item.Name));
        Assert.AreSequenceEqual(names, ResourceManager.Inventory.GetPinnedItems().Select(i => i.Item.Name));
    }

    private static string Id(string testId) => $"[data-testid='{testId}']";

    private IRenderedComponent<HeroPanel> ShowHero() => RenderComponent<HeroPanel>(p => p
        .AddCascadingValue(new WorldPick(() => { })).Add(h => h.Hero, ResourceManager.Characters[0]).Add(h => h.OnWorkshop, () => _wentToWorkshop = true));

    private bool _wentToWorkshop;

    [TestMethod]
    public void Place_StaysInTheList_WhenItsQuestsAreDone()
    {
        Content.Locations.Load([new Location("Village", [Quest(SandboxContent.BuyPotion)]), new Location("Ruins", [Quest(SandboxContent.Prologue)])]);
        Content.QuestUnlocks.ByKey[Quest(SandboxContent.BuyPotion)] = [];
        var screen = RenderComponent<WorldScreen>();
        screen.Find(Id("world-open-locations")).Click();
        Assert.Contains("1 quest", screen.Find(Id("world-list-ruins")).TextContent);

        GameStore.Dispatch(new CompleteQuestAction(Quest(SandboxContent.Prologue)));
        ResourceManager.SetCharacterLocation(ResourceManager.Characters[0], "Ruins");
        screen.Find(Id("world-crumb-map")).Click();
        screen.Find(Id("world-open-locations")).Click();
        Assert.Contains("Nothing to do now · Ash here", screen.Find(Id("world-list-ruins")).TextContent);
        Assert.DoesNotContain("New", screen.Find(Id("world-list-ruins")).TextContent);
        screen.Find(Id("world-list-ruins")).Click();
        Assert.HasCount(1, screen.FindAll(Id("world-empty")));
    }

    [TestMethod]
    public void LockedStat_TellsWhatOpensIt_WithoutSpoilingIt()
    {
        var panel = ShowHero();
        string Tap()
        {
            panel.Find(Id("world-stat-strength")).Click();
            return panel.Find(Id("world-stat-locked")).TextContent;
        }

        Assert.AreEqual("Strength is locked. What opens it is not discovered yet.", Tap());
        ResourceManager.UnlockCadence(Cadences.All.First(c => c.Name == SandboxContent.Arcanist));
        Assert.AreEqual("Strength is locked. J-Str opens it: research it with Arcanist.", Tap());
        ResourceManager.UnlockAbility(SandboxContent.Arcanist, SandboxContent.JStr);
        Assert.AreEqual("Strength is locked. J-Str opens it: equip Arcanist.", Tap());

        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == SandboxContent.Arcanist), ResourceManager.Characters[0], ResourceManager.UnlockedAbilities);
        panel.Find(Id("world-stat-strength")).Click();
        Assert.IsEmpty(panel.FindAll(Id("world-stat-locked")));
    }

    [TestMethod]
    public void HeroWithoutMagic_IsSentToTheWorkshop()
    {
        var panel = ShowHero();
        panel.Find(Id("world-magic-workshop")).Click();
        Assert.IsTrue(_wentToWorkshop);

        InventoryManager.Add(Content.Items.All.First(i => i.Name == SandboxContent.FireI), 1);
        panel.Render();
        Assert.IsEmpty(panel.FindAll(Id("world-magic-workshop")));
    }

    [TestMethod]
    public void Times_NameTheFastestHero_OnlyWhenThereIsOne()
    {
        var quest = Quest(SandboxContent.HuntGoblins);
        var unlock = Cadences.All.First(c => c.Name == SandboxContent.Arcanist).Abilities.First(a => a.Ability.Name == SandboxContent.JStr);
        string ShowQuest() => RenderComponent<Blazor.World.QuestDetails>(p => p.Add(q => q.Quest, new QuestData(quest, Content.QuestDetails[quest]))).Markup;
        string ShowAbility() => RenderComponent<AbilityUnlockCard>(p => p.Add(a => a.Unlock, unlock)).Find(Id("ability-time")).TextContent.Trim();

        Assert.DoesNotContain("fastest hero", ShowQuest());
        Assert.EndsWith("to research · more Magic makes it faster", ShowAbility());

        GameStore.Dispatch(new AddStatBoostAction(ResourceManager.Characters[0].Name, SandboxContent.Strength, 50));
        GameStore.Dispatch(new AddStatBoostAction(ResourceManager.Characters[0].Name, SandboxContent.Magic, 50));
        Assert.Contains("for your fastest hero", ShowQuest());
        Assert.Contains("to research for your fastest hero", ShowAbility());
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
