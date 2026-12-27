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
            foreach (var cadenceName in HiddenCadenceRules.GetEligibleCadences(stat => JunctionManager.GetStatValue(character, stat)))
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

    public bool HasAbility(Character character, CadenceAbility ability) => JunctionManager.CurrentlyAssigned(character).Any(cad =>
                                                                                    cad.Abilities.Any(a => a.Ability.Name == ability.Name && _gameStore.State.UnlockedAbilities.Contains($"{cad.Name}:{a.Ability.Name}"))
        );
}