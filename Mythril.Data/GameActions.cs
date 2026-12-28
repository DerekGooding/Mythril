using System.Collections.Immutable;

namespace Mythril.Data;

public interface IGameAction
{ }

public record AddResourceAction(string ItemName, int Quantity) : IGameAction;
public record SpendResourceAction(string ItemName, int Quantity) : IGameAction;
public record CompleteQuestAction(Quest Quest) : IGameAction;
public record LockQuestAction(Quest Quest) : IGameAction;
public record StartQuestAction(QuestProgress Progress) : IGameAction;
/// <summary>The tasks these heroes have under way go on, even if their stats no longer suffice.</summary>
public record KeepRequirementsAction(IReadOnlyCollection<string> CharacterNames) : IGameAction;
/// <summary>Starts a party quest for the heroes who wait there.</summary>
public record StartPartyAction(string QuestName, int DurationSeconds, bool KeepsRequirement) : IGameAction;
public record CancelQuestAction(QuestProgress Progress) : IGameAction;
public record ForgetLastActivityAction(string CharacterName, int SlotIndex) : IGameAction;
public record AssignCadenceAction(string CadenceName, string CharacterName) : IGameAction;
public record UnassignCadenceAction(string CadenceName) : IGameAction;
public record JunctionMagicAction(Character Character, Stat Stat, Item Magic) : IGameAction;
public record UnjunctionAction(Character Character, Stat Stat) : IGameAction;
public record TickAction(double DeltaSeconds) : IGameAction;
public record SkipTimeAction(double Seconds) : IGameAction;
public record UnlockAbilityAction(string AbilityKey) : IGameAction;
public record UnlockCadenceAction(string CadenceName) : IGameAction;
public record ToggleAutoQuestAction(string CharacterName, bool Enabled) : IGameAction;
public record TogglePinAction(string ItemName) : IGameAction;
public record ToggleGoalPinAction(string GoalId) : IGameAction;
public record ToggleRecipeStarAction(string RecipeKey) : IGameAction;
public record SetMagicCapacityAction(int Capacity) : IGameAction;
public record ClearInventoryAction() : IGameAction;
public record SetStateAction(GameState NewState) : IGameAction;
public record AddStatBoostAction(string CharacterName, string StatName, int Amount) : IGameAction;
public record UnlockLocationAction(string LocationName) : IGameAction;
public record SetHighlightedPathAction(ImmutableHashSet<string> Path) : IGameAction;
public record ClearHighlightedPathAction() : IGameAction;
public record FinishQuestAction(QuestProgress Progress) : IGameAction;
public record SetActiveTabAction(string TabName) : IGameAction;
public record SetUnseenFlagsAction(bool Cadence, bool Workshop) : IGameAction;
public record MarkPaceNoteSeenAction : IGameAction;
public record MarkSpellNoteSeenAction : IGameAction;
public record SetHeroNamesAction(ImmutableDictionary<string, string> Names) : IGameAction;
/// <param name="Charges">Negative when a cancelled run gives its charge back.</param>
public record SpendSurgeAction(string QuestName, int Charges) : IGameAction;
public record SetTestModeAction(bool IsTestMode) : IGameAction;
public record MarkContentSeenAction(string ContentId) : IGameAction;
public record SetCharacterLocationAction(string CharacterName, string LocationName) : IGameAction;