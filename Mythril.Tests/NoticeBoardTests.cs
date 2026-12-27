using Bunit;
using Mythril.Blazor.ViewModels;
using Mythril.Blazor.World;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>Where the world screen shows what, for how long, and in which order.</summary>
[TestClass]
public class NoticeBoardTests : BunitTestBase
{
    private NoticeBoard Board => DashboardViewModel.Notices;
    private string Hero => ResourceManager.Characters[0].Name;
    private static readonly Item _log = new("Log", "", ItemType.Material), _gold = new("Gold", "", ItemType.Currency), _fire = new("Fire I", "", ItemType.Spell);

    private static Notice Done(string quest, params string[] opened) =>
        new(opened.Length > 0 ? NoticeKind.Opened : NoticeKind.Done, $"Completed: {quest}") { Text = quest, Opened = opened };

    private string? Banner => Board.Banner?.Notice.Text;

    [TestMethod]
    public void RepeatedReward_RisesFromItsHero_WithoutABanner()
    {
        Board.Add(new(NoticeKind.Reward, "Completed: Chop Wood") { Hero = Hero, Items = [new(_log, 10), new(_gold, 5)] });

        Assert.AreSequenceEqual(new[] { "+10", "+5" }, Board.Floats.Select(f => f.Text));
        Assert.IsTrue(Board.Floats.All(f => f.Hero == Hero));
        Assert.IsNull(Board.Banner);

        Board.Tick(NoticeBoard.FloatSeconds);
        Assert.IsEmpty(Board.Floats);
    }

    [TestMethod]
    public void Rewards_NeverPileUpOnAHero()
    {
        for (var i = 1; i <= 9; i++) Board.Add(new(NoticeKind.Reward, "") { Hero = Hero, Items = [new(_log, i)] });
        Assert.AreSequenceEqual(new[] { "+6", "+7", "+8", "+9" }, Board.Floats.Select(f => f.Text));
    }

    [TestMethod]
    public void HeroOutsideTheScene_GetsASmallPortrait_ThatAddsUpTheirRewards()
    {
        Board.SetScene("Somewhere else");
        Board.Add(new(NoticeKind.Reward, "") { Hero = Hero, Items = [new(_log, 10)] });
        Board.Add(new(NoticeKind.Reward, "") { Hero = Hero, Items = [new(_log, 10), new(_gold, 1)] });

        Assert.IsEmpty(Board.Floats);
        Assert.IsNull(Board.Banner);
        Assert.AreSequenceEqual(new[] { new ItemQuantity(_log, 20), new ItemQuantity(_gold, 1) }, Board.Chips.Single().Items);
        Board.Tick(NoticeBoard.ChipSeconds);
        Assert.IsEmpty(Board.Chips);
    }

    [TestMethod]
    public void QuestDoneOutsideTheScene_ShowsItsHeroAndRewardInTheBanner()
    {
        Board.SetScene("Somewhere else");
        Board.Add(Done("Prologue") with { Hero = Hero, Items = [new(_gold, 300)] });

        Assert.AreEqual(Hero, Board.Banner!.Notice.Hero);
        Assert.HasCount(1, Board.Banner.Notice.Items);
        Assert.IsEmpty(Board.Chips);
    }

    [TestMethod]
    public void QuestWithAStory_LeavesItsNameToTheStoryCard()
    {
        Board.Add(Done("Prologue") with { Hero = Hero, HasStory = true, Items = [new(_gold, 300)] });
        Assert.IsNull(Board.Banner);
        Assert.HasCount(1, Board.Floats);
        Assert.Contains("Completed: Prologue", Board.Spoken.Select(s => s.Message));

        Board.Add(Done("Prologue", "New place: Village") with { Hero = Hero, HasStory = true });
        Assert.AreEqual("", Banner);
        Assert.AreSequenceEqual(new[] { "New place: Village" }, Board.Banner!.Notice.Opened);
        Assert.IsNull(Board.Banner.Notice.Hero);
    }

    [TestMethod]
    public void QuestWithAStory_OutsideTheScene_ShowsOnlyWhatTheStoryCardDoesNotSay()
    {
        Board.SetScene("Somewhere else");
        var notice = Done("Prologue") with { Hero = Hero, HasStory = true, Items = [new(_gold, 300)] };
        Board.Add(notice);
        Assert.IsNull(Board.Banner);
        Assert.HasCount(1, Board.Chips);

        Board.Clear();
        Board.Add(notice with { Kind = NoticeKind.Opened, Opened = ["New place: Village"] });
        Assert.IsEmpty(Board.Chips);
        Assert.AreEqual((Hero, "", 1), (Board.Banner!.Notice.Hero, Banner, Board.Banner.Notice.Items.Count));
    }

