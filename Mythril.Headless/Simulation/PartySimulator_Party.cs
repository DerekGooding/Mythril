using Mythril.Data;

namespace Mythril.Headless.Simulation;

// Party quests need three heroes who each cover one stat, so the simulated player equips all of them for it, sends
// everyone who is free, and keeps the others from anything but the next free moment.
public sealed partial class PartySimulator
{
    private sealed record PartyMember(Character Hero, string Stat, int Required, string Cadence, Item Spell, int Quantity);

    private sealed record PartyPlan(QuestData Quest, IReadOnlyList<PartyMember> Roles);

    private PartyPlan? _party;

    // Two parties that gather at once would wait for each other's heroes.
    private bool IsGatheringElsewhere(QuestData quest) => Game.ActiveQuests.Any(q => q.IsGathering && q.PartyQuest!.Name != quest.Name);

    private bool CanGather(QuestData quest) => !IsGatheringElsewhere(quest) && Game.GetPartyRoles(quest).All(r => r.IsCovered);

    private Goal? GetPartyGoal(QuestData quest)
    {
        if (Game.IsCompleted(quest.Name) || (Game.IsInProgress(quest) && !Game.IsGathering(quest)) || IsGatheringElsewhere(quest)) return null;

        var needs = quest.Requirements.ToList();
        var roles = Game.GetPartyRoles(quest);
        var isReady = roles.All(r => r.IsCovered);
        if (!isReady)
        {
            if (PlanParty(quest) is not { } plan) return null;
            needs.AddRange(plan.Roles.Select(r => new ItemQuantity(r.Spell, r.Quantity)));
            if (MissingCost(needs) == 0) _party ??= plan;
        }
        else if (MissingCost(needs) == 0 && _party is null)
        {
            // Nobody may lose their stat before everyone has joined.
            _party = PlanParty(quest);
        }

        // Once somebody has joined, the rest go first, and nothing else may use up the cost.
        if (Game.IsGathering(quest)) return new Goal(quest, needs, 0);
        return new Goal(quest, needs, (MissingCost(needs) + roles.Max(r => r.Seconds)) / (OpensContent(quest) ? 2.0 : 1.0));
    }

    /// <summary>A cadence and a spell for each hero with which the party covers every stat at the lowest cost, or null when that is out of reach for now.</summary>
    private PartyPlan? PlanParty(QuestData quest)
    {
        var stats = quest.RequiredStats!.Keys.ToList();
        var options = stats.Select(stat => (
            from cadence in UnlockedCadences
            where GetJunctionableStats(cadence).Contains(stat)
            from spell in _content.Items.All
            where spell.ItemType == ItemType.Spell
            let quantity = GetQuantityFor(spell, stat, quest.RequiredStats[stat])
            where quantity > 0
            select (Cadence: cadence.Name, Spell: spell, Quantity: quantity, Cost: MissingCost([new ItemQuantity(spell, quantity)]))).ToList()).ToList();

        // The heroes are alike, so who does what only matters for what they have equipped already.
        var best = (
            from a in options[0]
            from b in options[1]
            where a.Cadence != b.Cadence && a.Spell != b.Spell
            from c in options[2]
            where c.Cadence != a.Cadence && c.Cadence != b.Cadence && c.Spell != a.Spell && c.Spell != b.Spell
            select new[] { a, b, c }).MinBy(o => o.Sum(r => r.Cost));
        if (best is null) return null;

        var order = PartyQuests.Arrange(stats, _heroes, (hero, stat) =>
        {
            var owner = _junctions.GetAssignedCharacter(UnlockedCadences.First(c => c.Name == best[stats.IndexOf(stat)].Cadence));
            return new PartyRole(stat, 1, hero, owner?.Name == hero.Name ? 1 : 0, 0);
        });
        return new PartyPlan(quest, [.. order.Select(r =>
        {
            var (cadence, spell, quantity, _) = best[stats.IndexOf(r.Stat)];
            return new PartyMember(r.Hero, r.Stat, quest.RequiredStats[r.Stat], cadence, spell, quantity);
        })]);
    }

    /// <summary>How many of the spell a hero needs to reach the value, or 0 when the party can't have that many.</summary>
    private int GetQuantityFor(Item spell, string stat, int required) => Enumerable.Range(1, PotentialQuantity(spell))
        .FirstOrDefault(q => TaskScaling.BaseStat + _junctions.GetJunctionBonus(spell, stat, q) >= required);
}
