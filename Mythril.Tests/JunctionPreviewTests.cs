using Bunit;
using Mythril.Blazor.Components;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>The change shown before a spell is junctioned must be the change that then happens.</summary>
[TestClass]
public class JunctionPreviewTests : BunitTestBase
{
    private Character _hero;
    private Character _other;
    private Stat _strength;
    private Stat _vitality;
    private Item _fire;
    private Item _ice;

    [TestInitialize]
    public void SetUpBoostedHeroes()
    {
        _hero = ResourceManager.Characters[0];
        _other = ResourceManager.Characters[1];
        _strength = Stats.All.First(s => s.Name == SandboxContent.Strength);
        _vitality = Stats.All.First(s => s.Name == SandboxContent.Vitality);
        _fire = Content.Items.All.First(i => i.Name == SandboxContent.FireI);
        _ice = new Item("Ice I", "Ice Spell", ItemType.Spell);
        Content.StatAugments.Load(new Dictionary<Item, StatAugment[]>
        {
            [_fire] = [new(_strength, 60), new(_vitality, 20)],
            [_ice] = [new(_strength, 30)]
        });

        // The J- abilities of these cadences also raise their stat by 1.
        Junctioner(SandboxContent.Sentinel, _hero, SandboxContent.JStr, SandboxContent.JVit);
        Junctioner(SandboxContent.Recruit, _other, SandboxContent.JStr);
        JunctionManager.AddStatBoost(_hero, SandboxContent.Strength, 20);
        GameStore.Dispatch(new SetMagicCapacityAction(1000));
        InventoryManager.Add(_fire, 50);
        InventoryManager.Add(_ice, 50);
    }

    private void Junctioner(string cadence, Character hero, params string[] abilities)
    {
        foreach (var ability in abilities) ResourceManager.UnlockAbility(cadence, ability);
        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == cadence), hero, ResourceManager.UnlockedAbilities);
    }

    private void Junction(Character hero, Stat stat, Item magic) =>
        JunctionManager.JunctionMagic(hero, stat, magic, ResourceManager.UnlockedAbilities);

    private void AssertPreviewComesTrue(int expected, Stat stat, Item magic)
    {
        var before = JunctionManager.GetStatValue(_hero, stat.Name);
        var preview = JunctionManager.GetPredictedStatDelta(_hero, stat, magic);
        Junction(_hero, stat, magic);
        Assert.AreEqual(expected, JunctionManager.GetStatValue(_hero, stat.Name) - before);
        Assert.AreEqual(expected, preview);
    }

    [TestMethod]
    public void EmptyStat_CountsCadenceAndPermanentBoosts() => AssertPreviewComesTrue(30, _strength, _fire);

    [TestMethod]
    public void WeakerSpell_ShowsTheLoss()
    {
        Junction(_hero, _strength, _fire);
        AssertPreviewComesTrue(-15, _strength, _ice);
    }

    [TestMethod]
    public void SpellFromAnotherStat_ReplacesTheOneThere()
    {
        Junction(_hero, _vitality, _fire);
        Junction(_hero, _strength, _ice);
        AssertPreviewComesTrue(15, _strength, _fire);
    }

    [TestMethod]
    public void SpellOfAnotherHero_IsSharedAndCostsThemNothing()
    {
        Junction(_other, _strength, _fire);
        Junction(_hero, _strength, _ice);
        var before = JunctionManager.GetStatValue(_other, _strength.Name);

        Assert.IsNull(JunctionManager.GetPredictedLoss(_hero, _fire));
        AssertPreviewComesTrue(15, _strength, _fire);
        Assert.AreEqual(before, JunctionManager.GetStatValue(_other, _strength.Name));
    }

    [TestMethod]
    public void SpellFromAnotherStat_ShowsWhatThatStatLoses()
    {
        Assert.IsNull(JunctionManager.GetPredictedLoss(_hero, _fire));
        Junction(_hero, _strength, _fire);
        var before = JunctionManager.GetStatValue(_hero, _strength.Name);

        var loss = JunctionManager.GetPredictedLoss(_hero, _fire)!.Value;
        Junction(_hero, _vitality, _fire);

        Assert.AreEqual((_hero.Name, _strength.Name, -30), (loss.From.Character.Name, loss.From.Stat.Name, loss.Delta));
        Assert.AreEqual(-30, JunctionManager.GetStatValue(_hero, _strength.Name) - before);
    }

    [TestMethod]
    public void SpellAlreadyThere_ChangesNothing()
    {
        Junction(_hero, _strength, _fire);
        AssertPreviewComesTrue(0, _strength, _fire);
    }

    [TestMethod]
    public void Preview_StopsAtTheHighestStat()
    {
        JunctionManager.AddStatBoost(_hero, SandboxContent.Strength, 210);
        AssertPreviewComesTrue(14, _strength, _fire);
    }

    [TestMethod]
    public void DraggingAJunctionedSpell_ShowsThePreview()
    {
        Junction(_hero, _vitality, _fire);
        DragDropService.Data = JunctionManager.FindJunction(_hero, _fire.Name);
        DragDropService.SetHoveredTarget(_hero, _strength);

        var cut = RenderComponent<CharacterDisplay>(p => p.Add(c => c.Character, _hero));

        Assert.Contains("↑30", cut.Find(".stat-delta").TextContent);
    }
}