    [TestMethod]
    public void News_ThatHasToWait_IsJoined()
    {
        Board.Add(Done("One"));
        Board.Add(Done("Two", "New place: Village"));
        Board.Add(Done("Three", "New cadence: Recruit"));
        Board.Add(new(NoticeKind.Info, "Saved"));
        Assert.AreEqual("One", Banner);

        Board.Tick(5);
        Assert.AreEqual("Two, Three", Banner);
        Assert.AreEqual(2, Board.Banner!.Notice.Count);
        Assert.AreSequenceEqual(new[] { "New place: Village", "New cadence: Recruit" }, Board.Banner!.Notice.Opened);
        Board.Tick(10);
        Assert.AreEqual("Saved", Banner);
        Board.Tick(5);
        Assert.IsNull(Board.Banner);
    }

    [TestMethod]
    public void Refusal_IsSaidByAVisibleHero_AndOtherwiseGoesBeforeAllNews()
    {
        var refusal = new Notice(NoticeKind.Refused, "Ash is busy.") { Hero = Hero, Text = "I'm busy." };
        Board.Add(refusal);
        Assert.AreEqual("I'm busy.", Board.Bubbles[Hero].Notice.Text);
        Assert.IsNull(Board.Banner);

        Board.Clear();
        Board.SetScene("Somewhere else");
        Board.Add(Done("One"));
        Board.Add(refusal);
        Assert.IsEmpty(Board.Bubbles);
        Assert.AreEqual("I'm busy.", Banner);
        Assert.AreEqual(Hero, Board.Banner!.Notice.Hero);
        Board.Tick(5);
        Assert.AreEqual("One", Banner, "What it interrupted comes back.");
    }

    [TestMethod]
    public void Bubble_BecomesABanner_WhenItsHeroLeavesTheScreen()
    {
        Board.Add(new(NoticeKind.Stopped, "Ash stopped.") { Hero = Hero });
        Board.SetScene("Somewhere else");
        Assert.IsEmpty(Board.Bubbles);
        Assert.AreEqual("Ash stopped.", Banner);
    }

    [TestMethod]
    public void LostMagic_IsShownEveryTime_ButSaidOnceAMinute()
    {
        var full = new Notice(NoticeKind.Full, "Lost 1x Fire I.") { Hero = Hero, Items = [new(_fire)] };
        Board.Add(full);
        Board.Tick(1);
        Board.Add(full);
        Assert.HasCount(2, Board.Floats);
        Assert.HasCount(1, Board.Spoken);

        Board.Tick(NoticeBoard.FullSeconds);
        Board.Add(full);
        Assert.HasCount(2, Board.Spoken);
    }

    [TestMethod]
    public void RepeatedRewards_AreSpokenTogether_NowAndThen()
    {
        void Earn() => Board.Add(new(NoticeKind.Reward, "") { Hero = Hero, Items = [new(_log, 10)] });
        Earn();
        Board.Tick(1);
        Assert.AreEqual("Earned: 10 Log", Board.Spoken.Single().Message);

        for (var i = 0; i < 25; i++)
        {
            Earn();
            Board.Tick(1);
        }
        Assert.HasCount(1, Board.Spoken);
        Board.Tick(5);
        Assert.AreEqual("Earned: 250 Log", Board.Spoken[^1].Message);
    }

    [TestMethod]
    public void Banner_SaysShortlyWhatOpened()
    {
        var notices = RenderComponent<WorldNotices>(p => p.Add(n => n.Board, Board));
        Board.Add(Done("Prologue", "New place: Village", "New place: Mines", "New cadence: Recruit"));
        notices.WaitForAssertion(() => Assert.AreEqual("New places: Village, Mines and 1 more", notices.Find("em").TextContent));
        Assert.AreEqual("Quest complete", notices.Find("strong").TextContent);
    }

    // --- What becomes which notice ---

    private readonly List<Notice> _notices = [];

    private QuestData QuestTask(string name)
    {
        var quest = Content.Quests.All.First(q => q.Name == name);
        return new QuestData(quest, Content.QuestDetails[quest]);
    }

