using System.Collections.Immutable;

namespace Mythril.Data;

public partial class GameStore
{
    private static GameState Reduce(GameState state, IGameAction action, GameContent content, out string? overflowItem, out int overflowQty)
    {
        overflowItem = null;
        overflowQty = 0;

        return action switch
        {
            AddResourceAction a => AddResource(state, a, content, out overflowItem, out overflowQty),
            SpendResourceAction a => SpendResource(state, a),
            CompleteQuestAction a => state with { CompletedQuests = state.CompletedQuests.Add(a.Quest.Name) },
            LockQuestAction a => state with { CompletedQuests = state.CompletedQuests.Remove(a.Quest.Name) },
            StartQuestAction a => state with { ActiveQuests = state.ActiveQuests.Add(a.Progress) },
            StartPartyAction a => state with
            {
                ActiveQuests = [.. state.ActiveQuests.Select(q => q.IsWaiting && q.Name == a.QuestName
                    ? q with { IsGathering = false, SecondsElapsed = 0, DurationSeconds = a.DurationSeconds, KeepsRequirement = a.KeepsRequirement } : q)]
            },
            KeepRequirementsAction a => state with
            {
                ActiveQuests = [.. state.ActiveQuests.Select(q => !q.IsGathering && a.CharacterNames.Contains(q.Character.Name) ? q with { KeepsRequirement = true } : q)]
            },
            CancelQuestAction a => state with
            {
                ActiveQuests = state.ActiveQuests.RemoveAll(a.Progress.IsSameTask),
                LastFinishedActivity = state.LastFinishedActivity.Remove($"{a.Progress.Character.Name}_{a.Progress.SlotIndex}")
            },
            ForgetLastActivityAction a => state with { LastFinishedActivity = state.LastFinishedActivity.Remove($"{a.CharacterName}_{a.SlotIndex}") },
            AssignCadenceAction a => AssignCadence(state, a, content),
            UnassignCadenceAction a => UnassignCadence(state, a, content),
            JunctionMagicAction a => state with
            {
                Junctions = state.Junctions
                    .RemoveAll(j => j.Character.Name == a.Character.Name && (j.Stat.Name == a.Stat.Name || j.Magic.Name == a.Magic.Name))
                    .Add(new Junction(a.Character, a.Stat, a.Magic))
            },
            UnjunctionAction a => state with
            {
                Junctions = state.Junctions.RemoveAll(j => j.Character.Name == a.Character.Name && j.Stat.Name == a.Stat.Name)
            },
            TickAction a => SurgeQuests.Recharge(state, a.DeltaSeconds) with
            {
                CurrentTime = state.CurrentTime + a.DeltaSeconds,
                ActiveQuests = [.. state.ActiveQuests.Select(q => q.IsWaiting ? q : q with { SecondsElapsed = q.SecondsElapsed + a.DeltaSeconds })]
            },
            SkipTimeAction a => state with { CurrentTime = state.CurrentTime + a.Seconds },
            UnlockAbilityAction a => UnlockAbility(state, a, content),
            UnlockCadenceAction a => state with { UnlockedCadenceNames = state.UnlockedCadenceNames.Add(a.CadenceName), HasUnseenCadence = true },
            ToggleAutoQuestAction a => state with { AutoQuestEnabled = state.AutoQuestEnabled.SetItem(a.CharacterName, a.Enabled) },
            TogglePinAction a => state with { PinnedItems = state.PinnedItems.Contains(a.ItemName) ? state.PinnedItems.Remove(a.ItemName) : state.PinnedItems.Add(a.ItemName) },
            ToggleGoalPinAction a => state with { PinnedGoals = state.PinnedGoals.Contains(a.GoalId) ? state.PinnedGoals.Remove(a.GoalId) : state.PinnedGoals.Add(a.GoalId) },
            ToggleRecipeStarAction a => state with { StarredRecipes = state.StarredRecipes.Contains(a.RecipeKey) ? state.StarredRecipes.Remove(a.RecipeKey) : state.StarredRecipes.Add(a.RecipeKey) },
            SetMagicCapacityAction a => state with { MagicCapacity = a.Capacity },
            ClearInventoryAction => state with { Inventory = [] },
            SetStateAction a => a.NewState,
            AddStatBoostAction a => AddStatBoost(state, a.CharacterName, a.StatName, a.Amount),
            UnlockLocationAction a => state with { UnlockedLocationNames = state.UnlockedLocationNames.Add(a.LocationName) },
            SetHighlightedPathAction a => state with { HighlightedPath = a.Path },
            ClearHighlightedPathAction => state with { HighlightedPath = [] },
            FinishQuestAction a => FinishQuest(state, a, content, out overflowItem, out overflowQty),
            SetActiveTabAction a => state with { ActiveTab = a.TabName },
            SetUnseenFlagsAction a => state with { HasUnseenCadence = a.Cadence, HasUnseenWorkshop = a.Workshop },
            MarkPaceNoteSeenAction => state with { HasSeenPaceNote = true },
            MarkSpellNoteSeenAction => state with { HasSeenSpellNote = true },
            SetHeroNamesAction a => state with { HeroNames = a.Names },
            SpendSurgeAction a => SurgeQuests.Spend(state, a.QuestName, a.Charges),
            SetTestModeAction a => state with { IsTestMode = a.IsTestMode },
            MarkContentSeenAction a => state with { SeenContent = state.SeenContent.Add(a.ContentId) },
            SetCharacterLocationAction a => state with { CharacterLocations = state.CharacterLocations.SetItem(a.CharacterName, a.LocationName) },
            _ => state
        };
    }

