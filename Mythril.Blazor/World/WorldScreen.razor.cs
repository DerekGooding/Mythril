using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Mythril.Blazor.Services;
using Mythril.Blazor.ViewModels;
using Mythril.Data;

namespace Mythril.Blazor.World;

/// <summary>
/// The main screen: a map of the world, scenes of its locations, and panels for everything else. It renders only when something other than the progress of a
/// task changes, and the canvas animates on its own between snapshots.
/// </summary>
public sealed partial class WorldScreen : IAsyncDisposable
{
    private static readonly TimeSpan _resyncInterval = TimeSpan.FromSeconds(1);

    [Inject] public DashboardViewModel ViewModel { get; set; } = null!;
    [Inject] public SnackbarService Snackbar { get; set; } = null!;
    [Inject] public GameStore Store { get; set; } = null!;
    [Inject] public IJSRuntime JS { get; set; } = null!;
    [Inject] public NavigationManager Navigation { get; set; } = null!;
    [Inject] public Locations Locations { get; set; } = null!;

    private ElementReference _root;
    private DotNetObjectReference<WorldScreen>? _self;
    private IJSObjectReference? _canvas;
    private IJSObjectReference? _sound;
    private WorldPick _pick = null!;
    private WorldSnapshot _snapshot = null!;
    private GameState? _rendered;
    private bool _hasUpdate;
    private StoryEntry? _story;
    private AwayReport? _away;
    private StoryEntry? _ending;
    private long _lastSent;

    private IReadOnlyList<WorldView> _trail = [];
    private WorldPanel _panel => _trail.Count > 0 ? _trail[^1].Panel : WorldPanel.None;
    private string? _hero => _trail.LastOrDefault(v => v.Panel == WorldPanel.Hero).Name;

    /// <summary>The place whose scene is on screen. It stays there while the panel shows a hero.</summary>
    private string? _location => _trail.LastOrDefault(v => v.Panel == WorldPanel.Location).Name;

    /// <summary>The locations that the map draws.</summary>
    private Dictionary<string, MapPlace> OnMap { get; set; } = [];

