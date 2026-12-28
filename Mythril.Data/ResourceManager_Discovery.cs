namespace Mythril.Data;

public partial class ResourceManager
{
    public void UpdateUsableLocations()
    {
        var usable = UsableLocations;

        foreach (var loc in usable)
        {
            if (!UnlockedLocationNames.Contains(loc.Name))
            {
                _gameStore.Dispatch(new UnlockLocationAction(loc.Name));
            }
        }
    }

    public void CheckHiddenCadences()
    {
        foreach (var character in Characters)
        {
            foreach (var cadenceName in _content.HiddenCadences.GetEligible(stat => JunctionManager.GetStatValue(character, stat)))
            {
                UnlockCadenceByName(cadenceName);
            }
        }
    }

    private void UnlockCadenceByName(string name)
    {
        var cadence = _cadences.All.FirstOrDefault(c => c.Name == name);
        if (cadence.Name != null) UnlockCadence(cadence);
    }

    public void UnlockAbility(string cadenceName, string abilityName)
    {
        var key = $"{cadenceName}:{abilityName}";
        if (!_gameStore.State.UnlockedAbilities.Contains(key))
        {
            _gameStore.Dispatch(new UnlockAbilityAction(key));
        }
    }

    /// <summary>
    /// Whether the player has come across an item: they have some, a quest they did gave it, or a recipe they learned makes it.
    /// Nothing of this is ever undone, so an item that was discovered once stays discovered.
    /// </summary>
    public bool IsDiscovered(string item)
    {
        var state = _gameStore.State;
        return state.Inventory.ContainsKey(item)
            || _questDetails.ByKey.Any(q => state.CompletedQuests.Contains(q.Key.Name) && q.Value.Rewards.Any(r => r.Item.Name == item))
            || _refinements.ByKey.Any(r => r.Value.Recipes.Values.Any(recipe => recipe.OutputItem.Name == item)
                && _cadences.All.Any(c => state.UnlockedAbilities.Contains($"{c.Name}:{r.Key.Name}")));
    }

    /// <summary>Whether an ability costs something that the player hasn't come across, so that it still is a secret.</summary>
    public bool IsUnknown(CadenceUnlock ability) =>
        !UnlockedAbilities.Contains($"{ability.CadenceName}:{ability.Name}") && !IsInProgress(ability) && (ability.Requirements ?? []).Any(r => !IsDiscovered(r.Item.Name));

    public bool HasAbility(Character character, CadenceAbility ability) => JunctionManager.CurrentlyAssigned(character).Any(cad =>
                                                                                    cad.Abilities.Any(a => a.Ability.Name == ability.Name && _gameStore.State.UnlockedAbilities.Contains($"{cad.Name}:{a.Ability.Name}"))
        );
}