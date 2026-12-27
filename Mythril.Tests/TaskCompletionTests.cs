using System.Text.Json;
using Moq;
using Mythril.Data;

namespace Mythril.Tests;

/// <summary>The game loop finishes tasks by itself, so nothing in this class renders a component.</summary>
[TestClass]
public class TaskCompletionTests : BunitTestBase
{
    private Character Hero => ResourceManager.Characters[0];
    private int Quantity(string itemName) => InventoryManager.GetQuantity(Content.Items.All.First(i => i.Name == itemName));

    private QuestData QuestTask(string questName)
    {
        var quest = Content.Quests.All.First(q => q.Name == questName);
        return new QuestData(quest, Content.QuestDetails[quest]);
    }

    private void Equip(string cadence, params string[] abilities)
    {
        foreach (var ability in abilities) ResourceManager.UnlockAbility(cadence, ability);
        JunctionManager.AssignCadence(Cadences.All.First(c => c.Name == cadence), Hero, ResourceManager.UnlockedAbilities);
    }

    private async Task PassAsync(double seconds)
    {
        // The real loop ticks every 0.1 s. Quarter seconds add up without rounding errors.
        for (var passed = 0.0; passed < seconds; passed += 0.25) await DashboardViewModel.TickOnceAsync(0.25);
    }

    private List<string> SnackbarMessages()
    {
        var messages = new List<string>();
        while (SnackbarService.TryDequeue(out var message)) messages.Add(message.Message);
        return messages;
    }

    [TestMethod]
    public async Task FinishedTask_PaysOnceAfterThePause()
    {
        InventoryManager.Add(Content.Items.All.First(i => i.Name == SandboxContent.Gold), 100);
        ResourceManager.StartQuest(QuestTask(SandboxContent.BuyPotion), Hero);

        await PassAsync(1.75);
        Assert.IsTrue(ResourceManager.ActiveQuests.Single().IsCompleted, "The finished task stays visible during the pause.");
        Assert.AreEqual(0, Quantity(SandboxContent.Potion));

        await PassAsync(0.25);
        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.AreEqual(1, Quantity(SandboxContent.Potion));

        await PassAsync(5);
        Assert.AreEqual(1, Quantity(SandboxContent.Potion));
        Assert.AreSequenceEqual(new[] { $"Completed: {SandboxContent.BuyPotion} (+1 {SandboxContent.Potion})" }, SnackbarMessages());
    }

    [TestMethod]
    public async Task AutoQuest_RestartsAndPaysOncePerRun()
    {
        Equip(SandboxContent.Recruit, SandboxContent.AutoQuestI);
        ResourceManager.SetAutoQuestEnabled(Hero, true);
        InventoryManager.Add(Content.Items.All.First(i => i.Name == SandboxContent.Gold), 300);
        ResourceManager.StartQuest(QuestTask(SandboxContent.BuyPotion), Hero);

        await PassAsync(1);
        Assert.AreEqual(1, Quantity(SandboxContent.Potion));
        var next = ResourceManager.ActiveQuests.Single();
        Assert.AreEqual(0, next.SecondsElapsed);
        Assert.IsTrue(next.IsPreparing, "The card still shows that a new run begins.");

        // Each run takes the 1 s of the task and nothing else.
        await PassAsync(0.75);
        Assert.AreEqual(1, Quantity(SandboxContent.Potion));
        Assert.IsFalse(ResourceManager.ActiveQuests.Single().IsPreparing);
        await PassAsync(0.25);
        Assert.AreEqual(2, Quantity(SandboxContent.Potion));
        await PassAsync(20);
        Assert.AreEqual(3, Quantity(SandboxContent.Potion), "The gold is spent after three runs.");
        Assert.IsEmpty(ResourceManager.ActiveQuests);
    }

