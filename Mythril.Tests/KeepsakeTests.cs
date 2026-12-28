using Mythril.Data;

namespace Mythril.Tests;

/// <summary>Things that only a one-time quest gives come back when a later quest still needs them.</summary>
[TestClass]
public class KeepsakeTests
{
    private readonly TestEngine _game = TestEngineFactory.Create(Load());

    private static GameContent Load()
    {
        var content = new GameContent();
        new ContentLoader(content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
        return content;
    }

    private int RestoreAndCount(string item, string[] completed, int owned = 0, params QuestProgress[] active)
    {
        var state = _game.Store.State with
        {
            CompletedQuests = [.. completed],
            Inventory = _game.Store.State.Inventory.SetItem(item, owned),
            ActiveQuests = [.. active]
        };
        return Keepsakes.Restore(state, _game.Content).Inventory.GetValueOrDefault(item);
    }

    private QuestProgress Running(string name)
    {
        var quest = _game.Content.Quests.All.First(q => q.Name == name);
        return new(new QuestData(quest, _game.Content.QuestDetails[quest]), "", 100, _game.Resources.Characters[0]);
    }

    [TestMethod]
    public void LostCore_ComesBack_ButOnlyAfterTheSovereign()
    {
        Assert.AreEqual(1, RestoreAndCount("Sovereign Core", ["Defeat the Void Sovereign"]));
        Assert.AreEqual(0, RestoreAndCount("Sovereign Core", []));
    }

    [TestMethod]
    public void WhatIsThere_IsLeftAlone()
    {
        Assert.AreEqual(2, RestoreAndCount("Sovereign Core", ["Defeat the Void Sovereign"], owned: 2));
        Assert.AreEqual(5, RestoreAndCount("Pure Water Crystal", ["Channel Oasis Waters"], owned: 5));
    }

    [TestMethod]
    public void WhatWasSpentOnItsQuest_StaysSpent()
    {
        Assert.AreEqual(0, RestoreAndCount("Sovereign Core", ["Defeat the Void Sovereign", "Tune the Great Forge"]));
        Assert.AreEqual(0, RestoreAndCount("Sovereign Core", ["Defeat the Void Sovereign"], active: Running("Tune the Great Forge")));
        Assert.AreEqual(0, RestoreAndCount("Pure Water Crystal", ["Channel Oasis Waters", "Forge the Mythril Aegis"]));
    }

    [TestMethod]
    public void WhatNoQuestNeeds_OrCanBeGathered_StaysGone()
    {
        Assert.AreEqual(0, RestoreAndCount("Solar Essence", ["Locate the Hidden Oasis"]), "It would be an endless supply of Cure I.");
        Assert.AreEqual(0, RestoreAndCount("Mythril Spark", ["Defeat the Mythril Construct"]), "Power the Forge gives more.");
    }

    [TestMethod]
    public void EveryKeyItemThatAQuestCosts_CanBeRestored()
    {
        var details = _game.Content.QuestDetails.ByKey;
        foreach (var (quest, detail) in details)
        {
            foreach (var cost in detail.Requirements.Where(r => r.Item.ItemType == ItemType.KeyItem))
            {
                var giver = details.First(d => d.Value.Rewards.Any(r => r.Item.Name == cost.Item.Name)).Key.Name;
                Assert.AreEqual(cost.Quantity, RestoreAndCount(cost.Item.Name, [giver]), $"{cost.Item.Name} for {quest.Name}");
            }
        }
    }
}
