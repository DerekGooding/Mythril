using Bunit;
using Mythril.Blazor.Components;
using Mythril.Blazor.World;
using Mythril.Data;
using Mythril.Headless.Simulation;

namespace Mythril.Tests;

/// <summary>An ability that costs something the player has never come across is a secret.</summary>
[TestClass]
public class UnknownAbilityTests : BunitTestBase
{
    private Item Item(string name) => Content.Items.All.First(i => i.Name == name);

    /// <summary>The Student's J-Speed, for five Scrap and two Slime.</summary>
    private CadenceUnlock AddPrice()
    {
        var student = Cadences.All.First(c => c.Name == SandboxContent.Student);
        var at = Array.FindIndex(student.Abilities, a => a.Name == SandboxContent.JSpd);
        student.Abilities[at] = student.Abilities[at] with { Requirements = [new(Item(SandboxContent.Scrap), 5), new(Item(SandboxContent.Slime), 2)] };
        ResourceManager.UnlockCadence(student);
        return student.Abilities[at];
    }

    private void Complete(string quest) => GameStore.Dispatch(new CompleteQuestAction(Content.Quests.All.First(q => q.Name == quest)));

    [TestMethod]
    public void Item_StaysDiscovered_WhenItIsSpent()
    {
        var unlock = AddPrice();
        InventoryManager.Add(Item(SandboxContent.Slime), 1);
        Assert.IsTrue(ResourceManager.IsDiscovered(SandboxContent.Slime));
        Assert.IsTrue(ResourceManager.IsUnknown(unlock), "Nobody has seen Scrap yet.");

        Complete(SandboxContent.Tutorial); // Gives Scrap.
        Complete(SandboxContent.HuntGoblins); // Gives Slime.
        InventoryManager.Remove(Item(SandboxContent.Slime), 1);
        Assert.AreEqual(0, InventoryManager.GetQuantity(Item(SandboxContent.Slime)));
        Assert.IsFalse(ResourceManager.IsUnknown(unlock));
    }

    [TestMethod]
    public void LearnedRecipe_DiscoversWhatItMakes()
    {
        Assert.IsFalse(ResourceManager.IsDiscovered(SandboxContent.FireI));
        ResourceManager.UnlockAbility(SandboxContent.Student, SandboxContent.RefineFire);
        Assert.IsTrue(ResourceManager.IsDiscovered(SandboxContent.FireI));
    }

    [TestMethod]
    public void Card_KeepsTheSecret_UntilEverythingIsFound()
    {
        var unlock = AddPrice();
        Complete(SandboxContent.Tutorial);
        IRenderedComponent<AbilityCard> Show() => RenderComponent<AbilityCard>(p => p.AddCascadingValue(new WorldPick(() => { })).Add(c => c.Unlock, unlock));

        var card = Show();
        Assert.AreEqual("???", card.Find("h4").TextContent);
        Assert.DoesNotContain(unlock.Name, card.Markup);
        Assert.DoesNotContain(SandboxContent.Slime, card.Markup);
        Assert.Contains("0 / 5 Scrap", card.Markup, "What was found shows.");
        Assert.IsEmpty(card.FindAll("button"), "There is nothing to pick or pin.");

        Complete(SandboxContent.HuntGoblins);
        Assert.AreEqual(unlock.Name, Show().Find("h4").TextContent);
        Assert.IsNotEmpty(Show().FindAll("button"));
        GameStore.Dispatch(new LockQuestAction(Content.Quests.All.First(q => q.Name == SandboxContent.HuntGoblins)));

        // The old screen has a card of its own.
        var old = RenderComponent<AbilityUnlockCard>(p => p.Add(c => c.Unlock, unlock));
        Assert.StartsWith("???", old.Find(".card-header").TextContent.Trim());
        Assert.DoesNotContain(unlock.Name, old.Markup);
        Assert.DoesNotContain(SandboxContent.Slime, old.Markup);
    }

    [TestMethod]
    public void LockedStat_DoesntNameASecretAbility()
    {
        AddPrice();
        var panel = RenderComponent<HeroPanel>(p => p.AddCascadingValue(new WorldPick(() => { })).Add(h => h.Hero, ResourceManager.Characters[0]));
        string Tap()
        {
            panel.Find("[data-testid='world-stat-speed']").Click();
            return panel.Find("[data-testid='world-stat-locked']").TextContent;
        }

        Assert.AreEqual("Speed is locked. Student can open it, but you haven't found everything it needs.", Tap());
        Assert.DoesNotContain(SandboxContent.JSpd, panel.Markup);

        Complete(SandboxContent.Tutorial);
        Complete(SandboxContent.HuntGoblins);
        Assert.AreEqual("Speed is locked. J-Speed opens it: research it with Student.", Tap());
    }

    [TestMethod]
    public void SearchAndHints_DontGiveTheSecretAway()
    {
        AddPrice();
        var panel = RenderComponent<CadencePanel>(p => p.Add(c => c.UnlockedCadences, ResourceManager.UnlockedCadences));
        panel.Find("[data-testid='cadence-ability-search']").Input(SandboxContent.JSpd);
        Assert.IsEmpty(panel.FindAll(".expander"));

        Complete(SandboxContent.Tutorial);
        Complete(SandboxContent.HuntGoblins);
        panel.Find("[data-testid='cadence-ability-search']").Input(SandboxContent.JSpd);
        Assert.HasCount(1, panel.FindAll(".expander"));
    }

    [TestMethod]
    public void FreshGame_AfterThreeMinutes_ShowsAtMostEightAbilities()
    {
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        var player = new PartySimulator(content) { ReactionSeconds = 10, TimeLimitSeconds = 180 };
        player.Run();
        var abilities = player.Game.UnlockedCadences.SelectMany(c => c.Abilities).ToList();
        var readable = abilities.Where(a => !player.Game.IsUnknown(a)).Select(a => $"{a.CadenceName}: {a.Name}").ToList();

        Assert.IsGreaterThan(8, abilities.Count);
        Assert.IsNotEmpty(readable);
        Assert.IsLessThanOrEqualTo(8, readable.Count, string.Join(", ", readable));
    }
}
