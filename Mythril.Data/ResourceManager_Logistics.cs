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

    private void CheckAutoQuestTick(QuestProgress? finished = null)
    {
        if (AreRepeatsPaused) return;
        foreach (var character in Characters)
        {
            if (IsAutoQuestEnabled(character))
            {
                var limit = GetTaskLimit(character);
                var autoLimit = GetAutoQuestLimit(character);
                
                // Get all active quests for this character
                var activeForChar = ActiveQuests.Where(p => p.Character.Name == character.Name).ToList();

                // Evaluate each slot independently up to the autoLimit (and bounded by max taskLimit)
                for (int slot = 0; slot < autoLimit && slot < limit; slot++)
                {
                    // If the slot is currently empty, we can try to auto-restart its last activity
                    if (!activeForChar.Any(p => p.SlotIndex == slot))
                    {
                        if (_gameStore.State.LastFinishedActivity.TryGetValue($"{character.Name}_{slot}", out var lastTaskName) && lastTaskName != null)
                        {
                            // Check if it's a recurring quest
                            var quest = _quests.All.FirstOrDefault(q => q.Name == lastTaskName);
                            if (quest.Name != null)
                            {
                                var detail = _questDetails[quest];
                                if (detail.Type == QuestType.Recurring)
                                {
                                    var questData = new QuestData(quest, detail);
                                    if (!MeetsRequirements(questData, character))
                                    {
                                        _gameStore.Dispatch(new ForgetLastActivityAction(character.Name, slot));
                                        ReportMissingStat(questData, character);
                                    }
                                    else if (CanAfford(questData, character))
                                    {
                                        StartQuest(questData, character, GetTimeLeftOver(finished, character, slot), slot, isRepeat: true);
                                    }
                                }
                            }
                            else
                            {
                                // Check if it's a refinement
                                var refData = _refinements.ByKey.SelectMany(r => r.Value.Recipes.Select(rec => new RefinementData(r.Key, rec.Key, rec.Value, r.Value.PrimaryStat)))
                                    .FirstOrDefault(rd => rd.Name == lastTaskName);

                                if (refData.Name != null && CanAfford(refData, character))
                                {
                                    StartQuest(refData, character, GetTimeLeftOver(finished, character, slot), slot, isRepeat: true);
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}