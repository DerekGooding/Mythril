namespace Mythril.Data;

public partial class ResourceManager
{
    public void StartQuest(IGameTask item, Character character, double initialSecondsElapsed = 0, int? targetSlot = null, bool skipCostPayment = false, bool isRepeat = false) =>
        StartQuest(item, character, initialSecondsElapsed, targetSlot, skipCostPayment, isRepeat, null);

    private void StartQuest(IGameTask item, Character character, double initialSecondsElapsed, int? targetSlot, bool skipCostPayment, bool isRepeat, int? settledSeconds)
    {
        lock (_questLock)
        {
            if (ActiveQuests.Count(p => p.Character.Name == character.Name) >= GetTaskLimit(character)) return;
            // Who arrives somewhere has set out on that adventure already.
            if (!skipCostPayment && !IsFreeFor(item, character)) return;

            if (item is QuestData { IsParty: true } party)
            {
                JoinParty(party, character, initialSecondsElapsed, targetSlot);
                return;
            }

            if (item is QuestData questData && questData.Type is QuestType.Single or QuestType.Unlock)
            {
                if (IsInProgress(questData) || _gameStore.State.CompletedQuests.Contains(questData.Name)) return;
            }
            else if (item is CadenceUnlock unlock)
            {
                if (IsInProgress(unlock) || _gameStore.State.UnlockedAbilities.Contains($"{unlock.CadenceName}:{unlock.Ability.Name}")) return;
            }

            if (!skipCostPayment && !CanAfford(item, character)) return;

            // Spending equipped spells weakens the hero, but not for the quest they were spent on.
            if (item is QuestData paidQuest && !skipCostPayment && SpendsSpellsOf(paidQuest, character))
                settledSeconds = GetTaskDurationSeconds(item, character);

            if (!skipCostPayment) PayCosts(item);

            var slot = targetSlot ?? GetFreeSlot(character);

            if (item is QuestData targetQuest)
            {
                var questLoc = GetLocationForQuest(targetQuest.Quest);
                var originLoc = GetCharacterLocation(character);
                if (questLoc != null && !string.Equals(originLoc, questLoc, StringComparison.OrdinalIgnoreCase))
                {
                    var travelSeconds = GetTravelSeconds(character, questLoc);
                    if (travelSeconds > 0)
                    {
                        var travelTask = new TravelTask(originLoc, questLoc, travelSeconds, targetQuest, settledSeconds);
                        var travelProgress = new QuestProgress(travelTask, travelTask.Description, travelSeconds, character, slot)
                        {
                            SecondsElapsed = initialSecondsElapsed, IsRepeat = isRepeat, KeepsRequirement = settledSeconds != null
                        };
                        _gameStore.Dispatch(new StartQuestAction(travelProgress));
                        return;
                    }
                    SetCharacterLocation(character, questLoc);
                }
            }

            var duration = settledSeconds ?? GetTaskDurationSeconds(item, character);
            var progress = new QuestProgress(item, item.Description, duration, character, slot)
            {
                SecondsElapsed = initialSecondsElapsed, IsRepeat = isRepeat, KeepsRequirement = settledSeconds != null
            };
            _gameStore.Dispatch(new StartQuestAction(progress));
        }
    }

    /// <summary>The one-time quest that the hero is on or on the way to, or null.</summary>
    public QuestData? GetAdventure(Character hero) => ActiveQuests.Where(p => p.Character.Name == hero.Name)
        .Select(p => p.Item is TravelTask travel ? travel.PendingQuest : p.Item as QuestData).FirstOrDefault(q => q is { IsAdventure: true });

    /// <summary>Whether the hero may take this on beside what they do now. They can be on one adventure at a time.</summary>
    public bool IsFreeFor(IGameTask task, Character hero) => task is not QuestData { IsAdventure: true } || GetAdventure(hero) is null;

    private int GetFreeSlot(Character character)
    {
        var usedSlots = ActiveQuests.Where(p => p.Character.Name == character.Name).Select(p => p.SlotIndex).ToHashSet();
        var slot = 0;
        while (usedSlots.Contains(slot)) slot++;
        return slot;
    }

    private static IEnumerable<ItemQuantity> GetCosts(IGameTask item) => item switch
    {
        QuestData quest => quest.Requirements ?? [],
        CadenceUnlock unlock => unlock.Requirements ?? [],
        RefinementData refinement => [new ItemQuantity(refinement.InputItem, refinement.Recipe.InputQuantity), .. refinement.Recipe.AdditionalInputs ?? []],
        _ => []
    };

    /// <summary>For each spell the task spends that heroes have equipped, whose stats fall, and from what to what.</summary>
    public IReadOnlyList<string> DescribeSpentSpells(IGameTask item) =>
    [
        .. JunctionManager.GetAffectedJunctions(GetCosts(item))
            .Select(j => (j.Magic.Name, Loss: DescribeLoss(j, item))).Where(j => j.Loss is not null).GroupBy(j => j.Name)
            .Select(spell => $"Spends {spell.Key}, which raises {JoinWords([.. spell.Select(j => j.Loss!)])}")
    ];

