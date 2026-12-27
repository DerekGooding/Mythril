using System.Collections.Immutable;
using System.Globalization;
using System.Text;

namespace Mythril.Data;

/// <summary>
/// What the player calls the heroes. <see cref="Character.Name"/> is the id that saves, art and tests use. It never
/// changes, and the player never sees it.
/// </summary>
public static class HeroNames
{
    /// <summary>The most characters a name can have, counted as the player sees them.</summary>
    public const int MaxLength = 12;

    /// <summary>The name a hero has until the player chooses another one.</summary>
    public static string GetDefault(string heroId) => heroId switch
    {
        "Protagonist" => "Ash",
        "Wifu" => "Rowan",
        "Himbo" => "Wren",
        _ => heroId
    };

    public static string Get(GameState state, string heroId) => state.HeroNames.GetValueOrDefault(heroId, GetDefault(heroId));

    /// <summary>
    /// Makes a typed name safe to show: one line, without invisible characters or stacks of accents, and not too long.
    /// </summary>
    public static string Clean(string? typed)
    {
        var text = new StringBuilder();
        var marks = 0;
        foreach (var rune in (typed ?? "").EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            if (Rune.IsWhiteSpace(rune))
            {
                if (text.Length > 0 && text[^1] != ' ') text.Append(' ');
                continue;
            }
            if (rune == Rune.ReplacementChar || category is UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned) continue;

            var isMark = category is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark;
            marks = isMark ? marks + 1 : 0;
            if (isMark && (marks > 2 || text.Length == 0 || text[^1] == ' ')) continue;
            text.Append(rune);
        }

        var name = new StringInfo(text.ToString().Trim());
        return name.LengthInTextElements <= MaxLength ? name.String : name.SubstringByTextElements(0, MaxLength).Trim();
    }

    /// <summary>
    /// The names after these changes, or why they can't be made. An empty name brings the starting name back. Changes are
    /// checked together, so two heroes can swap names.
    /// </summary>
    public static (ImmutableDictionary<string, string> Names, string? Problem) Change(
        ImmutableDictionary<string, string> names, IEnumerable<KeyValuePair<string, string?>> typed, IReadOnlyList<Character> heroes)
    {
        var changed = names;
        foreach (var (heroId, text) in typed.Where(t => heroes.Any(h => h.Name == t.Key)))
        {
            var name = Clean(text);
            changed = name.Length == 0 || name == GetDefault(heroId) ? changed.Remove(heroId) : changed.SetItem(heroId, name);
        }

        var taken = heroes.Select(h => changed.GetValueOrDefault(h.Name, GetDefault(h.Name)))
            .GroupBy(n => n, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        return taken is null ? (changed, null) : (names, $"Two heroes can't both be called {taken.First()}.");
    }
}
