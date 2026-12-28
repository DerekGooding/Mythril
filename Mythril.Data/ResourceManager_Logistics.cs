namespace Mythril.Data;

public partial class ResourceManager
{
    public int GetTaskLimit(Character character)
    {
        var assigned = JunctionManager.CurrentlyAssigned(character);
        var maxLogistics = 0;
        foreach (var cadence in assigned)
        {
            foreach (var unlock in cadence.Abilities)
            {
                if (_gameStore.State.UnlockedAbilities.Contains($"{cadence.Name}:{unlock.Ability.Name}") && unlock.Ability.Effects != null)
                {
                    foreach (var effect in unlock.Ability.Effects)
                    {
                        if (effect.Type == EffectType.Logistics)
                        {
                            maxLogistics = Math.Max(maxLogistics, effect.Value);
                        }
                    }
                }
            }
        }
        return 1 + maxLogistics;
    }

    public void ReevaluateActiveQuests(Character character)
    {
        lock (_questLock)
        {
            // 1. Check requirement failures (stats, abilities)
            var active = ActiveQuests.Where(p => p.Character.Name == character.Name).OrderBy(p => p.StartTime).ToList();
            foreach (var progress in active.ToList())
            {
                if (!progress.KeepsRequirement && !progress.IsGathering && !MeetsRequirements(progress.Item, character))
                {
                    var quest = progress.Item as QuestData ?? (progress.Item as TravelTask)?.PendingQuest;
                    CancelQuest(progress);
                    active.Remove(progress);
                    if (quest != null) ReportMissingStat(quest, character);
                }
            }

            // 2. Check task limit
            var limit = GetTaskLimit(character);
            while (active.Count > limit)
            {
                var toCancel = active.Last();
                CancelQuest(toCancel);
                active.Remove(toCancel);
            }
        }
    }

    public bool CanAutoQuest(Character character)
    {
        var assigned = JunctionManager.CurrentlyAssigned(character);
        foreach (var cadence in assigned)
        {
            foreach (var unlock in cadence.Abilities)
            {
                if (_gameStore.State.UnlockedAbilities.Contains($"{cadence.Name}:{unlock.Ability.Name}") && unlock.Ability.Effects != null)
                {
                    foreach (var effect in unlock.Ability.Effects)
                    {
                        if (effect.Type == EffectType.AutoQuest) return true;
                    }
                }
            }
        }
        return false;
    }

    public bool IsAutoQuestEnabled(Character character) => _gameStore.State.AutoQuestEnabled.GetValueOrDefault(character.Name);

    public void SetAutoQuestEnabled(Character character, bool enabled) => _gameStore.Dispatch(new ToggleAutoQuestAction(character.Name, enabled));

    public void ToggleAutoQuest(Character character)
    {
        var current = IsAutoQuestEnabled(character);
        SetAutoQuestEnabled(character, !current);
    }

    public int GetAutoQuestLimit(Character character)
    {
        var assigned = JunctionManager.CurrentlyAssigned(character);
        var maxAuto = 0;
        foreach (var cadence in assigned)
        {
            foreach (var unlock in cadence.Abilities)
            {
                if (_gameStore.State.UnlockedAbilities.Contains($"{cadence.Name}:{unlock.Ability.Name}") && unlock.Ability.Effects != null)
                {
                    foreach (var effect in unlock.Ability.Effects)
                    {
                        if (effect.Type == EffectType.AutoQuest)
                        {
                            maxAuto = Math.Max(maxAuto, effect.Value);
                        }
                    }
                }
            }
        }
        return maxAuto;
    }

    /// <summary>A quest stopped because the hero no longer has the stat it needs. Nothing it cost is lost.</summary>
    public event Action<QuestStopped>? OnQuestStopped;

    private void ReportMissingStat(QuestData quest, Character character)
    {
        if (quest.IsParty)
        {
            if (GetPartyRoles(quest).FirstOrDefault(r => !r.IsCovered) is { } role)
                OnQuestStopped?.Invoke(new QuestStopped(character.Name, quest.Name, role.Stat, role.Required));
            return;
        }
        foreach (var (stat, value) in quest.RequiredStats ?? [])
        {
            var required = GetEffectiveRequiredStat(quest, character, value);
            if (JunctionManager.GetStatValue(character, stat) >= required) continue;
            OnQuestStopped?.Invoke(new QuestStopped(character.Name, quest.Name, stat, required));
            return;
        }
    }

    /// <summary>Whether auto-quest can restart what this slot was doing.</summary>
    public bool IsAutoQuestSlot(Character character, int slot) => slot < Math.Min(GetAutoQuestLimit(character), GetTaskLimit(character));

