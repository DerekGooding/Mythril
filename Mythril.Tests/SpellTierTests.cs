using Mythril.Data;

namespace Mythril.Tests;

/// <summary>The owner's ruling on spell tiers: 210 at most with Tier II, and 255 only with the three compound spells.</summary>
[TestClass]
public class SpellTierTests
{
    private const int FullStack = 100;
    private static readonly string[] _compound = ["Magma", "Tempest", "Radiance"];
    private static GameContent _content = null!;

    [ClassInitialize]
    public static void Load(TestContext _)
    {
        _content = new GameContent();
        new ContentLoader(_content).LoadFromGraphJson(File.ReadAllText(RepoPaths.ContentGraph));
    }

    private static IEnumerable<Item> Spells => _content.Items.All.Where(i => i.ItemType == ItemType.Spell);

    private static int StatWith(Item spell, string stat) =>
        TaskScaling.BaseStat + (_content.StatAugments[spell].FirstOrDefault(a => a.Stat.Name == stat) is { Stat.Name: not null } augment ? augment.ModifierAtFull * FullStack / 100 : FullStack / 10);

    private static int BestStatWithoutCompounds(string stat) => Spells.Where(s => !_compound.Contains(s.Name)).Max(s => StatWith(s, stat));

    [TestMethod]
    public void EverySpellButTheCompoundOnes_StopsAt210()
    {
        Assert.HasCount(8, Spells.Where(s => s.IsTierII).ToList());
        foreach (var stat in _content.Stats.All) Assert.IsLessThanOrEqualTo(210, BestStatWithoutCompounds(stat.Name), stat.Name);
    }

    [TestMethod]
    public void EachCompoundSpell_Gives255InTwoStats_AndCostsVoidEssence()
    {
        var pairs = _compound.Select(name => Spells.First(s => s.Name == name))
            .ToDictionary(s => s.Name, s => string.Join(" ", _content.Stats.All.Select(x => x.Name).Where(x => StatWith(s, x) == 255).Order()));
        Assert.AreEqual("Strength Vitality", pairs["Magma"]);
        Assert.AreEqual("Magic Speed", pairs["Tempest"]);
        Assert.AreEqual("Magic Spirit", pairs["Radiance"]);

        foreach (var recipe in _content.Refinements.ByKey.SelectMany(r => r.Value.Recipes.Values).Where(r => _compound.Contains(r.OutputItem.Name)))
            Assert.AreEqual(1, recipe.AdditionalInputs!.Single(i => i.Item.Name == "Void Essence").Quantity);
    }

    [TestMethod]
    public void NoQuest_NeedsACompoundSpell()
    {
        foreach (var (quest, detail) in _content.QuestDetails.ByKey)
        {
            foreach (var (stat, required) in detail.RequiredStats ?? new Dictionary<string, int>())
                Assert.IsLessThanOrEqualTo(BestStatWithoutCompounds(stat), required, $"{quest.Name} needs {required} {stat}");
        }
    }

    [TestMethod]
    public void QuestsThatCostTheStrongestSpellOfAStat_NeverAskForTheSameStat()
    {
        // In whatever order the player does them, two in a row then differ.
        var asked = from q in _content.QuestDetails.ByKey
                    from cost in q.Value.Requirements
                    where cost.Item.IsTierII
                    from stat in _content.Stats.All
                    where StatWith(cost.Item, stat.Name) == BestStatWithoutCompounds(stat.Name)
                    select (Quest: q.Key.Name, Stat: stat.Name);
        var byStat = asked.GroupBy(a => a.Stat).ToList();
        Assert.HasCount(5, byStat);
        foreach (var stat in byStat) Assert.HasCount(1, stat.ToList(), $"{stat.Key}: {string.Join(", ", stat.Select(s => s.Quest))}");
    }
}
