using Microsoft.AspNetCore.Components;
using Mythril.Blazor.ViewModels;
using Mythril.Data;

namespace Mythril.Blazor.World;

/// <summary>One hero's tasks, cadences and stats, with the magic that can be junctioned to them.</summary>
public sealed partial class HeroPanel
{
    [Inject] public DashboardViewModel ViewModel { get; set; } = null!;
    [Inject] public Stats Stats { get; set; } = null!;

    [CascadingParameter] public WorldPick Pick { get; set; } = null!;
    [Parameter, EditorRequired] public Character Hero { get; set; }
    /// <summary>Called when a stat is tapped while magic is picked.</summary>
    [Parameter, EditorRequired] public EventCallback<string> OnJunction { get; set; }

    private bool _removing;
    private bool _isRenaming;

    private Item? Magic => Pick.Current is ItemQuantity { Item: { ItemType: ItemType.Spell } item } ? item : null;

    private IEnumerable<Cadence> Cadences => ViewModel.Junctions.CurrentlyAssigned(Hero);

    private IEnumerable<QuestProgress> Tasks =>
        ViewModel.Resources.ActiveQuests.Where(t => t.Character.Name == Hero.Name).OrderBy(t => t.SlotIndex);

    /// <summary>What starts again as soon as there is what it needs.</summary>
    private IEnumerable<(int Slot, IGameTask Task)> Waiting =>
        from slot in Enumerable.Range(0, ViewModel.Resources.GetTaskLimit(Hero))
        let task = ViewModel.Resources.GetWaitingRepeat(Hero, slot)
        where task is not null
        select (slot, task);

    private Junction? JunctionOn(Stat stat) =>
        ViewModel.Junctions.Junctions.FirstOrDefault(j => j.Character.Name == Hero.Name && j.Stat.Name == stat.Name);

    private async Task TapStatAsync(Stat stat)
    {
        if (_removing)
        {
            ViewModel.ClearJunction(Hero, stat);
            _removing = Stats.All.Any(s => JunctionOn(s) is not null);
        }
        else if (Magic is not null)
        {
            await OnJunction.InvokeAsync(stat.Name);
        }
    }
}
