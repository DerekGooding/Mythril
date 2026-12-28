namespace Mythril.Data;

public partial class ResourceManager
{
    public string DefaultLocationName =>
        _locations.All.Length > 0 ? _locations.All[0].Name : "Village";

    public string GetCharacterLocation(Character character) =>
        _gameStore.State.CharacterLocations.TryGetValue(character.Name, out var loc) && !string.IsNullOrEmpty(loc)
            ? loc
            : DefaultLocationName;

    public void SetCharacterLocation(Character character, string locationName) =>
        _gameStore.Dispatch(new SetCharacterLocationAction(character.Name, locationName));

    public IEnumerable<Character> GetCharactersAtLocation(string locationName) =>
        Characters.Where(c => string.Equals(GetCharacterLocation(c), locationName, StringComparison.OrdinalIgnoreCase));

    public string? GetLocationForQuest(Quest quest)
    {
        var loc = _locations.All.FirstOrDefault(l => l.Quests.Any(q => q.Name == quest.Name));
        return string.IsNullOrEmpty(loc.Name) ? null : loc.Name;
    }

    public int GetTravelSeconds(Character character, string destinationLocation)
    {
        var origin = GetCharacterLocation(character);
        if (string.Equals(origin, destinationLocation, StringComparison.OrdinalIgnoreCase))
            return 0;

        var originType = GetLocation(origin).Type;
        var destType = GetLocation(destinationLocation).Type;
        var assigned = JunctionManager.CurrentlyAssigned(character);
        return TravelService.GetTravelSeconds(_content.TravelRoutes, origin, destinationLocation, originType, destType, assigned, UnlockedAbilities,
            TaskBonusService.GetPartyBonus(_gameStore.State, _content, EffectType.TravelReduction).Percent);
    }

    public IReadOnlyList<ActiveLocationAura> GetActiveAurasAtLocation(string locationName) =>
        LocationAuraService.GetActiveAurasAtLocation(_gameStore.State, _content, locationName);

    public int GetEffectiveRequiredStat(QuestData quest, Character character, int baseRequired)
    {
        var questLoc = GetLocationForQuest(quest.Quest) ?? GetCharacterLocation(character);
        var locReduction = LocationAuraService.GetAuraBonus(_gameStore.State, _content, questLoc, LocationAuraService.StatGateReductionTarget);
        var personalReduction = LocationAuraService.GetPersonalAuraBonus(_gameStore.State, _content, character.Name, LocationAuraService.StatGateReductionTarget);
        return LocationAuraService.GetEffectiveRequiredStat(baseRequired, Math.Max(locReduction, personalReduction));
    }

    /// <summary>What a quest for one hero asks of each stat, measured by the hero who comes closest to it.</summary>
    public IReadOnlyList<StatNeed> GetStatNeeds(QuestData quest) =>
    [
        .. (quest.RequiredStats ?? []).Select(r => Characters
            .Select(hero => new StatNeed(r.Key, GetEffectiveRequiredStat(quest, hero, r.Value), JunctionManager.GetStatValue(hero, r.Key)))
            .MaxBy(n => n.Best - n.Required)!)
    ];
}