    /// <summary>"a", "a and b" or "a, b and c".</summary>
    private static string JoinWords(IReadOnlyList<string> words) =>
        words.Count < 2 ? string.Concat(words) : $"{string.Join(", ", words.SkipLast(1))} and {words[^1]}";

    private string? DescribeLoss(Junction junction, IGameTask item)
    {
        var after = JunctionManager.GetStatAfterSpending(junction, GetCosts(item).Where(c => c.Item.Name == junction.Magic.Name).Sum(c => c.Quantity));
        var now = JunctionManager.GetStatValue(junction.Character, junction.Stat.Name);
        return after < now ? $"{GetHeroName(junction.Character)}'s {junction.Stat.Name} ({now} → {after})" : null;
    }

    private bool SpendsSpellsOf(QuestData quest, Character character) =>
        JunctionManager.GetAffectedJunctions(quest.Requirements).Any(j => j.Character.Name == character.Name);

    /// <summary>How long the task takes this character once they are at its location, with their current stats and auras.</summary>
    public int GetTaskDurationSeconds(IGameTask item, Character character)
    {
        if (item is TravelTask travel) return Math.Max(1, travel.BaseDurationSeconds);
        if (item is QuestData { IsParty: true } party) return GetPartyRoles(party).Max(r => r.Seconds);
        return GetQuestSeconds(item, character, item.PrimaryStat);
    }

    private int GetQuestSeconds(IGameTask item, Character character, string stat)
    {
        var duration = TaskScaling.GetDurationSeconds(item, JunctionManager.GetStatValue(character, stat));
        duration = TaskBonusService.Shorten(item, duration, TaskBonusService.GetTimeBonus(_gameStore.State, _content, character.Name, item).Percent);
        duration = TaskBonusService.Shorten(item, duration, TaskBonusService.GetPartyTimeBonus(_gameStore.State, _content, item).Percent);
        if (item is not QuestData quest) return duration;

        var location = GetLocationForQuest(quest.Quest) ?? GetCharacterLocation(character);
        var speedAura = LocationAuraService.GetAuraBonus(_gameStore.State, _content, location, LocationAuraService.QuestSpeedTarget);
        return LocationAuraService.GetBoostedDuration(duration, speedAura);
    }

    /// <summary>What the quest pays this character once they are at its location, with their current bonuses and auras.</summary>
    public ItemQuantity[] GetRewards(QuestData quest, Character character) => TaskBonusService.GetRewards(
        _gameStore.State, _content, character.Name, quest, GetLocationForQuest(quest.Quest) ?? GetCharacterLocation(character));

    /// <summary>For each hero whose abilities help with this task, what it takes or gives them, and what helps the whole party.</summary>
    public IReadOnlyList<string> DescribeBonuses(IGameTask task)
    {
        var notes = new List<string>();
        foreach (var hero in Characters)
        {
            if (TaskBonusService.GetTimeBonus(_gameStore.State, _content, hero.Name, task) is { Percent: > 0 } time)
                notes.Add($"{GetHeroName(hero)}: {GetTaskDurationSeconds(task, hero)} s with {time.Ability}");
            if (task is QuestData quest && TaskBonusService.GetMaterialBonus(_gameStore.State, _content, hero.Name, task) is { Percent: > 0 } more)
                notes.Add($"{GetHeroName(hero)}: {string.Join(", ", GetRewards(quest, hero).Select(r => $"{r.Quantity} {r.Item.Name}"))} with {more.Ability}");
        }
        if (TaskBonusService.GetPartyTimeBonus(_gameStore.State, _content, task) is { Percent: > 0 } sooner)
            notes.Add($"Everyone: {(task is RefinementData ? $"{sooner.Percent}% more batches in the same time" : $"{sooner.Percent}% sooner")} since {JoinWords([.. sooner.Quests])}");
        if (TaskBonusService.GetPartyMaterialBonus(_gameStore.State, _content, task) is { Percent: > 0 } richer)
            notes.Add($"Everyone: {richer.Percent}% more materials since {JoinWords([.. richer.Quests])}");
        return notes;
    }

    public void CancelQuest(QuestProgress progress)
    {
        lock (_questLock)
        {
            // Without one of its heroes a party quest stops for everyone. While it gathers, only this one leaves, and nothing was paid.
            var ended = progress is { PartyQuest: { } party, IsGathering: false } ? GetPartyTasks(party).ToList() : [progress];
            foreach (var task in ended) _gameStore.Dispatch(new CancelQuestAction(task));
            if (!progress.IsGathering) RefundCosts(progress.Item);
        }
    }

