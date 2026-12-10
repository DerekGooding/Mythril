namespace Mythril.Data;

public readonly record struct StatRequirement(string StatName, int MinValue);

public readonly record struct HiddenCadenceRule(string CadenceName, StatRequirement[] Requirements)
{
    public bool IsMet(Func<string, int> statLookup) =>
        Requirements.All(req => statLookup(req.StatName) >= req.MinValue);
}

public static class HiddenCadenceRules
{
    public static readonly HiddenCadenceRule[] All =
    [
        new("Geologist", [new("Strength", 60)]),
        new("Tide-Caller", [new("Speed", 60)]),
        new("The Sentinel", [new("Vitality", 60)]),
        new("Scholar", [new("Magic", 100)]),
        new("Slayer", [new("Strength", 100), new("Speed", 100)]),
    ];

    public static IEnumerable<string> GetEligibleCadences(Func<string, int> statLookup) =>
        All.Where(rule => rule.IsMet(statLookup)).Select(rule => rule.CadenceName);
}
