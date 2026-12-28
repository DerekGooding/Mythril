using System.Text.RegularExpressions;
using Bunit;
using Mythril.Blazor.Components;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>The cards in the panels of the world screen.</summary>
[TestClass]
public partial class PanelCardTests : BunitTestBase
{
    private readonly WorldPick _pick = new(() => { });

    private Item Item(string name) => Content.Items.All.First(i => i.Name == name);
    private Cadence Student => Cadences.All.First(c => c.Name == SandboxContent.Student);
    private static string Id(string name) => $"[data-testid='{name}']";

    [GeneratedRegex("<PixelIcon Name=\"([a-z-]+)\"")]
    private static partial Regex IconName();

    [TestMethod]
    public void EveryIcon_IsDrawn()
    {
        var names = Directory.GetFiles(Path.Combine(RepoPaths.WwwRoot, ".."), "*.razor", SearchOption.AllDirectories)
            .SelectMany(f => IconName().Matches(File.ReadAllText(f))).Select(m => m.Groups[1].Value).Distinct().ToList();

        Assert.IsGreaterThan(10, names.Count);
        foreach (var name in names) Assert.IsGreaterThan(0, PixelIcons.Get(name).Width, name);
    }

    [TestMethod]
    public void Cadence_OpensByItsHead_AndByItsButton()
    {
        var card = RenderComponent<CadenceCard>(p => p.AddCascadingValue(_pick).Add(c => c.Cadence, Student));
        AngleSharp.Dom.IElement Toggle() => card.Find(Id($"cadence-toggle-{WorldPick.IdOf(Student)}"));

        Assert.AreEqual("false", Toggle().GetAttribute("aria-expanded"));
        Assert.IsEmpty(card.FindComponents<AbilityCard>());
        Toggle().Click();
        Assert.AreEqual("true", Toggle().GetAttribute("aria-expanded"));
        Assert.HasCount(Student.Abilities.Length, card.FindComponents<AbilityCard>());
        card.Find(".head").Click();
        Assert.AreEqual("false", Toggle().GetAttribute("aria-expanded"));
    }

    [TestMethod]
    public void CadenceSearch_FindsAnAbility()
    {
        var panel = RenderComponent<CadencePanel>(p => p.AddCascadingValue(_pick).Add(c => c.UnlockedCadences, Cadences.All));
        var all = panel.FindComponents<CadenceCard>().Count;
        panel.Find(Id("cadence-ability-search")).Input(SandboxContent.RefineFire);

        var found = panel.FindComponents<CadenceCard>().Select(c => c.Instance.Cadence.Name).ToList();
        Assert.IsLessThan(all, found.Count);
        Assert.Contains(SandboxContent.Student, found);
    }

    [TestMethod]
    public void Recipe_ShowsWhoCanCraftIt_AndCanBeAFavourite()
    {
        ResourceManager.UnlockCadence(Student);
        ResourceManager.UnlockAbility(SandboxContent.Student, SandboxContent.RefineFire);
        var workshop = RenderComponent<Workshop>(p => p.AddCascadingValue(_pick).Add(w => w.UnlockedAbilities, [$"{SandboxContent.Student}:{SandboxContent.RefineFire}"]));
        Assert.AreEqual($"Equip {SandboxContent.Student} to craft", workshop.Find(Id("refinement-needs-cadence")).TextContent.Trim());
        Assert.IsEmpty(workshop.FindComponents<HeroPortrait>());

        JunctionManager.AssignCadence(Student, ResourceManager.Characters[0], ResourceManager.UnlockedAbilities);
        var card = RenderComponent<RecipeCard>(p => p.AddCascadingValue(_pick).Add(c => c.Recipe, workshop.FindComponent<RecipeCard>().Instance.Recipe));
        Assert.HasCount(1, card.FindComponents<HeroPortrait>());

        Assert.AreEqual("false", card.Find(".star").GetAttribute("aria-pressed"));
        card.Find(".star").Click();
        Assert.AreEqual("true", card.Find(".star").GetAttribute("aria-pressed"));
        Assert.HasCount(1, ResourceManager.StarredRecipes);
    }

    [TestMethod]
    public void Item_IsPickedByATap_AndTellsWhenItIsFull()
    {
        var stack = new ItemQuantity(Item(SandboxContent.FireI), 12_300);
        var slot = RenderComponent<ItemSlot>(p => p.AddCascadingValue(_pick).Add(s => s.Stack, stack));

        Assert.AreEqual("12.3k", slot.Find("strong").TextContent);
        slot.Find("button").Click();
        Assert.IsTrue(_pick.IsPicked(stack));
        Assert.IsEmpty(slot.FindAll(Id("pin-icon")));
        InventoryManager.TogglePin(stack.Item.Name);
        slot.Render();
        Assert.IsNotEmpty(slot.FindAll(Id("pin-icon")));
    }

    [TestMethod]
    public void OldScreen_KeepsItsOwnCards()
    {
        ResourceManager.UnlockCadence(Student);
        ResourceManager.UnlockAbility(SandboxContent.Student, SandboxContent.RefineFire);
        Assert.IsEmpty(RenderComponent<CadencePanel>(p => p.Add(c => c.UnlockedCadences, Cadences.All)).FindComponents<CadenceCard>());
        Assert.IsEmpty(RenderComponent<Workshop>(p => p.Add(w => w.UnlockedAbilities, ResourceManager.UnlockedAbilities)).FindComponents<RecipeCard>());
        Assert.IsEmpty(RenderOldScreen().FindAll(".pixel, .px-button, .px-frame:not(.filter-button > *)")); // Both screens share the filter buttons.
    }
}
