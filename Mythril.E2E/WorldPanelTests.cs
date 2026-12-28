using Microsoft.Playwright;

namespace Mythril.E2E;

/// <summary>Everything the panels of the world screen can do, by mouse on a desktop and by touch on a phone.</summary>
[TestClass]
public class WorldPanelTests : WorldTestBase
{
    private Task<IPage> OpenEquippedAsync(bool phone, string student = "Wifu") => OpenWorldAsync(phone, $$"""
        "UnlockedCadences": ["Recruit", "Student"], "UnlockedAbilities": ["Recruit:J-Str", "Student:Refine Fire"],
        "AssignedCadences": [{ "CadenceName": "Student", "CharacterName": "{{student}}" }],
        """, """, "Basic Gem": 5, "Fire I": 20, "Ice I": 10""");

    /// <summary>Checks that every hero's name is inside the screen, and apart from the others.</summary>
    private static async Task ExpectNamesToFitAsync(IPage page)
    {
        var boxes = new List<LocatorBoundingBoxResult>();
        foreach (var hero in new[] { "protagonist", "wifu", "himbo" })
        {
            var name = page.GetByTestId("world-hero-" + hero).Locator(".world-name");
            Assert.IsFalse(await name.EvaluateAsync<bool>("e => e.scrollWidth > e.offsetWidth + 1"), $"The name {hero} is cut.");
            boxes.Add((await name.BoundingBoxAsync())!);
        }
        foreach (var (i, box) in boxes.Index())
        {
            Assert.IsGreaterThanOrEqualTo(0, box.X);
            Assert.IsFalse(boxes.Skip(i + 1).Any(o => box.X < o.X + o.Width && o.X < box.X + box.Width && box.Y < o.Y + o.Height - 0.5 && o.Y < box.Y + box.Height - 0.5),
                "Two names cover each other.");
        }
    }

