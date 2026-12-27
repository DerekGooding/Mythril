using System.Diagnostics;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Mythril.Blazor.ViewModels;
using Mythril.Data;

namespace Mythril.Blazor.World;

/// <summary>
/// Prototype of the new main screen, opened with ?world=1. It renders only when something other than the progress of a
/// task changes, and the canvas animates on its own between snapshots.
/// </summary>
public sealed partial class WorldScreen : IAsyncDisposable
{
    private static readonly TimeSpan _resyncInterval = TimeSpan.FromSeconds(1);

    [Inject] public DashboardViewModel ViewModel { get; set; } = null!;
    [Inject] public IJSRuntime JS { get; set; } = null!;

    private ElementReference _root;
    private DotNetObjectReference<WorldScreen>? _self;
    private IJSObjectReference? _canvas;
    private WorldSnapshot _snapshot = null!;
    private long _lastSent;
    private string? _scene;
    private string? _quest;

    private IEnumerable<QuestData> Quests => ViewModel.Resources.UsableLocations
        .Where(l => l.Name == _scene)
        .SelectMany(l => l.Quests)
        .Select(q => new QuestData(q, ViewModel.Resources.GetQuestDetails(q)));

    protected override void OnInitialized()
    {
        _snapshot = WorldSnapshot.Create(ViewModel.Resources, _scene);
        ViewModel.OnChanged += HandleChanged;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _self = DotNetObjectReference.Create(this);
            _canvas = await JS.InvokeAsync<IJSObjectReference>("import", "./js/world.js");
            await _canvas.InvokeVoidAsync("start", _root, _self);
        }
        await SendAsync();
    }

    /// <summary>Called by the canvas when a quest is dropped on a hero, and by a tap on a hero.</summary>
    [JSInvokable]
    public Task AssignAsync(string quest, string hero)
    {
        ViewModel.AssignQuest(quest, hero);
        _quest = null;
        Refresh();
        StateHasChanged();
        return Task.CompletedTask;
    }

    private Task TapHeroAsync(string hero)
    {
        if (_quest is not null) return AssignAsync(_quest, hero);
        var location = _snapshot.Heroes.First(h => h.Name == hero).Location;
        return WorldMap.Locations.Contains(location) ? OpenSceneAsync(location) : Task.CompletedTask;
    }

    private Task OpenSceneAsync(string? location)
    {
        _scene = location;
        _quest = null;
        Refresh();
        return Task.CompletedTask;
    }

    private void HandleChanged() => _ = InvokeAsync(async () =>
    {
        if (Refresh()) StateHasChanged();
        else if (Stopwatch.GetElapsedTime(_lastSent) >= _resyncInterval) await SendAsync();
    });

    private bool Refresh()
    {
        var before = _snapshot.Key;
        _snapshot = WorldSnapshot.Create(ViewModel.Resources, _scene);
        return _snapshot.Key != before;
    }

    private async Task SendAsync()
    {
        if (_canvas is null) return;
        _lastSent = Stopwatch.GetTimestamp();
        await _canvas.InvokeVoidAsync("update", _snapshot);
    }

    /// <summary>The heroes who are on this quest or on their way to it.</summary>
    private List<string> WorkersOn(QuestData quest) => [.. ViewModel.Resources.ActiveQuests
        .Where(t => (t.Item is TravelTask travel ? travel.PendingQuest : t.Item as QuestData)?.Name == quest.Name)
        .Select(t => t.Character.Name)];

    private static string Slug(string name) => name.ToLowerInvariant().Replace(' ', '-');

    private static string Describe(QuestData quest)
    {
        var parts = new List<string> { $"{quest.DurationSeconds} s" };
        if (quest.Requirements.Length > 0) parts.Add("needs " + string.Join(", ", quest.Requirements.Select(r => $"{r.Quantity} {r.Item.Name}")));
        if (quest.Rewards.Length > 0) parts.Add("gives " + string.Join(", ", quest.Rewards.Select(r => $"{r.Quantity} {r.Item.Name}")));
        return string.Join(" · ", parts);
    }

    public async ValueTask DisposeAsync()
    {
        ViewModel.OnChanged -= HandleChanged;
        if (_canvas is not null)
        {
            try
            {
                await _canvas.InvokeVoidAsync("stop");
                await _canvas.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
            }
        }
        _self?.Dispose();
    }
}