    [TestMethod]
    public async Task AutoQuest_LosesNoTimeToTicks()
    {
        Equip(SandboxContent.Recruit, SandboxContent.AutoQuestI);
        ResourceManager.SetAutoQuestEnabled(Hero, true);
        InventoryManager.Add(Content.Items.All.First(i => i.Name == SandboxContent.Gold), 10_000);
        ResourceManager.StartQuest(QuestTask(SandboxContent.BuyPotion), Hero);

        // 0.375 s ticks never end exactly on a whole second except every third one.
        for (var tick = 0; tick < 80; tick++) await DashboardViewModel.TickOnceAsync(0.375);

        Assert.AreEqual(30, Quantity(SandboxContent.Potion));
    }

    [TestMethod]
    public async Task Arrival_MovesTheHeroAndStartsTheQuest()
    {
        ResourceManager.StartQuest(QuestTask(SandboxContent.ChopWood), Hero);
        var travel = ResourceManager.ActiveQuests.Single();
        Assert.IsInstanceOfType<TravelTask>(travel.Item);

        await PassAsync(travel.DurationSeconds + 1);

        Assert.AreEqual("Forest", ResourceManager.GetCharacterLocation(Hero));
        var quest = ResourceManager.ActiveQuests.Single();
        Assert.AreEqual(SandboxContent.ChopWood, quest.Name);
        Assert.AreEqual(0, quest.SecondsElapsed);

        await PassAsync(quest.DurationSeconds + 1);
        Assert.AreEqual(2, Quantity(SandboxContent.Wood));
    }

    [TestMethod]
    public async Task Slots_FinishIndependently()
    {
        Equip(SandboxContent.Scholar, SandboxContent.LogisticsII);
        ResourceManager.StartQuest(QuestTask(SandboxContent.HuntGoblins), Hero);
        ResourceManager.StartQuest(QuestTask(SandboxContent.HuntBats), Hero);
        ResourceManager.StartQuest(QuestTask(SandboxContent.Prologue), Hero);

        await PassAsync(6);
        Assert.AreSequenceEqual(new[] { 0, 1 }, ResourceManager.ActiveQuests.Select(q => q.SlotIndex).Order().ToArray());
        await PassAsync(40);
        Assert.AreEqual(0, ResourceManager.ActiveQuests.Single().SlotIndex);
        await PassAsync(15);
        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.AreEqual(1, Quantity(SandboxContent.Slime));
    }

    [TestMethod]
    public async Task CancelledTask_IsNeverPaid()
    {
        ResourceManager.StartQuest(QuestTask(SandboxContent.Prologue), Hero);
        await PassAsync(5.5);

        ResourceManager.CancelQuest(ResourceManager.ActiveQuests.Single());
        await PassAsync(5);

        Assert.IsFalse(ResourceManager.IsCompleted(SandboxContent.Prologue));
    }

    [TestMethod]
    [DataRow(3600, DisplayName = "Finished while the game was closed")]
    [DataRow(0, DisplayName = "Finished, and saved during the pause")]
    public async Task TaskFinishedBeforeLoading_PaysOnce(int secondsClosed)
    {
        var save = new SaveData
        {
            LastSaveTime = DateTime.Now.AddSeconds(-secondsClosed),
            ActiveQuests =
            [
                new QuestProgressDTO
                {
                    ItemName = SandboxContent.HuntGoblins,
                    ItemType = "Quest",
                    CharacterName = Hero.Name,
                    // Saves from before the loop finished tasks stop counting at the full duration.
                    SecondsElapsed = secondsClosed > 0 ? 5 : 60,
                    StartTime = DateTime.Now.AddSeconds(-secondsClosed - 60),
                    DurationSeconds = 60,
                }
            ],
        };
        JSRuntimeMock.Setup(j => j.InvokeAsync<string>("localStorage.getItem", It.IsAny<object?[]>()))
            .ReturnsAsync(JsonSerializer.Serialize(save));
        await DashboardViewModel.InitializeAsync();
        await DashboardViewModel.DisposeAsync(); // Stops the real-time loop, so that only the ticks below count.

        await PassAsync(3);

        Assert.IsEmpty(ResourceManager.ActiveQuests);
        Assert.AreEqual(1, Quantity(SandboxContent.Slime));
    }
}
