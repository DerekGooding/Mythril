using Mythril.Data;

namespace Mythril.Blazor.World;

/// <summary>What the world canvas needs in order to draw, and to animate by itself until the next snapshot.</summary>
/// <param name="Region">The kind of place that the scene is, for locations without art.</param>
/// <param name="IsRestored">Whether the scene has its colours. The map always does.</param>
public sealed record WorldSnapshot(string? Scene, string? Region, bool IsRestored, WorldHero[] Heroes, string[] Unlocked)
{
    /// <summary>How many notes the player has recovered. The music of the map gains a part with each.</summary>
    public int Notes { get; init; }

    /// <summary>The open places whose story is done, which look different on the map.</summary>
    public string[] Restored { get; init; } = [];

    /// <summary>Whether the note of the scene's region is among them, which adds to the music there.</summary>
    public bool IsAwake { get; init; }

    /// <summary>Whether the story on screen is told with the music of the ending.</summary>
    public bool IsEnding { get; init; }

    /// <summary>The same for two snapshots that differ only in how far the running tasks are.</summary>
    public string Key => string.Join('|',
        [Scene ?? "", $"{IsRestored}", string.Join(',', Unlocked), .. Heroes.Select(h => $"{h.Name}@{h.Location}:{string.Join('+', h.Cadences)}:{h.Task?.Id}:{h.IsWaiting}")]);

    public static WorldSnapshot Create(ResourceManager resources, string? scene)
    {
        var tasks = resources.ActiveQuests;
        var region = scene is null ? null : resources.GetLocation(scene).Type;
        var notes = resources.RecoveredNotes.ToList();
        return new WorldSnapshot(
            scene,
            region,
            resources.UsableLocations.FirstOrDefault(l => l.Name == scene) is not { } place || resources.IsRestored(place),
            [.. resources.Characters.Select(c => new WorldHero(
                c.Name, resources.GetHeroName(c), c.Color, resources.GetCharacterLocation(c),
                [.. resources.JunctionManager.CurrentlyAssigned(c).Select(cadence => cadence.Name)], CurrentTask(resources, tasks, c),
                tasks.Any(t => t.Character.Name == c.Name && t.IsWaiting)))],
            [.. resources.UsableLocations.Where(resources.IsOpen).Select(l => l.Name)])
        {
            Restored = [.. resources.UsableLocations.Where(resources.IsRestored).Select(l => l.Name)],
            Notes = notes.Count,
            IsAwake = notes.Any(n => n.Region == region),
        };
    }

    private static IEnumerable<ItemQuantity> RewardsOf(ResourceManager resources, QuestProgress task) => task.Item switch
    {
        QuestData quest => resources.GetRewards(quest, task.Character),
        TravelTask { PendingQuest: { } next } => resources.GetRewards(next, task.Character),
        RefinementData { Recipe: var recipe } => [new(recipe.OutputItem, recipe.OutputQuantity)],
        _ => [],
    };

    // A hero with several tasks can only be shown doing one, and a journey changes where they are.
    private static WorldTask? CurrentTask(ResourceManager resources, List<QuestProgress> tasks, Character hero) => tasks
        .Where(t => t.Character.Name == hero.Name && !t.IsWaiting)
        .OrderByDescending(t => t.Item is TravelTask)
        .ThenBy(t => t.SlotIndex)
        .Select(t => new WorldTask(
            $"{t.SlotIndex}-{t.StartTime.Ticks}-{t.IsCompleted}",
            t.Item is TravelTask { PendingQuest: { } next } ? next.Name : t.Name,
            (t.Item as TravelTask)?.OriginLocation,
            (t.Item as TravelTask)?.DestinationLocation,
            t.SecondsElapsed,
            t.DurationSeconds,
            [.. RewardsOf(resources, t).Select(r => r.Item.Name)]))
        .FirstOrDefault();
}

/// <param name="Name">The hero's id, by which world.js finds their art.</param>
/// <param name="Label">What the player calls them.</param>
/// <param name="Cadences">What the hero has equipped, which decides their outfit.</param>
/// <param name="IsWaiting">Whether the hero is at a party quest that hasn't started.</param>
public sealed record WorldHero(string Name, string Label, string Color, string Location, string[] Cadences, WorldTask? Task, bool IsWaiting = false)
{
    public string Status => Task switch
    {
        null when IsWaiting => "Waiting",
        null => $"Idle in {Location}",
        { To: { } destination } => $"Walking to {destination}",
        _ => Task.Name,
    };
}

/// <param name="From">Where a journey starts, or null when the task is not a journey.</param>
/// <param name="To">Where a journey ends, or null when the task is not a journey.</param>
/// <param name="Rewards">The items whose pictures will be shown when it ends.</param>
public sealed record WorldTask(string Id, string Name, string? From, string? To, double Elapsed, int Duration, string[] Rewards);
