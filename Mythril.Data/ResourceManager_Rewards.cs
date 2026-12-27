namespace Mythril.Data;

public partial class ResourceManager
{
    /// <summary>How long a finished task stays on screen before it pays out.</summary>
    public const double CompletionPauseSeconds = 1;

    /// <summary>
    /// The pause before this task pays out. There is none while auto-quest repeats it, because repeats cost no time.
    /// </summary>
    public double GetCompletionPauseSeconds(QuestProgress progress) =>
        progress.Item is RefinementData or QuestData { Type: QuestType.Recurring }
        && IsAutoQuestEnabled(progress.Character) && IsAutoQuestSlot(progress.Character, progress.SlotIndex) ? 0 : CompletionPauseSeconds;

    /// <summary>Pays out every task whose completion pause is over, and returns them.</summary>
    public async Task<IReadOnlyList<QuestProgress>> CompleteFinishedTasksAsync()
    {
        var finished = ActiveQuests.Where(q => q.SecondsElapsed >= q.DurationSeconds + GetCompletionPauseSeconds(q)).ToList();
        foreach (var progress in finished)
        {
            // The first hero of a party receives the reward for all of them.
            if (progress.PartyQuest is null || ActiveQuests.Any(progress.IsSameTask)) await ReceiveRewards(progress);
        }
        StartReadyParties();
        return finished;
    }

    public Task ReceiveRewards(QuestProgress progress)
    {
        var alreadyDiscovered = progress.Item is CadenceUnlock unlock &&
            UnlockedAbilities.Contains($"{unlock.CadenceName}:{unlock.Ability.Name}");

        _gameStore.Dispatch(new FinishQuestAction(progress));

        if (progress is { IsGathering: true, PartyQuest: { } party })
        {
            WaitForParty(party, progress.Character, progress.SlotIndex);
            return Task.CompletedTask;
        }

        if (progress.Item is TravelTask { PendingQuest: not null } travel)
        {
            StartQuest(travel.PendingQuest, progress.Character, 0, progress.SlotIndex, skipCostPayment: true, isRepeat: false, travel.PendingQuestSeconds);
            return Task.CompletedTask;
        }

        if (progress.Item is QuestData questData && questData.Type is QuestType.Single or QuestType.Unlock)
        {
            UpdateUsableLocations();
        }
        else if (progress.Item is CadenceUnlock unlock2)
        {
            if (!alreadyDiscovered && _refinements.ByKey.ContainsKey(unlock2.Ability) && ActiveTab != "workshop")
            {
                HasUnseenWorkshop = true;
            }
        }

        CheckAutoQuestTick(progress);
        return Task.CompletedTask;
    }

    public void UnlockCadence(Cadence cadence)
    {
        if (!UnlockedCadenceNames.Contains(cadence.Name))
        {
            _gameStore.Dispatch(new UnlockCadenceAction(cadence.Name));
            HasUnseenCadence = true;
        }
    }

    public Task ReceiveRewards(IGameTask task) =>
        ReceiveRewards(new QuestProgress(task, task.Description, 0, new Character("Unknown"), 0));

    public void RestoreCompletedQuest(Quest quest)
    {
        _gameStore.Dispatch(new CompleteQuestAction(quest));
        foreach (var cadence in _questToCadenceUnlocks[quest])
        {
            UnlockCadence(cadence);
        }
    }
}