    /// <summary>The hint above the heroes changes when something is picked. A hero who moves then is missed.</summary>
    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task PickingSomething_LeavesTheHeroesWhereTheyAre(bool phone)
    {
        var page = await OpenEquippedAsync(phone);
        await page.AddStyleTagAsync(new() { Content = ".world-hint { letter-spacing: 1px; }" }); // Not every device has a font as narrow as this one's.
        await PressAsync(page.GetByTestId("world-open-workshop"), phone);
        var hero = page.GetByTestId("world-party-himbo");
        var recipe = page.GetByTestId("pick-refine-fire-(basic-gem):-fire-i");
        var before = await CentreAsync(hero);

        await DragAsync(page, recipe, hero, phone, async () =>
        {
            await Assertions.Expect(recipe).ToHaveAttributeAsync("aria-pressed", "true");
            Assert.AreEqual(before.Y, (await CentreAsync(hero)).Y, 0.5f, "During a drag.");
        });
        await Assertions.Expect(page.GetByText("Wren needs a cadence with Refine Fire.")).ToBeVisibleAsync();

        await PressAsync(recipe, phone);
        await ExpectTextAsync(page, "world-hint", "Who crafts Fire I?");
        Assert.AreEqual(before.Y, (await CentreAsync(hero)).Y, 0.5f, "After a tap.");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task OnAPhone_AllOfTheMapStaysInSightBesideAPanel()
    {
        var page = await OpenWorldAsync(phone: true);
        await PressAsync(page.GetByTestId("world-open-inventory"), phone: true);
        var panel = (await page.GetByTestId("world-panel").BoundingBoxAsync())!;
        foreach (var id in new[] { "world-hero-protagonist", "world-hero-himbo", "world-location-village", "world-location-greenwood-forest" })
        {
            var box = (await page.GetByTestId(id).BoundingBoxAsync())!;
            Assert.IsLessThanOrEqualTo(panel.Y, box.Y + box.Height, id + " is behind the panel.");
        }
        await ExpectNamesToFitAsync(page);
        await PressAsync(page.GetByTestId("world-location-village"), phone: true);
        await Assertions.Expect(page.GetByTestId("world-quest-visit-starting-town")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow("workshop", ".recipe-card, [data-testid^='pick-']", DisplayName = "Workshop")]
    [DataRow("cadences", "[data-testid^='pick-']", DisplayName = "Cadences")]
    public async Task OnAPhoneHeldSideways_TheHeadStays_AndRowsScrollClearOfIt(string panel, string rows)
    {
        var page = await OpenWorldAsync(667, 375, phone: true, """
            "UnlockedCadences": ["Recruit", "Student"], "UnlockedAbilities": ["Student:Refine Fire"],
            "AssignedCadences": [{ "CadenceName": "Student", "CharacterName": "Wifu" }],
            """, """, "Basic Gem": 5""");
        await PressAsync(page.GetByTestId("world-open-" + panel), phone: true);
        var row = page.GetByTestId("world-panel").Locator(rows).First;
        await page.GetByTestId("world-panel").EvaluateAsync("e => e.scrollTo(0, e.scrollHeight)");
        await row.EvaluateAsync("e => e.scrollIntoView({ block: 'start' })");

        await Assertions.Expect(page.GetByTestId("world-back")).ToBeInViewportAsync(new() { Ratio = 1 });
        var party = (await page.GetByTestId("world-party-himbo").BoundingBoxAsync())!;
        var box = (await row.BoundingBoxAsync())!;
        Assert.IsGreaterThanOrEqualTo(party.Y + party.Height, box.Y, "The row is behind the party.");
        await PressAsync(row, phone: true);
        await ExpectTextAsync(page, "world-hint", "Who ");
        await Assertions.Expect(page.GetByTestId("world-hint")).ToBeInViewportAsync(new() { Ratio = 1 });
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    public async Task OnAPhoneHeldSideways_NamesFit_AndMagicIsDraggedOntoAStat()
    {
        var page = await OpenWorldAsync(667, 375, phone: true, """
            "UnlockedCadences": ["Recruit"], "UnlockedAbilities": ["Recruit:J-Str"],
            "AssignedCadences": [{ "CadenceName": "Recruit", "CharacterName": "Himbo" }],
            """, """, "Fire I": 20""");
        await ExpectNamesToFitAsync(page);
        await PressAsync(page.GetByTestId("world-hero-himbo"), phone: true);
        await ExpectNamesToFitAsync(page);

        var spell = page.GetByTestId("inventory-item-fire-i");
        await spell.ScrollIntoViewIfNeededAsync();
        var strength = page.GetByTestId("world-stat-strength");
        await DragAsync(page, spell, strength, phone: true);
        await Assertions.Expect(strength).ToContainTextAsync("Fire I");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task PickedMagic_ShowsWhatItsStatWouldLose(bool phone)
    {
        var page = await OpenWorldAsync(phone, """
            "UnlockedCadences": ["Recruit", "The Sentinel"], "UnlockedAbilities": ["Recruit:J-Str", "The Sentinel:J-Vit"],
            "AssignedCadences": [{ "CadenceName": "Recruit", "CharacterName": "Himbo" }, { "CadenceName": "The Sentinel", "CharacterName": "Wifu" }],
            "Junctions": [{ "CharacterName": "Himbo", "StatName": "Strength", "MagicName": "Fire I" }],
            """, """, "Fire I": 20""");
        await PressAsync(page.GetByTestId("world-hero-wifu"), phone);
        var loss = page.GetByTestId("world-stat-loss");
        await Assertions.Expect(loss).ToHaveCountAsync(0);
        await PressAsync(page.GetByTestId("inventory-item-fire-i"), phone);
        await Assertions.Expect(loss).ToContainTextAsync("Wren's Strength has it now and would change by −");

        await PressAsync(page.GetByTestId("world-party-himbo"), phone);
        await Assertions.Expect(page.GetByTestId("world-stat-strength").GetByTestId("world-stat-delta")).ToHaveClassAsync("loss");
        await AssertHealthyAsync(page);
    }

    private static async Task ExpectTextAsync(IPage page, string testId, string text) =>
        await Assertions.Expect(page.GetByTestId(testId)).ToContainTextAsync(text);

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task HeroPanel_CancelsATask(bool phone)
    {
        var page = await OpenWorldAsync(phone);
        await PressAsync(page.GetByTestId("world-location-greenwood-forest"), phone);
        await PressAsync(page.GetByTestId("world-quest-chop-wood"), phone);
        await PressAsync(page.GetByTestId("world-party-wifu"), phone);
        await ExpectTextAsync(page, "world-party-wifu", "Walking to");

        await PressAsync(page.GetByTestId("world-party-wifu"), phone);
        await ExpectTextAsync(page, "world-task-0", "Chop Wood");
        await PressAsync(page.GetByTestId("world-cancel-0"), phone);

        await Assertions.Expect(page.GetByTestId("world-task-0")).ToHaveCountAsync(0);
        await ExpectTextAsync(page, "world-party-wifu", "Idle in Village");
        await PressAsync(page.GetByTestId("world-back"), phone);
        await Assertions.Expect(page.GetByTestId("world-quest-chop-wood")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Cadences_AreEquippedResearchedAndUnequipped(bool phone)
    {
        var page = await OpenEquippedAsync(phone);
        await PressAsync(page.GetByTestId("world-open-cadences"), phone);
        await ExpectTextAsync(page, "world-party-himbo", "No cadence");

        await PressAsync(page.GetByTestId("pick-recruit"), phone);
        await ExpectTextAsync(page, "world-hint", "Who equips Recruit?");
        await PressAsync(page.GetByTestId("world-party-himbo"), phone);
        await ExpectTextAsync(page, "world-party-himbo", "Recruit");

        await DragAsync(page, page.GetByTestId("pick-student"), page.GetByTestId("world-party-protagonist"), phone);
        await ExpectTextAsync(page, "world-party-protagonist", "Student");
        await ExpectTextAsync(page, "world-party-wifu", "No cadence");

        await PressAsync(page.GetByTestId("cadence-toggle-recruit"), phone);
        await Assertions.Expect(page.GetByTestId("cadence-toggle-recruit")).ToHaveAttributeAsync("aria-expanded", "true");
        await PressAsync(page.GetByTestId("pick-recruit-autoquest-i"), phone);
        await PressAsync(page.GetByTestId("world-party-himbo"), phone);
        await Assertions.Expect(page.GetByTestId("pick-recruit-autoquest-i")).ToHaveCountAsync(0);

        await PressAsync(page.GetByTestId("world-party-himbo"), phone);
        await ExpectTextAsync(page, "world-task-0", "AutoQuest I");
        await PressAsync(page.GetByTestId("world-unequip-recruit"), phone);
        await Assertions.Expect(page.GetByTestId("world-unequip-recruit")).ToHaveCountAsync(0);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Magic_IsJunctionedAndRemoved_WithAPreview(bool phone)
    {
        var page = await OpenEquippedAsync(phone);
        await PressAsync(page.GetByTestId("world-open-cadences"), phone);
        await PressAsync(page.GetByTestId("pick-recruit"), phone);
        await PressAsync(page.GetByTestId("world-party-himbo"), phone);
        await PressAsync(page.GetByTestId("world-party-himbo"), phone);

        var strength = page.GetByTestId("world-stat-strength");
        var preview = page.GetByTestId("world-stat-delta");
        await Assertions.Expect(preview).ToHaveCountAsync(0);
        await PressAsync(page.GetByTestId("inventory-item-fire-i"), phone);
        await Assertions.Expect(preview).ToHaveCountAsync(1); // The other stats are locked.
        await Assertions.Expect(preview).ToHaveClassAsync("gain");
        await PressAsync(strength, phone);
        await Assertions.Expect(strength).ToContainTextAsync("Fire I");
        await Assertions.Expect(preview).ToHaveCountAsync(0);

        await DragAsync(page, page.GetByTestId("inventory-item-ice-i"), strength, phone, async () =>
            await Assertions.Expect(preview).ToHaveClassAsync("loss"));
        await Assertions.Expect(strength).ToContainTextAsync("Ice I");
        await Assertions.Expect(preview).ToHaveCountAsync(0);

        await PressAsync(page.GetByTestId("world-junction"), phone);
        await PressAsync(strength, phone);
        await Assertions.Expect(strength).ToContainTextAsync("Empty");
        await Assertions.Expect(page.GetByTestId("world-junction")).ToHaveCountAsync(0);
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Messages_LeaveTheBarAndThePanelFree(bool phone)
    {
        var page = await OpenEquippedAsync(phone);
        await PressAsync(page.GetByTestId("world-open-cadences"), phone);
        var bar = (await page.GetByTestId("world-open-locations").Locator("..").BoundingBoxAsync())!;
        var panel = (await page.GetByTestId("world-panel").BoundingBoxAsync())!;
        await PressAsync(page.GetByTestId("pick-recruit"), phone);
        await PressAsync(page.GetByTestId("world-party-himbo"), phone);

        var message = page.GetByTestId("notice-floats");
        await Assertions.Expect(message).ToHaveTextAsync("Recruit");
        var box = (await message.BoundingBoxAsync())!;
        foreach (var other in new[] { bar, panel })
        {
            var overlaps = box.X < other.X + other.Width && other.X < box.X + box.Width
                && box.Y < other.Y + other.Height && other.Y < box.Y + box.Height;
            Assert.IsFalse(overlaps, $"The message at {box.X}, {box.Y} covers what is at {other.X}, {other.Y}.");
        }

        await PressAsync(page.GetByTestId("world-open-inventory"), phone);
        await Assertions.Expect(page.GetByTestId("inventory-search")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task AutoQuest_IsSwitchedOnAndOff(bool phone)
    {
        var page = await OpenWorldAsync(phone, """
            "UnlockedCadences": ["Recruit"], "UnlockedAbilities": ["Recruit:AutoQuest I"],
            "AssignedCadences": [{ "CadenceName": "Recruit", "CharacterName": "Wifu" }],
            "CharacterLocations": { "Wifu": "Greenwood Forest" }, "LastFinishedActivities": { "Wifu_0": "Chop Wood" },
            """);
        await PressAsync(page.GetByTestId("world-hero-himbo"), phone);
        await Assertions.Expect(page.GetByTestId("hero-stats")).ToBeVisibleAsync();
        await Assertions.Expect(page.GetByTestId("world-auto")).ToHaveCountAsync(0);

        await PressAsync(page.GetByTestId("world-party-wifu"), phone);
        var auto = page.GetByTestId("world-auto");
        await Assertions.Expect(auto).ToHaveTextAsync("Auto-quest: off");
        await ExpectTextAsync(page, "world-party-wifu", "Idle");

        await PressAsync(auto, phone);
        await Assertions.Expect(auto).ToHaveTextAsync("Auto-quest: on");
        await ExpectTextAsync(page, "world-task-0", "Chop Wood");

        await PressAsync(auto, phone);
        await Assertions.Expect(auto).ToHaveTextAsync("Auto-quest: off");
        await PressAsync(page.GetByTestId("world-cancel-0"), phone);
        await ExpectTextAsync(page, "world-party-wifu", "Idle");
        await page.WaitForTimeoutAsync(500);
        await ExpectTextAsync(page, "world-party-wifu", "Idle");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Workshop_CraftsWithTheRightHero(bool phone)
    {
        var page = await OpenEquippedAsync(phone);
        await PressAsync(page.GetByTestId("world-open-workshop"), phone);
        var recipe = page.GetByTestId("pick-refine-fire-(basic-gem):-fire-i");

        await DragAsync(page, recipe, page.GetByTestId("world-party-himbo"), phone);
        await Assertions.Expect(page.GetByText("Wren needs a cadence with Refine Fire.")).ToBeVisibleAsync();
        await ExpectTextAsync(page, "world-party-himbo", "Idle");

        await PressAsync(recipe, phone);
        await ExpectTextAsync(page, "world-hint", "Who crafts Fire I?");
        await PressAsync(page.GetByTestId("world-party-wifu"), phone);
        await ExpectTextAsync(page, "world-party-wifu", "Refine Fire");
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task Inventory_NamesPinsAndHandsOverItems(bool phone)
    {
        var page = await OpenEquippedAsync(phone);
        await PressAsync(page.GetByTestId("world-open-inventory"), phone);
        await PressAsync(page.GetByTestId("inventory-item-basic-gem"), phone);
        await ExpectTextAsync(page, "world-hint", "Basic Gem:");
        await PressAsync(page.GetByTestId("world-pin"), phone);
        await Assertions.Expect(page.GetByTestId("inventory-item-basic-gem").GetByTestId("pin-icon")).ToBeVisibleAsync();

        await PressAsync(page.GetByTestId("inventory-tab-magic"), phone);
        await DragAsync(page, page.GetByTestId("inventory-item-fire-i"), page.GetByTestId("world-party-wifu"), phone);
        await ExpectTextAsync(page, "world-hint", "Fire I:");
        await Assertions.Expect(page.GetByTestId("hero-stats")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Desktop")]
    [DataRow(true, DisplayName = "Phone")]
    public async Task LocationList_ReachesPlacesThatAreNotDrawn(bool phone)
    {
        var page = await OpenAsync("", "world-screen", phone ? 390 : 1366, phone ? 844 : 768, phone, $$"""
            { "HasSeenPaceNote": true, "CompletedQuests": ["Prologue", "Tutorial Section", "Learn about the Mines"], "LastSaveTime": "{{SaveTime}}" }
            """);
        await PressAsync(page.GetByTestId("world-open-locations"), phone);
        await ExpectTextAsync(page, "world-list-village", "Ash, Rowan, Wren here");
        await PressAsync(page.GetByTestId("world-list-forgotten-mines"), phone);

        await PressAsync(page.GetByTestId("world-quest-hunt-bats"), phone);
        await PressAsync(page.GetByTestId("world-party-protagonist"), phone);
        await ExpectTextAsync(page, "world-party-protagonist", "Walking to Forgotten Mines");

        await PressAsync(page.GetByTestId("world-crumb-map"), phone);
        await Assertions.Expect(page.GetByTestId("world-panel")).ToHaveCountAsync(0);
        await Assertions.Expect(page.GetByTestId("world-hero-protagonist")).ToBeVisibleAsync();
        await AssertHealthyAsync(page);
    }

    /// <summary>Without a mouse, a closed cadence is one button. It used to be passed as a row of buttons that nobody could see.</summary>
    [TestMethod]
    public async Task Keyboard_OpensACadence_AndSkipsWhatIsClosed()
    {
        var page = await OpenWorldAsync(phone: false, """
            "UnlockedCadences": ["Recruit", "Student"],
            """);
        await PressAsync(page.GetByTestId("world-open-cadences"), phone: false);
        await page.GetByTestId("cadence-toggle-recruit").FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(page.GetByTestId("pick-student")).ToBeFocusedAsync();

        await page.GetByTestId("cadence-toggle-recruit").PressAsync("Enter");
        await Assertions.Expect(page.GetByTestId("pick-recruit-autoquest-i")).ToBeVisibleAsync();
        await page.GetByTestId("pick-recruit-autoquest-i").PressAsync("Enter");
        await ExpectTextAsync(page, "world-hint", "Who ");
        await AssertHealthyAsync(page);
    }

    /// <summary>In a list that scrolls, a card used to stay as low as its smallest height, with the text over its frame.</summary>
    [TestMethod]
    public async Task Recipes_FitIntoTheirCards()
    {
        var page = await OpenWorldAsync(phone: true, """
            "UnlockedCadences": ["Student", "Apprentice", "Mythril Weaver"],
            "UnlockedAbilities": ["Student:Refine Fire", "Student:Refine Mixology", "Apprentice:Refine Wood", "Apprentice:Refine Scrap", "Mythril Weaver:Mass Refine"],
            "AssignedCadences": [{ "CadenceName": "Student", "CharacterName": "Wifu" }, { "CadenceName": "Apprentice", "CharacterName": "Wifu" },
              { "CadenceName": "Mythril Weaver", "CharacterName": "Wifu" }],
            "Junctions": [{ "CharacterName": "Wifu", "StatName": "Strength", "MagicName": "Fire I" }],
            """, """, "Fire I": 20""");
        await PressAsync(page.GetByTestId("world-open-workshop"), phone: true);
        var cards = page.Locator("[data-testid^=refinement-card-]");
        await Assertions.Expect(cards.First.GetByTestId("hero-bonus")).ToBeVisibleAsync();
        Assert.IsTrue(await page.EvaluateAsync<bool>("() => { const list = document.querySelector('.world-panel .px-scroll'); return list.scrollHeight > list.clientHeight; }"), "The list is long enough to scroll.");
        var low = await cards.EvaluateAllAsync<string[]>("cards => cards.filter(c => c.querySelector('.about').offsetHeight > c.clientHeight).map(c => c.dataset.testid)");
        Assert.IsEmpty(low, string.Join(", ", low));
        await AssertHealthyAsync(page);
    }
}
