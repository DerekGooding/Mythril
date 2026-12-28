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

    /// <summary>Called when a hero without magic wants to make some.</summary>
    [Parameter, EditorRequired] public EventCallback OnWorkshop { get; set; }

    private bool _removing;
    private Stat? _locked;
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

    private IEnumerable<ItemQuantity> Spells => ViewModel.Resources.Inventory.GetSpells().Where(s => s.Quantity > 0);

    /// <summary>What the hero needs before magic can go on a stat, as far as the player has found it.</summary>
    private string DescribeLock(Stat stat)
    {
        var ability = JunctionManager.GetJunctionAbilityName(stat.Name);
        var teachers = ViewModel.Resources.UnlockedCadences.Where(c => c.Abilities.Any(a => a.Ability.Name == ability)).Select(c => c.Name).ToList();
        var ready = teachers.Where(c => ViewModel.Resources.UnlockedAbilities.Contains($"{c}:{ability}")).ToList();
        if (ready.Count > 0) return $"{stat.Name} is locked. {ability} opens it: equip {string.Join(" or ", ready)}.";
        if (teachers.Count > 0 && ViewModel.Resources.UnlockedCadences.SelectMany(c => c.Abilities).Where(a => a.Ability.Name == ability).All(ViewModel.Resources.IsUnknown))
        {
            return $"{stat.Name} is locked. {string.Join(" or ", teachers)} can open it, but you haven't found everything it needs.";
        }
        return teachers.Count > 0
            ? $"{stat.Name} is locked. {ability} opens it: research it with {string.Join(" or ", teachers)}."
            : $"{stat.Name} is locked. What opens it is not discovered yet.";
    }

    private async Task TapStatAsync(Stat stat)
    {
        _locked = ViewModel.Junctions.CanJunction(Hero, stat.Name) ? null : stat;
        if (_locked is not null && Magic is null) ViewModel.Notices.Announce(DescribeLock(stat));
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
