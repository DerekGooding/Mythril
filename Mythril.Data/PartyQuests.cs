namespace Mythril.Data;

/// <summary>A stat that one hero covers in a party quest.</summary>
/// <param name="Hero">Who covers it, or comes closest.</param>
/// <param name="Seconds">How long the quest takes this hero.</param>
public sealed record PartyRole(string Stat, int Required, Character Hero, int Value, int Seconds)
{
    public bool IsCovered => Value >= Required;
}

public enum PartyPresence { Absent, Travelling, Waiting, Working }

/// <summary>
/// Party quests take all three heroes at once. Each covers a different one of the quest's three required stats, and the
/// slowest of them decides how long it takes, so three balanced heroes beat one strong one. A hero who is given the quest
/// goes there and waits. It starts, and is paid, when everyone is there, every stat is covered and the cost is in stock.
/// </summary>
public static class PartyQuests
{
    public const int Size = 3;

    /// <summary>
    /// Gives each hero a different stat so that as many as possible are covered, and then so that the slowest hero is as
    /// fast as possible.
    /// </summary>
    /// <param name="judge">How a hero does with a stat.</param>
    public static IReadOnlyList<PartyRole> Arrange(IReadOnlyList<string> stats, IReadOnlyList<Character> heroes, Func<Character, string, PartyRole> judge)
    {
        return Options(0, []).MinBy(roles => (roles.Count(r => !r.IsCovered), roles.Select(r => r.Seconds).DefaultIfEmpty(0).Max()))!;

        IEnumerable<IReadOnlyList<PartyRole>> Options(int hero, IReadOnlyList<PartyRole> given) =>
            hero == heroes.Count || given.Count == stats.Count
                ? [given]
                : stats.Where(s => given.All(r => r.Stat != s)).SelectMany(s => Options(hero + 1, [.. given, judge(heroes[hero], s)]));
    }
}
