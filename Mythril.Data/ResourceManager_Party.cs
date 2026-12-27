namespace Mythril.Data;

public partial class ResourceManager
{
    /// <summary>The tasks of the heroes who are at a party quest or on their way to it.</summary>
    private IEnumerable<QuestProgress> GetPartyTasks(QuestData quest) => ActiveQuests.Where(t => t.PartyQuest?.Name == quest.Name);

    /// <summary>Which hero covers which stat of a party quest best, whether they have joined or not.</summary>
    public IReadOnlyList<PartyRole> GetPartyRoles(QuestData quest) => ArrangeParty(quest, Characters);

    public PartyPresence GetPartyPresence(QuestData quest, Character hero) => GetPartyTasks(quest).FirstOrDefault(t => t.Character.Name == hero.Name) switch
    {
        null => PartyPresence.Absent,
        { Item: TravelTask } => PartyPresence.Travelling,
        { IsGathering: true } => PartyPresence.Waiting,
        _ => PartyPresence.Working,
    };

    /// <summary>Whether somebody has joined the party quest and it hasn't started.</summary>
    public bool IsGathering(QuestData quest) => GetPartyTasks(quest).Any(t => t.IsGathering);

    /// <summary>Whether a hero can still join the party quest.</summary>
    public bool HasRoomInParty(QuestData quest) =>
        !IsCompleted(quest.Name) && GetPartyTasks(quest).ToList() is var tasks && tasks.Count < PartyQuests.Size && tasks.All(t => t.IsGathering);

    private IReadOnlyList<PartyRole> ArrangeParty(QuestData quest, IReadOnlyList<Character> heroes) => PartyQuests.Arrange(
        [.. (quest.RequiredStats ?? []).Keys], heroes,
        (hero, stat) => new PartyRole(stat, GetEffectiveRequiredStat(quest, hero, quest.RequiredStats![stat]), hero, JunctionManager.GetStatValue(hero, stat), GetQuestSeconds(quest, hero, stat)));

    /// <summary>Whether this hero and those who have already joined can each cover a different stat.</summary>
    private bool CoversPartyRole(QuestData quest, Character hero) =>
        ArrangeParty(quest, [.. GetPartyTasks(quest).Select(t => t.Character).Where(c => c.Name != hero.Name), hero]).All(r => r.IsCovered);

    private void JoinParty(QuestData quest, Character hero, double initialSecondsElapsed, int? targetSlot)
    {
        if (!HasRoomInParty(quest) || GetPartyPresence(quest, hero) != PartyPresence.Absent || !CanAfford(quest, hero)) return;

        var slot = targetSlot ?? GetFreeSlot(hero);
        var origin = GetCharacterLocation(hero);
        if (GetLocationForQuest(quest.Quest) is { } destination && GetTravelSeconds(hero, destination) is > 0 and var seconds)
        {
            var travel = new TravelTask(origin, destination, seconds, quest);
            _gameStore.Dispatch(new StartQuestAction(new QuestProgress(travel, travel.Description, seconds, hero, slot) { SecondsElapsed = initialSecondsElapsed, IsGathering = true }));
            return;
        }
        WaitForParty(quest, hero, slot);
    }

    private void WaitForParty(QuestData quest, Character hero, int slot)
    {
        if (GetLocationForQuest(quest.Quest) is { } location) SetCharacterLocation(hero, location);
        _gameStore.Dispatch(new StartQuestAction(new QuestProgress(quest, quest.Description, GetTaskDurationSeconds(quest, hero), hero, slot) { IsGathering = true }));
        StartReadyParties();
    }

    /// <summary>Starts every party quest that has everything it was waiting for.</summary>
    private void StartReadyParties()
    {
        lock (_questLock)
        {
            foreach (var party in ActiveQuests.Where(t => t.IsWaiting).GroupBy(t => t.Name).Where(p => p.Count() == PartyQuests.Size).ToList())
            {
                var quest = party.First().PartyQuest!;
                var roles = GetPartyRoles(quest);
                if (roles.Any(r => !r.IsCovered) || !CanAfford(quest)) continue;

                // The heroes may pay with spells they have equipped. That weakens them, but not for this quest.
                var isWeakened = JunctionManager.GetAffectedJunctions(quest.Requirements).Any();
                PayCosts(quest);
                _gameStore.Dispatch(new StartPartyAction(quest.Name, roles.Max(r => r.Seconds), isWeakened));
            }
        }
    }

    /// <summary>What a waiting party still needs, or null when the task isn't a hero waiting for one.</summary>
    public string? DescribeWait(QuestProgress task)
    {
        if (!task.IsWaiting || task.PartyQuest is not { } quest) return null;
        var missing = Characters.Where(c => GetPartyPresence(quest, c) != PartyPresence.Waiting).Select(GetHeroName).ToList();
        if (missing.Count > 0) return $"waiting for {string.Join(" and ", missing)}";
        if (GetPartyRoles(quest).FirstOrDefault(r => !r.IsCovered) is { } role) return $"waiting for {role.Required} {role.Stat}";
        var cost = quest.Requirements.FirstOrDefault(r => !Inventory.Has(r.Item, r.Quantity));
        return $"waiting for {cost.Quantity} {cost.Item.Name}";
    }
}
