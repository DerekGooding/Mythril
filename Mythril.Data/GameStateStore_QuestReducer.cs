namespace Mythril.Data;

public partial class GameStore
{
    private static GameState UnlockAbility(GameState state, UnlockAbilityAction a, GameContent content)
    {
        var newState = state with { UnlockedAbilities = state.UnlockedAbilities.Add(a.AbilityKey), PinnedGoals = state.PinnedGoals.Remove($"ability:{a.AbilityKey}") };
        var capacity = 30;

        foreach (var abilityKey in newState.UnlockedAbilities)
        {
            var parts = abilityKey.Split(':');
            if (parts.Length < 2) continue;

            var cadence = content.Cadences.All.FirstOrDefault(c => c.Name == parts[0]);
            if (cadence.Name == null) continue;

            var unlock = cadence.Abilities.FirstOrDefault(au => au.Ability.Name == parts[1]);
            if (unlock.Ability.Name != null && unlock.Ability.Effects != null)
            {
                foreach (var effect in unlock.Ability.Effects)
                {
                    if (effect.Type == EffectType.MagicCapacity)
                    {
                        capacity = Math.Max(capacity, effect.Value);
                    }
                }
            }
        }

        return newState with { MagicCapacity = capacity };
    }

    private static GameState FinishQuest(GameState state, FinishQuestAction a, GameContent content, out string? overflowItem, out int overflowQty)
    {
        overflowItem = null;
        overflowQty = 0;

        var progress = a.Progress;
        var item = progress.Item;
        var taskName = item.Name;
        var characterName = progress.Character.Name;
        var nextState = state;

        if (item is QuestData questData)
        {
            var charLoc = LocationAuraService.GetCharacterLocation(nextState, content, characterName);
            foreach (var reward in TaskBonusService.GetRewards(nextState, content, characterName, questData, charLoc))
            {
                nextState = AddResource(nextState, new AddResourceAction(reward.Item.Name, reward.Quantity), content, out var oI, out var oQ);
                if (oI != null) { overflowItem = oI; overflowQty = oQ; }
            }

            if (questData.StatRewards != null)
            {
                foreach (var statRew in questData.StatRewards)
                {
                    nextState = AddStatBoost(nextState, characterName, statRew.Key, statRew.Value);
                }
            }

            if (!nextState.CompletedQuests.Contains(questData.Name) && content.QuestDetails[questData.Quest].Story is not null)
                nextState = nextState with { StoryOrder = nextState.StoryOrder.Add(questData.Name) };
            nextState = nextState with
            {
                CompletedQuests = nextState.CompletedQuests.Add(questData.Quest.Name),
                PinnedGoals = nextState.PinnedGoals.Remove(ResourceManager.GoalIdOf(questData)),
            };

            if (questData.Type is QuestType.Single or QuestType.Unlock)
            {
                foreach (var cadence in content.QuestToCadenceUnlocks[questData.Quest])
                {
                    nextState = nextState with { UnlockedCadenceNames = nextState.UnlockedCadenceNames.Add(cadence.Name) };
                }

                foreach (var loc in content.Locations.All)
                {
                    if (!nextState.UnlockedLocationNames.Contains(loc.Name))
                    {
                        var isUsable = string.IsNullOrEmpty(loc.RequiredQuest) || nextState.CompletedQuests.Contains(loc.RequiredQuest);
                        if (isUsable)
                        {
                            nextState = nextState with { UnlockedLocationNames = nextState.UnlockedLocationNames.Add(loc.Name) };
                        }
                    }
                }
            }
        }
        else if (item is CadenceUnlock unlock)
        {
            var abilityKey = $"{unlock.CadenceName}:{unlock.Ability.Name}";
            nextState = UnlockAbility(nextState, new UnlockAbilityAction(abilityKey), content);
        }
        else if (item is RefinementData refinement)
        {
            nextState = AddResource(nextState, new AddResourceAction(refinement.Recipe.OutputItem.Name, refinement.Recipe.OutputQuantity), content, out var oI, out var oQ);
            if (oI != null) { overflowItem = oI; overflowQty = oQ; }
        }
        else if (item is TravelTask travel)
        {
            nextState = nextState with
            {
                CharacterLocations = nextState.CharacterLocations.SetItem(characterName, travel.DestinationLocation)
            };
            return nextState with
            {
                ActiveQuests = nextState.ActiveQuests.RemoveAll(progress.IsSameTask)
            };
        }

        // A party quest ends for everyone at once.
        var ended = progress.PartyQuest is { } party
            ? nextState.ActiveQuests.Where(q => q.PartyQuest?.Name == party.Name).Append(progress).ToList()
            : [progress];
        return nextState with
        {
            ActiveQuests = nextState.ActiveQuests.RemoveAll(q => ended.Any(q.IsSameTask)),
            LastFinishedActivity = nextState.LastFinishedActivity.SetItems(ended.Select(q => KeyValuePair.Create($"{q.Character.Name}_{q.SlotIndex}", (string?)taskName)))
        };
    }
}