    private static GameState AddStatBoost(GameState state, string characterName, string statName, int amount)
    {
        var boosts = state.CharacterPermanentStatBoosts.GetValueOrDefault(characterName, []);
        var current = boosts.GetValueOrDefault(statName, 0);
        return state with
        {
            CharacterPermanentStatBoosts = state.CharacterPermanentStatBoosts.SetItem(characterName, boosts.SetItem(statName, current + amount))
        };
    }

    private static GameState AddResource(GameState state, AddResourceAction a, GameContent content, out string? overflowItem, out int overflowQty)
    {
        overflowItem = null;
        overflowQty = 0;

        var item = content.Items.All.FirstOrDefault(i => i.Name == a.ItemName);
        var current = state.Inventory.GetValueOrDefault(a.ItemName);
        var next = current + a.Quantity;

        if (item.Name != null && item.ItemType == ItemType.Spell && next > state.MagicCapacity)
        {
            overflowQty = next - state.MagicCapacity;
            overflowItem = a.ItemName;
            next = state.MagicCapacity;
        }

        return state with { Inventory = state.Inventory.SetItem(a.ItemName, next) };
    }

    private static GameState SpendResource(GameState state, SpendResourceAction a)
    {
        var current = state.Inventory.GetValueOrDefault(a.ItemName);
        var next = current - a.Quantity;
        if (next <= 0) return state with { Inventory = state.Inventory.Remove(a.ItemName) };
        return state with { Inventory = state.Inventory.SetItem(a.ItemName, next) };
    }

    private static GameState AssignCadence(GameState state, AssignCadenceAction a, GameContent content)
    {
        var prevOwner = state.AssignedCadences.GetValueOrDefault(a.CadenceName);
        var newState = state with { AssignedCadences = state.AssignedCadences.SetItem(a.CadenceName, a.CharacterName) };

        if (prevOwner != null && prevOwner != a.CharacterName)
        {
            newState = CleanupJunctions(newState, prevOwner, content);
        }

        return newState;
    }

    private static GameState UnassignCadence(GameState state, UnassignCadenceAction a, GameContent content)
    {
        if (!state.AssignedCadences.TryGetValue(a.CadenceName, out var owner) || owner == null)
            return state;

        var newState = state with { AssignedCadences = state.AssignedCadences.SetItem(a.CadenceName, null) };
        return CleanupJunctions(newState, owner, content);
    }

    private static GameState CleanupJunctions(GameState state, string owner, GameContent content)
    {
        var remainingCadences = state.AssignedCadences
            .Where(x => x.Value == owner)
            .Select(x => content.Cadences.All.FirstOrDefault(c => c.Name == x.Key))
            .Where(c => c.Name != null)
            .ToList();

        var invalidJunctions = state.Junctions
            .Where(j => j.Character.Name == owner)
            .Where(j =>
            {
                var abilityName = GetJunctionAbilityName(j.Stat.Name);
                return !remainingCadences.Any(c => c.Abilities.Any(ua => ua.Ability.Name == abilityName && state.UnlockedAbilities.Contains($"{c.Name}:{ua.Ability.Name}")));
            })
            .ToList();

        if (invalidJunctions.Count != 0)
        {
            var junctions = state.Junctions.ToBuilder();
            foreach (var ij in invalidJunctions) junctions.Remove(ij);
            return state with { Junctions = junctions.ToImmutable() };
        }

        return state;
    }

    private static string GetJunctionAbilityName(string statName) => statName switch
    {
        "Strength" => "J-Str",
        "Magic" => "J-Magic",
        "Vitality" => "J-Vit",
        "Speed" => "J-Speed",
        _ => "J-" + statName
    };
}
