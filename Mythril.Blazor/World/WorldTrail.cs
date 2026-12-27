namespace Mythril.Blazor.World;

public enum WorldPanel { None, Location, Locations, Inventory, Cadences, Workshop, Hero, Menu, Journal, Feedback, Item }

/// <param name="Name">Which location, hero, item or page, for the panels that show one.</param>
public readonly record struct WorldView(WorldPanel Panel, string? Name = null);

/// <summary>What the player opened, one from the other, to get where they are. The map comes before all of it and isn't part of it.</summary>
public static class WorldTrail
{
    /// <summary>The trail after something was opened. What isn't opened from the last panel starts a new trail.</summary>
    public static IReadOnlyList<WorldView> Open(IReadOnlyList<WorldView> trail, WorldView view)
    {
        if (view.Panel == WorldPanel.None) return [];
        var last = trail.Count > 0 ? trail[^1].Panel : WorldPanel.None;
        return view.Panel switch
        {
            // One hero after another is a change of hero, not a way deeper.
            WorldPanel.Hero when last == WorldPanel.Hero => [.. Back(trail), view],
            WorldPanel.Hero => [.. trail, view],
            WorldPanel.Location when last == WorldPanel.Locations => [.. trail, view],
            WorldPanel.Item when last == WorldPanel.Item => [.. Back(trail), view],
            WorldPanel.Item => [.. trail, view],
            WorldPanel.Journal or WorldPanel.Feedback when last == WorldPanel.Menu => [.. trail, view],
            _ => [view],
        };
    }

    public static IReadOnlyList<WorldView> Back(IReadOnlyList<WorldView> trail) => [.. trail.SkipLast(1)];
}
