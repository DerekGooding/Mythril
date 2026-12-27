namespace Mythril.Data;

public partial class ResourceManager
{
    /// <summary>How long a finished task stays on screen before it pays out.</summary>
    public const double CompletionPauseSeconds = 1;

    /// <summary>Pays out every task whose completion pause is over, and returns them.</summary>
    public async Task<IReadOnlyList<QuestProgress>> CompleteFinishedTasksAsync()
    {
        var finished = ActiveQuests.Where(q => q.SecondsElapsed >= q.DurationSeconds + CompletionPauseSeconds).ToList();
        foreach (var progress in finished)
        {
            await ReceiveRewards(progress);
        }
        return finished;
    }

    public Task ReceiveRewards(QuestProgress progress)
    {
        var alreadyDiscovered = progress.Item is CadenceUnlock unlock &&
            UnlockedAbilities.Contains($"{unlock.CadenceName}:{unlock.Ability.Name}");

        _gameStore.Dispatch(new FinishQuestAction(progress));

        if (progress.Item is TravelTask { PendingQuest: not null } travel)
        {
            StartQuest(travel.PendingQuest, progress.Character, 0, progress.SlotIndex, skipCostPayment: true, travel.PendingQuestSeconds);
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

        CheckAutoQuestTick();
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
