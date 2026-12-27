namespace Mythril.Data;

public readonly record struct StatRequirement(string StatName, int MinValue);

public readonly record struct HiddenCadenceRule(string CadenceName, StatRequirement[] Requirements)
{
    public bool IsMet(Func<string, int> statLookup) =>
        Requirements.All(req => statLookup(req.StatName) >= req.MinValue);
}

/// <summary>The cadences that a hero discovers by reaching certain stats.</summary>
public class HiddenCadences : IContent<HiddenCadenceRule>
{
    public HiddenCadenceRule[] All { get; private set; } = [];

    public void Load(IEnumerable<HiddenCadenceRule> data) => All = [.. data];

    public IEnumerable<string> GetEligible(Func<string, int> statLookup) =>
        All.Where(rule => rule.IsMet(statLookup)).Select(rule => rule.CadenceName);
}
