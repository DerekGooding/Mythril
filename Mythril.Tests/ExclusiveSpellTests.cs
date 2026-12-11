using Bunit;
using Mythril.Blazor.Components;
using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class ExclusiveSpellTests : BunitTestBase
{
    [TestMethod]
    public void JunctionMagic_StealsSpellFromPreviousOwner_AndNotifiesBoth()
    {
        var hero = ResourceManager.Characters[0];
        var wifu = ResourceManager.Characters[1];
        var recruit = Cadences.All.First(c => c.Name == SandboxContent.Recruit);
        var arcanist = Cadences.All.First(c => c.Name == SandboxContent.Arcanist);
        var strStat = Stats.All.First(s => s.Name == SandboxContent.Strength);
        var magStat = Stats.All.First(s => s.Name == SandboxContent.Magic);
        var fire = Content.Items.All.First(i => i.Name == SandboxContent.FireI);

        ResourceManager.UnlockAbility(SandboxContent.Recruit, SandboxContent.JStr);
        ResourceManager.UnlockAbility(SandboxContent.Arcanist, SandboxContent.JMag);
        JunctionManager.AssignCadence(recruit, hero, ResourceManager.UnlockedAbilities);
        JunctionManager.AssignCadence(arcanist, wifu, ResourceManager.UnlockedAbilities);
        InventoryManager.Add(fire, 20);

        var firstPrev = JunctionManager.JunctionMagic(hero, strStat, fire, ResourceManager.UnlockedAbilities);
        Assert.IsNull(firstPrev);
        Assert.AreEqual(hero.Name, JunctionManager.GetSpellOwner(fire.Name)?.Character.Name);

        var notified = new List<string>();
        JunctionManager.OnJunctionChanged += c => notified.Add(c.Name);

        var stolenFrom = JunctionManager.JunctionMagic(wifu, magStat, fire, ResourceManager.UnlockedAbilities);
        Assert.IsNotNull(stolenFrom);
        Assert.AreEqual(hero.Name, stolenFrom.Character.Name);
        Assert.AreEqual(strStat.Name, stolenFrom.Stat.Name);
        Assert.HasCount(1, JunctionManager.Junctions);
        Assert.AreEqual(wifu.Name, JunctionManager.GetSpellOwner(fire.Name)?.Character.Name);
        Assert.Contains(hero.Name, notified);
        Assert.Contains(wifu.Name, notified);
    }

    [TestMethod]
    public void SpendToWeaken_LowersStatLive_KeepsSlotBoundAtZero_AndRestoresOnRefarm()
    {
        var hero = ResourceManager.Characters[0];
        var recruit = Cadences.All.First(c => c.Name == SandboxContent.Recruit);
        var strStat = Stats.All.First(s => s.Name == SandboxContent.Strength);
        var fire = Content.Items.All.First(i => i.Name == SandboxContent.FireI);

        ResourceManager.UnlockAbility(SandboxContent.Recruit, SandboxContent.JStr);
        JunctionManager.AssignCadence(recruit, hero, ResourceManager.UnlockedAbilities);
        InventoryManager.Add(fire, 20);
        JunctionManager.JunctionMagic(hero, strStat, fire, ResourceManager.UnlockedAbilities);

        var boosted = JunctionManager.GetStatValue(hero, SandboxContent.Strength);
        Assert.AreEqual(13, boosted);

        // Spend all Fire I (20 -> 0)
        InventoryManager.Remove(fire, 20);
        Assert.AreEqual(11, JunctionManager.GetStatValue(hero, SandboxContent.Strength));
        Assert.IsNotNull(JunctionManager.GetSpellOwner(fire.Name), "Junction slot remains bound at qty 0.");

        // Refarm restores stat automatically
        InventoryManager.Add(fire, 20);
        Assert.AreEqual(boosted, JunctionManager.GetStatValue(hero, SandboxContent.Strength));
    }

    [TestMethod]
    public void UI_ShowsOwnerBadge_InUseDropdownTag_AndSpendToWeakenWarnings()
    {
        var hero = ResourceManager.Characters[0];
        var wifu = ResourceManager.Characters[1];
        var recruit = Cadences.All.First(c => c.Name == SandboxContent.Recruit);
        var strStat = Stats.All.First(s => s.Name == SandboxContent.Strength);
        var fire = Content.Items.All.First(i => i.Name == SandboxContent.FireI);

        ResourceManager.UnlockAbility(SandboxContent.Recruit, SandboxContent.JStr);
        JunctionManager.AssignCadence(recruit, hero, ResourceManager.UnlockedAbilities);
        InventoryManager.Add(fire, 15);
        JunctionManager.JunctionMagic(hero, strStat, fire, ResourceManager.UnlockedAbilities);

        // 1. InventoryItem owner badge
        var invCut = RenderComponent<InventoryItem>(p => p.Add(x => x.Item, new ItemQuantity(fire, 15)));
        Assert.Contains("P:S", invCut.Find("[data-testid='spell-owner-badge']").TextContent);

        // 2. JunctionMenu in-use tag for another character
        var menuCut = RenderComponent<JunctionMenu>(p => p
            .Add(x => x.Character, wifu)
            .Add(x => x.Stats, Stats.All)
            .Add(x => x.Junctions, JunctionManager.Junctions)
            .Add(x => x.Spells, [new ItemQuantity(fire, 15)])
            .Add(x => x.CanJunction, s => s.Name == SandboxContent.Strength));
        Assert.Contains("[Protagonist STR]", menuCut.Markup);

        // 3. QuestCard spend-to-weaken warning
        var spellQuest = new QuestData(
            new Quest("Drain Flame", "Uses Fire I"),
            new QuestDetail(10, [new ItemQuantity(fire, 5)], [], QuestType.Single));
        var questCut = RenderComponent<QuestCard>(p => p.Add(x => x.QuestData, spellQuest));
        Assert.Contains("Uses Fire I", questCut.Find("[data-testid='spend-to-weaken-warning']").TextContent);

        // 4. RefinementCard spend-to-weaken warning
        var ability = Content.Abilities.All.First(a => a.Name == SandboxContent.RefineFire);
        var gold = Content.Items.All.First(i => i.Name == SandboxContent.Gold);
        var refinement = new RefinementData(ability, fire, new Recipe(5, gold, 100));
        var refCut = RenderComponent<RefinementCard>(p => p.Add(x => x.Refinement, refinement));
        Assert.Contains("Uses Fire I", refCut.Find("[data-testid='spend-to-weaken-warning']").TextContent);
    }
}
