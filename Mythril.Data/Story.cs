using System.Text.Json;

namespace Mythril.Data;

/// <summary>One part of the world story.</summary>
/// <param name="StartsAfter">The quest that opens the act, or null when it opens with the game.</param>
/// <param name="EndsWith">The quest that closes it.</param>
/// <param name="HasSong">Whether the music of the ending plays when it closes.</param>
public sealed record Act(string Name, string[] Opening, string[] Closing, string? StartsAfter, string EndsWith, bool HasSong = false);

/// <summary>A piece of the story that the player has reached.</summary>
/// <param name="Id">What <see cref="GameState.SeenContent"/> keeps once the player has read it.</param>
/// <param name="Picture">The name of its picture in assets/story, which may not exist.</param>
public sealed record StoryEntry(string Id, string Title, string[] Lines, string? Picture = null, bool HasSong = false);

/// <summary>The acts of the world story. What a single quest tells is in its <see cref="QuestDetail.Story"/>.</summary>
public class Story : IContent<Act>
{
    public Act[] All { get; private set; } = [];

    public void Load(IEnumerable<Act> data) => All = [.. data];

    internal static Act Read(ContentNode node, Dictionary<string, ContentNode> nodes) => new(
        node.Name, Lines(node, "opening"), Lines(node, "closing"),
        node.InEdges.TryGetValue("requires_quest", out var start) && start.Count > 0 ? nodes[start[0].TargetId].Name : null,
        nodes[node.OutEdges["ends_with"][0].TargetId].Name,
        node.Data.TryGetValue("song", out var song) && song is JsonElement { ValueKind: JsonValueKind.True });

    private static string[] Lines(ContentNode node, string key) => ((JsonElement)node.Data[key]).Deserialize<string[]>()!;

    /// <summary>Everything the player has been told so far, in the order it happened.</summary>
    public static IReadOnlyList<StoryEntry> GetJournal(GameState state, GameContent content)
    {
        // Older saves don't know the order of what they finished. Those quests come first, in the order of the content file.
        var known = state.StoryOrder.ToHashSet();
        var quests = content.Quests.All.Select(q => q.Name).Where(name => !known.Contains(name))
            .Concat(state.StoryOrder).Where(state.CompletedQuests.Contains);
        var details = content.QuestDetails.ByKey.ToDictionary(q => q.Key.Name, q => q.Value);

        var journal = content.Story.All.Where(a => a.StartsAfter is null).Select(Open).ToList();
        foreach (var name in quests)
        {
            if (details.TryGetValue(name, out var detail) && detail.Story is { } story) journal.Add(new($"story:{name}", name, [story]));
            journal.AddRange(content.Story.All.Where(a => a.EndsWith == name).Select(a => new StoryEntry($"act-end:{a.Name}", $"{a.Name}: the end", a.Closing, $"{FileName(a)}_closing", a.HasSong)));
            journal.AddRange(content.Story.All.Where(a => a.StartsAfter == name).Select(Open));
        }
        return journal;

        static StoryEntry Open(Act act) => new($"act:{act.Name}", act.Name, act.Opening, $"{FileName(act)}_opening");

        static string FileName(Act act) => act.Name.ToLowerInvariant().Replace(' ', '_');
    }
}
