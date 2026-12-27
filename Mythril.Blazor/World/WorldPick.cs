using Mythril.Data;

namespace Mythril.Blazor.World;

/// <summary>
/// What the player has picked up to give to a hero: a quest, cadence, ability, recipe or item. The world screen
/// cascades it to its panels, so that the cards which the old screen only drags can also be tapped.
/// </summary>
public sealed class WorldPick(Action onChanged)
{
    private readonly Dictionary<string, object> _offered = [];

    public object? Current { get; private set; }

    /// <summary>Whether it is being dragged, and not picked by a tap.</summary>
    public bool IsDragged { get; private set; }

    public bool IsPicked(object thing) => Current is not null && KeyOf(Current) == KeyOf(thing);

    /// <summary>Makes a thing available for dragging, and returns the key by which world.js names it.</summary>
    public string Offer(object thing)
    {
        var key = KeyOf(thing);
        _offered[key] = thing;
        return key;
    }

    public void Drag(string? key) => Set(key is null ? null : _offered.GetValueOrDefault(key), isDragged: true);

    /// <summary>Ends a drag, and leaves the thing picked.</summary>
    public void Drop(string key) => Set(_offered.GetValueOrDefault(key));

    /// <summary>Picks a thing up, or puts it back when it was picked already.</summary>
    public void Toggle(object thing) => Set(IsPicked(thing) ? null : thing);

    public void Clear() => Set(null);

    private void Set(object? thing, bool isDragged = false)
    {
        Current = thing;
        IsDragged = isDragged && thing is not null;
        onChanged();
    }

    public static string NameOf(object thing) => thing switch
    {
        ItemQuantity stack => stack.Item.Name,
        Cadence cadence => cadence.Name,
        IGameTask task => task.Name,
        _ => throw new ArgumentException($"A {thing.GetType().Name} can't be picked.", nameof(thing)),
    };

    /// <summary>Ends the test id of the button that picks the thing.</summary>
    public static string IdOf(object thing) =>
        WorldScreen.Slug(thing is CadenceUnlock unlock ? $"{unlock.CadenceName} {unlock.Name}" : NameOf(thing));

    // Several cadences teach the same ability.
    private static string KeyOf(object thing) =>
        $"{thing.GetType().Name}:{(thing as CadenceUnlock?)?.CadenceName}:{NameOf(thing)}";
}