    // A tick rarely ends exactly when a task does. The rest of it counts towards the next run, so repeats lose no time.
    // The game loop never ticks more than a second at once; anything longer is time the game was closed.
    private static double GetTimeLeftOver(QuestProgress? finished, Character character, int slot)
    {
        if (finished == null || finished.Character.Name != character.Name || finished.SlotIndex != slot) return 0;
        var rest = finished.SecondsElapsed - finished.DurationSeconds;
        return rest is > 0 and <= 1 ? rest : 0;
    }

    /// <summary>Whether finished work waits for the player, who has been away for too long.</summary>
    internal bool AreRepeatsPaused { get; set; }

    /// <summary>
    /// Whether the task starts again when it finishes in this slot. Recipes do for every hero, and repeating quests for a
    /// hero with auto-quest.
    /// </summary>
    public bool RepeatsByItself(IGameTask task, Character hero, int slot) => task switch
    {
        RefinementData => slot < GetTaskLimit(hero),
        QuestData { Type: QuestType.Recurring } => IsAutoQuestEnabled(hero) && IsAutoQuestSlot(hero, slot),
        _ => false
    };

    /// <summary>What this empty slot starts again as soon as it can, or null.</summary>
    public IGameTask? GetWaitingRepeat(Character hero, int slot)
    {
        if (ActiveQuests.Any(p => p.Character.Name == hero.Name && p.SlotIndex == slot)) return null;
        if (_gameStore.State.LastFinishedActivity.GetValueOrDefault($"{hero.Name}_{slot}") is not { } name) return null;
        return FindRepeatable(name) is { } task && RepeatsByItself(task, hero, slot) ? task : null;
    }

    private IGameTask? FindRepeatable(string name)
    {
        var quest = _quests.All.FirstOrDefault(q => q.Name == name);
        if (quest.Name != null) return _questDetails[quest] is { Type: QuestType.Recurring } detail ? new QuestData(quest, detail) : null;
        return _refinements.ByKey.SelectMany(r => r.Value.Recipes.Select(rec => new RefinementData(r.Key, rec.Key, rec.Value, r.Value.PrimaryStat)))
            .FirstOrDefault(r => r.Name == name) is { Name: not null } recipe ? recipe : null;
    }

    /// <summary>Lets a slot forget what it would start again.</summary>
    public void StopRepeating(Character hero, int slot) => _gameStore.Dispatch(new ForgetLastActivityAction(hero.Name, slot));

    /// <summary>
    /// The first spell a recipe would take from somebody who has it equipped, or null. The player is warned before they
    /// start such a recipe, so it may go on by itself, but a slot that waited never begins to take equipped magic.
    /// </summary>
    private Item? GetEquippedSpellSpentBy(IGameTask task) =>
        task is RefinementData && JunctionManager.GetAffectedJunctions(GetCosts(task)) is [var junction, ..] ? junction.Magic : null;

    /// <summary>What a task that wants to start again is waiting for.</summary>
    public string DescribeWait(IGameTask task, Character hero)
    {
        if (task is RefinementData recipe)
        {
            if (!HasAbility(hero, recipe.Ability)) return $"waiting for a cadence with {recipe.Ability.Name}";
            if (recipe.Recipe.OutputItem is { ItemType: ItemType.Spell } spell && Inventory.GetQuantity(spell) >= Inventory.MagicCapacity) return $"waiting for room for {spell.Name}";
        }
        return GetCosts(task).FirstOrDefault(c => !Inventory.Has(c.Item, c.Quantity)) is { Item.Name: not null } cost
            ? $"waiting for {cost.Quantity} {cost.Item.Name}"
            : GetEquippedSpellSpentBy(task) is { } spent ? $"waiting, because {spent.Name} is equipped. Start it in the workshop to spend it anyway" : "starting again";
    }

    private static bool IsNextRun(QuestProgress? finished, IGameTask task, Character hero, int slot) =>
        finished != null && finished.Name == task.Name && finished.Character.Name == hero.Name && finished.SlotIndex == slot;

    private void CheckAutoQuestTick(QuestProgress? finished = null)
    {
        if (AreRepeatsPaused) return;
        foreach (var hero in Characters)
        {
            var limit = GetTaskLimit(hero);
            for (var slot = 0; slot < limit; slot++)
            {
                if (GetWaitingRepeat(hero, slot) is not { } task) continue;
                if (task is QuestData quest && !MeetsRequirements(quest, hero))
                {
                    StopRepeating(hero, slot);
                    ReportMissingStat(quest, hero);
                }
                else if (CanAfford(task, hero) && (IsNextRun(finished, task, hero, slot) || GetEquippedSpellSpentBy(task) is null))
                {
                    StartQuest(task, hero, GetTimeLeftOver(finished, hero, slot), slot, isRepeat: true);
                }
            }
        }
    }
}