    protected override void OnInitialized()
    {
        _pick = new WorldPick(StateHasChanged);
        OnMap = Locations.All.Where(l => l.Map is not null).ToDictionary(l => l.Name, l => l.Map!);
        Refresh();
        ViewModel.OnChanged += HandleChanged;
        ViewModel.OnSound += HandleSound;
        Snackbar.GiveTo(ViewModel.Notices.Add);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _self = DotNetObjectReference.Create(this);
            _canvas = await JS.InvokeAsync<IJSObjectReference>("import", "./js/world.js");
            await _canvas.InvokeVoidAsync("start", _root, _self, OnMap);
            _sound = await JS.InvokeAsync<IJSObjectReference>("import", "./js/sound.js");
            if (Refresh()) StateHasChanged(); // The save may have been read in the meantime.
        }
        await SendAsync();
    }

    /// <summary>Called by world.js when a drag starts, and with null when it ends nowhere.</summary>
    [JSInvokable]
    public void PickUp(string? key) => _pick.Drag(key);

    /// <summary>Called by world.js when a drag ends on a hero, or on a stat of the hero whose panel is open.</summary>
    [JSInvokable]
    public void Drop(string key, string? hero, string? stat)
    {
        _pick.Drop(key);
        if (stat is not null) Junction(stat);
        else if (hero is not null) TapHero(hero);
        if (_pick.Current is QuestData) _pick.Clear(); // Dragging always takes one hero at a time.
        Update();
    }

    /// <summary>Called by world.js for the keys that do something here, unless the player is typing.</summary>
    [JSInvokable]
    public void PressKey(string key)
    {
        // A card is in front of everything, and a note is closed with its button, so that nobody misses it.
        if (ViewModel.HasNote) return;
        if (ViewModel.Away is not null || ViewModel.Ending is not null)
        {
            if (key != "Escape") return;
            if (ViewModel.Away is not null) ViewModel.CloseAway();
            else ViewModel.CloseEnding();
            return;
        }
        switch (key)
        {
            case "1": Open(WorldPanel.Locations); break;
            case "2": Open(WorldPanel.Cadences); break;
            case "3": Open(WorldPanel.Workshop); break;
            case "Escape" when ViewModel.ShowHelp: ViewModel.CloseHelp(); break;
            case "Escape": Show(WorldTrail.Back(_trail)); break;
            default: ViewModel.HandleKeyDown(key); break;
        }
        Update();
    }

    /// <summary>Gives the picked thing to the hero, or opens their panel when nothing is picked.</summary>
    private void TapHero(string hero)
    {
        switch (_pick.Current)
        {
            case IDroppable item:
                ViewModel.Assign(item, Find(hero));
                // A party quest stays picked until every hero has joined.
                if (item is not QuestData { IsParty: true } party || !ViewModel.Resources.HasRoomInParty(party)) _pick.Clear();
                break;

            case ItemQuantity { Item.ItemType: ItemType.Spell }:
                OpenHero(hero); // The magic stays picked until the player chooses a stat for it.
                break;

            default:
                _pick.Clear();
                OpenHero(hero);
                break;
        }
        Update();
    }

    private void OpenHero(string hero) => _trail = WorldTrail.Open(_trail, new(WorldPanel.Hero, hero));

    private void Junction(string stat)
    {
        if (_pick.Current is not ItemQuantity stack || _hero is null) return;
        _pick.Clear();
        ViewModel.Junction(Find(_hero), stat, stack.Item);
    }

    private void OpenLocation(string location)
    {
        ViewModel.Resources.MarkLocationAsSeen(ViewModel.Resources.UsableLocations.First(l => l.Name == location));
        Show(WorldTrail.Open(_trail, new(WorldPanel.Location, location)));
    }

    /// <summary>Goes to where the player can start a pinned quest or ability.</summary>
    private void OpenGoal(IGameTask goal)
    {
        if (goal is CadenceUnlock) Show([new(WorldPanel.Cadences)]);
        else if (ViewModel.Resources.UsableLocations.FirstOrDefault(l => l.Quests.Any(q => q.Name == goal.Name)) is { Name: { } location }) OpenLocation(location);
    }

    private void OpenJournal() =>
        Show(WorldTrail.Open(_trail, new(WorldPanel.Journal, ViewModel.Resources.HasUnseenStory ? JournalPanel.Story : JournalPanel.Goals)));

    /// <summary>Leaves the screen of the ending for the story in the journal.</summary>
    private void OpenStory()
    {
        ViewModel.CloseEnding();
        Show([new(WorldPanel.Menu), new(WorldPanel.Journal, JournalPanel.Story)]);
    }

    private void OpenGoals() => Show([new(WorldPanel.Menu), new(WorldPanel.Journal, JournalPanel.Goals)]);

    private void OpenItem(string item) => Show(WorldTrail.Open(_trail, new(WorldPanel.Item, item)));

    /// <summary>Goes to where the player can get an item.</summary>
    private void OpenSource(ItemSource source)
    {
        if (source.Task is QuestData) OpenLocation(source.Place);
        else Show([new(source.IsKnown ? WorldPanel.Workshop : WorldPanel.Cadences)]);
    }

    private void Open(WorldPanel panel) => Show(WorldTrail.Open(_trail, new(panel)));

    private void Show(IReadOnlyList<WorldView> trail)
    {
        _pick.Clear();
        _trail = trail;
        if (_trail is [.., { Panel: WorldPanel.Journal, Name: JournalPanel.Story }]) ViewModel.Resources.MarkJournalSeen();
        ViewModel.SelectTab(_panel switch { WorldPanel.Cadences => "cadence", WorldPanel.Workshop => "workshop", _ => "hand" });
        Update();
    }

    /// <summary>Loads the page again without losing anything since the last time the game was saved.</summary>
    private async Task ReloadAsync(string address)
    {
        await ViewModel.SaveAsync();
        Navigation.NavigateTo(address, forceLoad: true);
    }

    private async Task ResetAsync()
    {
        if (!await JS.InvokeAsync<bool>("confirm", "Are you sure you want to reset all progress? This cannot be undone.")) return;
        await ViewModel.ResetGameAsync();
        Open(WorldPanel.None);
    }

    private void HandleChanged() => _ = InvokeAsync(async () =>
    {
        var isDue = Stopwatch.GetElapsedTime(_lastSent) >= _resyncInterval;
        // The panel of a working hero shows the progress of their tasks, the menu shows the play time, and a location how long
        // its tasks still take and when the next charge of a surge quest is back.
        var showsProgress = _panel == WorldPanel.Menu
            || (_panel == WorldPanel.Location && (!Store.State.SurgeRecharge.IsEmpty || Quests.Any(q => WorkersOn(q).Count > 0)))
            || (_panel == WorldPanel.Hero && ViewModel.Resources.ActiveQuests.Any(t => t.Character.Name == _hero));
        if (Refresh() || (isDue && showsProgress)) StateHasChanged();
        else if (isDue) await SendAsync();
    });

    private void HandleSound(GameSound sound) => _ = InvokeAsync(async () =>
    {
        if (_sound is not null) await _sound.InvokeVoidAsync("play", sound.ToString().ToLowerInvariant());
    });

    private void Update()
    {
        Refresh();
        StateHasChanged();
    }

    /// <summary>Takes a new snapshot, and returns whether anything but the time and the progress of tasks changed.</summary>
    private bool Refresh()
    {
        var before = _snapshot?.Key;
        _snapshot = WorldSnapshot.Create(ViewModel.Resources, _location) with { IsEnding = ViewModel.Ending is not null };
        ViewModel.Notices.SetScene(_location);
        // The snapshot's key covers the tasks. Every other part of the state keeps its reference until it changes.
        var state = Store.State with { CurrentTime = 0, ActiveQuests = [], SurgeRecharge = ImmutableDictionary<string, double>.Empty };
        var changed = _snapshot.Key != before || state != _rendered || ViewModel.Version.IsUpdateAvailable != _hasUpdate || ViewModel.Story.Current != _story
            || ViewModel.Away != _away || ViewModel.Ending?.Id != _ending?.Id;
        _away = ViewModel.Away;
        _ending = ViewModel.Ending;
        _rendered = state;
        _hasUpdate = ViewModel.Version.IsUpdateAvailable;
        if (ViewModel.Story.Current is { } story && story != _story) ViewModel.Notices.Announce($"{story.Title}. {string.Join(" ", story.Lines)}");
        _story = ViewModel.Story.Current;
        return changed;
    }

    private async Task SendAsync()
    {
        if (_canvas is null || ViewModel.IsLoading) return; // The map would show the places of the save as new ones.
        _lastSent = Stopwatch.GetTimestamp();
        await _canvas.InvokeVoidAsync("update", _snapshot);
    }

    public async ValueTask DisposeAsync()
    {
        ViewModel.OnChanged -= HandleChanged;
        ViewModel.OnSound -= HandleSound;
        Snackbar.GiveTo(null);
        if (_canvas is not null)
        {
            try
            {
                await _canvas.InvokeVoidAsync("stop");
                await _canvas.DisposeAsync();
                if (_sound is not null) await _sound.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
            }
        }
        _self?.Dispose();
    }
}
