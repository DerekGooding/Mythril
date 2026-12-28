using Bunit;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using Mythril.Blazor.Components;
using Mythril.Blazor.Services;
using Mythril.Data;

namespace Mythril.Tests;

[TestClass]
public class SharedSpellTests : BunitTestBase
{
    private Character Ash => ResourceManager.Characters[0];
    private Character Rowan => ResourceManager.Characters[1];
    private Item Fire => Content.Items.All.First(i => i.Name == SandboxContent.FireI);
    private Stat Stat(string name) => Stats.All.First(s => s.Name == name);

    // Ash can junction Strength and Magic, and Rowan Strength.
    private void ShareFire()
    {
        void Learn(string cadence, string ability, Character hero)
        {
            ResourceManager.UnlockAbility(cadence, ability);
            JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == cadence), hero, ResourceManager.UnlockedAbilities);
        }
        Learn(SandboxContent.Recruit, SandboxContent.JStr, Ash);
        Learn(SandboxContent.Arcanist, SandboxContent.JMag, Ash);
        Learn(SandboxContent.Sentinel, SandboxContent.JStr, Rowan);
        InventoryManager.Add(Fire, 30);
        DashboardViewModel.Junction(Ash, SandboxContent.Strength, Fire);
        DashboardViewModel.Junction(Rowan, SandboxContent.Strength, Fire);
    }

    private string JunctionsText => string.Join(", ", JunctionManager.Junctions.Select(j => $"{ResourceManager.GetHeroName(j.Character)} {j.Stat.Name}").Order());

    private List<string> TakeMessages()
    {
        var messages = new List<string>();
        while (SnackbarService.TryDequeue(out var message)) messages.Add(message!.Message);
        return messages;
    }

    [TestMethod]
    public void SeveralHeroes_CanHaveTheSameSpell()
    {
        ShareFire();

        Assert.AreEqual("Ash Strength, Rowan Strength", JunctionsText);
        Assert.AreEqual(14, JunctionManager.GetStatValue(Ash, SandboxContent.Strength));
        Assert.AreEqual(14, JunctionManager.GetStatValue(Rowan, SandboxContent.Strength));
        CollectionAssert.AreEqual(new[] { "Ash junctioned Fire I to Strength", "Rowan junctioned Fire I to Strength" }, TakeMessages());
        Assert.HasCount(2, RenderComponent<InventoryItem>(p => p.Add(x => x.Item, new ItemQuantity(Fire, 30))).FindAll("[data-testid='spell-owner-badge']"));
    }

    [TestMethod]
    public async Task SharedSpell_IsStillSharedAfterLoading_ButNeverOnTwoStatsOfOneHero()
    {
        string? stored = null;
        JSRuntimeMock.Setup(j => j.InvokeAsync<IJSVoidResult>("localStorage.setItem", It.IsAny<object?[]>()))
            .Callback<string, object?[]>((_, args) => stored = args[1]?.ToString()).ReturnsAsync(Mock.Of<IJSVoidResult>());
        JSRuntimeMock.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>())).ReturnsAsync(() => stored!);
        PersistenceService Persistence() => new(JSRuntimeMock.Object, ResourceManager, GameStore, Content);
        ShareFire();
        var twice = new Junction(Ash, Stat(SandboxContent.Magic), Fire);
        GameStore.Dispatch(new SetStateAction(GameStore.State with { Junctions = GameStore.State.Junctions.Add(twice) }));

        await Persistence().SaveAsync();
        GameStore.Dispatch(new SetStateAction(GameState.Initial));
        await Persistence().LoadAsync();

        Assert.AreEqual("Ash Strength, Rowan Strength", JunctionsText);
    }

    [TestMethod]
    public void MovingASpellToAnotherStat_TakesItOnlyFromThatHero()
    {
        ShareFire();
        TakeMessages();
        DashboardViewModel.Junction(Ash, SandboxContent.Magic, Fire);

        Assert.AreEqual("Ash Magic, Rowan Strength", JunctionsText);
        Assert.AreEqual("Ash moved Fire I from Strength to Magic", TakeMessages().Single());
    }

    [TestMethod]
    public void SpendingASharedSpell_WeakensEveryoneWhoHasIt_AndTheCardSaysSo()
    {
        ShareFire();
        var quest = new QuestData(new Quest("Drain Flame", ""), new QuestDetail(10, [new ItemQuantity(Fire, 30)], [], QuestType.Single));

        var card = RenderComponent<Mythril.Blazor.World.QuestDetails>(p => p.Add(x => x.Quest, quest));
        Assert.AreEqual("Spends Fire I, which raises Ash's Strength (14 → 11) and Rowan's Strength (14 → 11)", card.Find("[data-testid='quest-spends']").TextContent.Trim());
        ResourceManager.StartQuest(quest, Ash);

        Assert.AreEqual(11, JunctionManager.GetStatValue(Ash, SandboxContent.Strength));
        Assert.AreEqual(11, JunctionManager.GetStatValue(Rowan, SandboxContent.Strength));
    }

    [TestMethod]
    public void ASpellOfThreeHeroes_ShowsTheirInitials_AndListsAllThreeInTheWarning()
    {
        ShareFire();
        var wren = ResourceManager.Characters[2];
        ResourceManager.UnlockAbility(SandboxContent.Arcanist, SandboxContent.JStr);
        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == SandboxContent.Arcanist), wren, ResourceManager.UnlockedAbilities);
        DashboardViewModel.Junction(wren, SandboxContent.Strength, Fire);
        var quest = new QuestData(new Quest("Drain Flame", ""), new QuestDetail(10, [new ItemQuantity(Fire, 30)], [], QuestType.Single));

        var slot = RenderComponent<Mythril.Blazor.World.ItemSlot>(p => p
            .AddCascadingValue(new Mythril.Blazor.World.WorldPick(() => { })).Add(x => x.Stack, new ItemQuantity(Fire, 30)));

        Assert.AreEqual("A R W", slot.Find("[data-testid='spell-owner-badge']").TextContent);
        Assert.EndsWith("Ash's Strength (14 → 11), Rowan's Strength (14 → 11) and Wren's Strength (14 → 11)", ResourceManager.DescribeSpentSpells(quest).Single());
    }

    [TestMethod]
    public void SpendingASpell_WarnsOnlyAboutHeroesWhoseStatFalls()
    {
        ShareFire();
        JunctionManager.AddStatBoost(Ash, SandboxContent.Strength, 255);
        var quest = new QuestData(new Quest("Drain Flame", ""), new QuestDetail(10, [new ItemQuantity(Fire, 30)], [], QuestType.Single));

        Assert.AreEqual("Spends Fire I, which raises Rowan's Strength (14 → 11)", ResourceManager.DescribeSpentSpells(quest).Single());

        JunctionManager.AddStatBoost(Rowan, SandboxContent.Strength, 255);
        Assert.IsEmpty(ResourceManager.DescribeSpentSpells(quest));
    }

    [TestMethod]
    public void WorkUnderWay_GoesOn_WhenAnotherHeroSpendsTheSpellItNeeded()
    {
        ShareFire();
        var hard = new QuestData(new Quest("Hard Work", ""), new QuestDetail(100, [], [], QuestType.Single, RequiredStats: new() { [SandboxContent.Strength] = 14 }));
        ResourceManager.StartQuest(hard, Rowan);
        ResourceManager.StartQuest(new QuestData(new Quest("Drain Flame", ""), new QuestDetail(10, [new ItemQuantity(Fire, 30)], [], QuestType.Single)), Ash);

        // Any change of equipment makes the game look at Rowan's work again.
        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == SandboxContent.Student), Rowan, ResourceManager.UnlockedAbilities);

        Assert.HasCount(2, ResourceManager.ActiveQuests);
        Assert.IsFalse(ResourceManager.MeetsRequirements(hard, Rowan), "Rowan couldn't start it again.");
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
        Assert.IsNotNull(JunctionManager.FindJunction(hero, fire.Name), "Junction slot remains bound at qty 0.");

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
        Assert.Contains("A:S", invCut.Find("[data-testid='spell-owner-badge']").TextContent);

        // 2. JunctionMenu in-use tag for another character
        var menuCut = RenderComponent<JunctionMenu>(p => p
            .Add(x => x.Character, wifu)
            .Add(x => x.Stats, Stats.All)
            .Add(x => x.Junctions, JunctionManager.Junctions)
            .Add(x => x.Spells, [new ItemQuantity(fire, 15)])
            .Add(x => x.CanJunction, s => s.Name == SandboxContent.Strength));
        Assert.Contains("[Ash STR]", menuCut.Markup);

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