    public bool CanAfford(IDroppable item, Character? character = null)
    {
        if (item is Cadence) return true;
        if (item is QuestData quest)
        {
            if (GetSurge(quest) is { Charges: 0 }) return false;
            if (quest.Requirements != null)
            {
                foreach (var req in quest.Requirements)
                {
                    if (Inventory.GetQuantity(req.Item) < req.Quantity) return false;
                }
            }
            return character == null || MeetsRequirements(quest, character.Value);
        }
        if (item is CadenceUnlock unlock)
        {
            if (unlock.Requirements != null)
            {
                foreach (var req in unlock.Requirements)
                {
                    if (Inventory.GetQuantity(req.Item) < req.Quantity) return false;
                }
            }
            return true;
        }
        if (item is RefinementData refinement)
        {
            if (!Inventory.Has(refinement.InputItem, refinement.Recipe.InputQuantity)) return false;
            if (refinement.Recipe.AdditionalInputs != null)
            {
                foreach (var req in refinement.Recipe.AdditionalInputs)
                {
                    if (Inventory.GetQuantity(req.Item) < req.Quantity) return false;
                }
            }
            if (refinement.Recipe.OutputItem.ItemType == ItemType.Spell)
            {
                if (Inventory.GetQuantity(refinement.Recipe.OutputItem) >= Inventory.MagicCapacity) return false;
            }
            if (character == null) return false;
            return HasAbility(character.Value, refinement.Ability);
        }
        return false;
    }

    /// <summary>The names of the surge quests that don't have all their charges.</summary>
    public IEnumerable<string> RechargingSurges => _gameStore.State.SurgeRecharge.Keys;

    /// <summary>The charges of a surge quest, or null for any other quest.</summary>
    public SurgeCharges? GetSurge(QuestData quest) => quest.Type == QuestType.Surge ? SurgeQuests.Get(_gameStore.State, quest.Name) : null;

    public void PayCosts(IGameTask item)
    {
        // Spending a spell weakens every hero who has it equipped, but not for what they have already started.
        var weakened = JunctionManager.GetAffectedJunctions(GetCosts(item)).Select(j => j.Character.Name).ToHashSet();
        if (weakened.Count > 0) _gameStore.Dispatch(new KeepRequirementsAction(weakened));

        if (item is QuestData { Type: QuestType.Surge }) _gameStore.Dispatch(new SpendSurgeAction(item.Name, 1));
        if (item is QuestData quest && quest.Requirements != null)
        {
            foreach (var req in quest.Requirements) Inventory.Remove(req.Item, req.Quantity);
        }
        else if (item is CadenceUnlock unlock && unlock.Requirements != null)
        {
            foreach (var req in unlock.Requirements) Inventory.Remove(req.Item, req.Quantity);
        }
        else if (item is RefinementData refinement)
        {
            Inventory.Remove(refinement.InputItem, refinement.Recipe.InputQuantity);
            if (refinement.Recipe.AdditionalInputs != null)
            {
                foreach (var req in refinement.Recipe.AdditionalInputs) Inventory.Remove(req.Item, req.Quantity);
            }
        }
    }

    private void RefundCosts(IGameTask item)
    {
        if (item is QuestData { Type: QuestType.Surge }) _gameStore.Dispatch(new SpendSurgeAction(item.Name, -1));
        if (item is QuestData quest && quest.Requirements != null)
        {
            foreach (var req in quest.Requirements) Inventory.Add(req.Item, req.Quantity);
        }
        else if (item is CadenceUnlock unlock && unlock.Requirements != null)
        {
            foreach (var req in unlock.Requirements) Inventory.Add(req.Item, req.Quantity);
        }
        else if (item is RefinementData refinement)
        {
            Inventory.Add(refinement.InputItem, refinement.Recipe.InputQuantity);
            if (refinement.Recipe.AdditionalInputs != null)
            {
                foreach (var req in refinement.Recipe.AdditionalInputs) Inventory.Add(req.Item, req.Quantity);
            }
        }
        else if (item is TravelTask { PendingQuest: not null } travel)
        {
            RefundCosts(travel.PendingQuest);
        }
    }

    public bool IsInProgress(IGameTask item)
    {
        if (item is QuestData q) return ActiveQuests.Any(p =>
            (p.Item is QuestData qd && qd.Name == q.Name) ||
            (p.Item is TravelTask { PendingQuest: not null } tt && tt.PendingQuest.Name == q.Name));
        if (item is CadenceUnlock u) return ActiveQuests.Any(p => p.Item is CadenceUnlock ud && ud.Ability.Name == u.Ability.Name && ud.CadenceName == u.CadenceName);
        return false;
    }

    public bool MeetsRequirements(IDroppable item, Character character)
    {
        if (item is Cadence) return true;
        if (item is TravelTask travel) return travel.PendingQuest == null || MeetsRequirements(travel.PendingQuest, character);
        if (item is QuestData { IsParty: true } party) return CoversPartyRole(party, character);
        if (item is QuestData quest)
        {
            if (quest.RequiredStats != null)
            {
                foreach (var stat in quest.RequiredStats)
                {
                    var required = GetEffectiveRequiredStat(quest, character, stat.Value);
                    if (JunctionManager.GetStatValue(character, stat.Key) < required) return false;
                }
            }
            return true;
        }
        if (item is CadenceUnlock) return true;
        if (item is RefinementData refinement) return HasAbility(character, refinement.Ability);
        return false;
    }
}
