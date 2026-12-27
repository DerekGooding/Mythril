using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Mythril.Blazor.Services;
using Mythril.Blazor.ViewModels;
using Mythril.Data;

namespace Mythril.Blazor.World;

public enum WorldPanel { None, Location, Locations, Inventory, Cadences, Workshop, Hero, Menu, Journal, Feedback }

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
    private long _lastSent;

    private WorldPanel _panel;
    private string? _location;
    private string? _scene;
    private string? _hero;

    /// <summary>The locations that the map draws, with their place in each layout.</summary>
    private Dictionary<string, IReadOnlyDictionary<string, MapPlace>> OnMap =>
        Locations.All.Where(l => l.Map is not null).ToDictionary(l => l.Name, l => l.Map!);

    protected override void OnInitialized()
    {
        _pick = new WorldPick(StateHasChanged);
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
        switch (key)
        {
            case "1": Open(WorldPanel.Locations); break;
            case "2": Open(WorldPanel.Cadences); break;
            case "3": Open(WorldPanel.Workshop); break;
            case "Escape" when ViewModel.ShowHelp: ViewModel.CloseHelp(); break;
            case "Escape": Open(WorldPanel.None); break;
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

    private void OpenHero(string hero)
    {
        _hero = hero;
        _panel = WorldPanel.Hero;
    }

    private void Junction(string stat)
    {
        if (_pick.Current is not ItemQuantity stack || _hero is null) return;
        _pick.Clear();
        ViewModel.Junction(Find(_hero), stat, stack.Item);
    }

    private void OpenLocation(string location)
    {
        Open(WorldPanel.Location);
        _location = location;
        _scene = location;
        ViewModel.Resources.MarkLocationAsSeen(ViewModel.Resources.UsableLocations.First(l => l.Name == location));
        Update();
    }

    private void Open(WorldPanel panel)
    {
        _pick.Clear();
        _panel = panel;
        _location = _scene = null;
        if (panel == WorldPanel.Journal) ViewModel.Resources.MarkJournalSeen();
        ViewModel.SelectTab(panel switch { WorldPanel.Cadences => "cadence", WorldPanel.Workshop => "workshop", _ => "hand" });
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
        // The panel of a working hero shows the progress of their tasks, the menu shows the play time, and a location when
        // the next charge of a surge quest is back.
        var showsProgress = _panel == WorldPanel.Menu
            || (_panel == WorldPanel.Location && !Store.State.SurgeRecharge.IsEmpty)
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
        _snapshot = WorldSnapshot.Create(ViewModel.Resources, _scene);
        ViewModel.Notices.SetScene(_scene);
        // The snapshot's key covers the tasks. Every other part of the state keeps its reference until it changes.
        var state = Store.State with { CurrentTime = 0, ActiveQuests = [], SurgeRecharge = ImmutableDictionary<string, double>.Empty };
        var changed = _snapshot.Key != before || state != _rendered || ViewModel.Version.IsUpdateAvailable != _hasUpdate || ViewModel.Story.Current != _story;
        _rendered = state;
        _hasUpdate = ViewModel.Version.IsUpdateAvailable;
        if (ViewModel.Story.Current is { } story && story != _story) ViewModel.Notices.Announce($"{story.Title}. {string.Join(" ", story.Lines)}");
        _story = ViewModel.Story.Current;
        return changed;
    }

    private async Task SendAsync()
    {
        if (_canvas is null) return;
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