    private async Task<Notice> FinishAsync(IGameTask task)
    {
        SnackbarService.GiveTo(_notices.Add);
        ResourceManager.StartQuest(task, ResourceManager.Characters[0]);
        for (var i = 0; i < 200 && ResourceManager.ActiveQuests.Count > 0; i++) await DashboardViewModel.TickOnceAsync(1);
        return _notices.Last(n => n.Kind != NoticeKind.Arrived);
    }

    [TestMethod]
    public async Task OneTimeQuest_IsNews_AndOpensSomething()
    {
        var notice = await FinishAsync(QuestTask(SandboxContent.Prologue));
        Assert.AreEqual(NoticeKind.Opened, notice.Kind);
        Assert.IsNotEmpty(notice.Opened);
        Assert.AreEqual(Hero, notice.Hero);
        foreach (var item in notice.Items) Assert.AreEqual(item.Quantity, InventoryManager.GetQuantity(item.Item));
    }

    [TestMethod]
    public async Task RepeatableQuest_IsOnlyAReward()
    {
        InventoryManager.Add(Content.Items.All.First(i => i.Name == SandboxContent.Gold), 100);
        var notice = await FinishAsync(QuestTask(SandboxContent.BuyPotion));
        Assert.AreEqual(NoticeKind.Reward, notice.Kind);
        Assert.AreEqual(SandboxContent.Potion, notice.Items.Single().Item.Name);
    }

    [TestMethod]
    public async Task MagicWithoutRoom_IsTakenOffTheReward()
    {
        await DashboardViewModel.InitializeAsync();
        await using var game = DashboardViewModel; // Stops its loop.
        var (ability, recipe) = (from r in Content.Refinements.ByKey from i in r.Value.Recipes where i.Value.OutputItem.ItemType == ItemType.Spell select (r.Key, i)).First();
        var cadence = Cadences.All.First(c => c.Abilities.Any(a => a.Ability.Name == ability.Name));
        ResourceManager.UnlockAbility(cadence.Name, ability.Name);
        JunctionManager.AssignCadence(cadence, ResourceManager.Characters[0], ResourceManager.UnlockedAbilities);
        InventoryManager.Add(recipe.Key, recipe.Value.InputQuantity);
        foreach (var more in recipe.Value.AdditionalInputs ?? []) InventoryManager.Add(more.Item, more.Quantity);
        var magic = recipe.Value.OutputItem;
        InventoryManager.Add(magic, InventoryManager.MagicCapacity - 1);
        var made = recipe.Value.OutputQuantity;

        await FinishAsync(new RefinementData(ability, recipe.Key, recipe.Value));

        Assert.AreEqual(1, _notices.Single(n => n.Kind == NoticeKind.Reward).Items.Sum(i => i.Quantity));
        if (made == 1) Assert.IsFalse(_notices.Any(n => n.Kind == NoticeKind.Full));
        else Assert.AreEqual(made - 1, _notices.Single(n => n.Kind == NoticeKind.Full).Items.Single().Quantity);
        Assert.IsTrue(_notices.All(n => n.Hero == Hero));
    }

    [TestMethod]
    public void MissingStat_IsNamed()
    {
        SnackbarService.GiveTo(_notices.Add);
        var chop = Content.Quests.All.First(q => q.Name == SandboxContent.ChopWood);
        var quest = new QuestData(chop, Content.QuestDetails[chop] with { RequiredStats = new() { ["Speed"] = 500 } });
        DashboardViewModel.Assign(quest, ResourceManager.Characters[0]);

        var (stat, value) = quest.RequiredStats!.Single();
        Assert.AreEqual(NoticeKind.Refused, _notices.Single().Kind);
        Assert.AreEqual($"I need {value} {stat}.", _notices[0].Text);
        Assert.AreEqual($"{ResourceManager.GetHeroName(Hero)} needs {value} {stat} for {quest.Name}.", _notices[0].Message);
    }

    [TestMethod]
    public void MessagesThatWait_AreHandedToTheScreenThatTakesOver_AndLaterOnesStayAfterIt()
    {
        SnackbarService.Show("Saved", "success");
        SnackbarService.GiveTo(_notices.Add);
        Assert.AreEqual("Saved", _notices.Single().Message);
        Assert.IsFalse(SnackbarService.TryDequeue(out _));

        SnackbarService.GiveTo(null);
        SnackbarService.Show(new Notice(NoticeKind.Refused, "No."));
        Assert.IsTrue(SnackbarService.TryDequeue(out var kept));
        Assert.AreEqual(("No.", "warning"), kept);
    }
}
