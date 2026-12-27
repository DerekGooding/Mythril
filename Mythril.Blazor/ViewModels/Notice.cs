using Mythril.Data;

namespace Mythril.Blazor.ViewModels;

/// <summary>What a notice is about, which decides where the world screen shows it.</summary>
public enum NoticeKind
{
    /// <summary>Something that isn't part of the game's world, such as feedback that was saved.</summary>
    Info,
    /// <summary>A new version of the game is ready.</summary>
    Update,
    /// <summary>A hero arrived somewhere. Only the old screen says so, because the map shows it.</summary>
    Arrived,
    /// <summary>A task that can be repeated paid its rewards.</summary>
    Reward,
    /// <summary>A quest is done for good.</summary>
    Done,
    /// <summary>A quest is done for good, and there is a new place or cadence now.</summary>
    Opened,
    /// <summary>A cadence has a new ability.</summary>
    Research,
    /// <summary>Everything that a pinned quest or ability needs is there.</summary>
    Ready,
    /// <summary>A hero changed their cadence or magic.</summary>
    Equip,
    /// <summary>What the player asked for isn't possible.</summary>
    Refused,
    /// <summary>A hero had to stop a quest.</summary>
    Stopped,
    /// <summary>There was no room for the magic that a hero earned.</summary>
    Full,
}

/// <param name="Message">The whole message, for the old screen and for screen readers.</param>
public sealed record Notice(NoticeKind Kind, string Message)
{
    /// <summary>What the world screen shows, which is shorter and can be in the words of the hero.</summary>
    public string Text { get => field ?? Message; init; }

    /// <summary>The id of the hero whom it concerns.</summary>
    public string? Hero { get; init; }

    public IReadOnlyList<ItemQuantity> Items { get; init; } = [];

    /// <summary>What there is now that wasn't there before.</summary>
    public IReadOnlyList<string> Opened { get; init; } = [];

    /// <summary>How many quests and abilities it tells about, when several finished while others were on screen.</summary>
    public int Count { get; init; } = 1;

    /// <summary>Whether a story card says that the quest is done, so that no banner has to.</summary>
    public bool HasStory { get; init; }

    public bool IsWarning => Kind is NoticeKind.Refused or NoticeKind.Stopped or NoticeKind.Full;

    /// <summary>How the old screen colours it.</summary>
    public string Severity => IsWarning ? "warning" : Kind is NoticeKind.Info or NoticeKind.Update or NoticeKind.Equip ? "info" : "success";
}
