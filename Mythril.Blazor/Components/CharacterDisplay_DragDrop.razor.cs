using Mythril.Blazor.Services;
using Mythril.Data;

namespace Mythril.Blazor.Components;

public partial class CharacterDisplay
{
    private int GetPredictionDelta(Stat stat)
    {
        if (DragDropService.HoveredTarget?.character.Name != Character.Name || DragDropService.HoveredTarget?.stat.Name != stat.Name)
            return 0;

        Item? draggedMagic = null;
        if (DragDropService.Data is ItemQuantity iq && iq.Item.ItemType == ItemType.Spell) draggedMagic = iq.Item;
        if (DragDropService.Data is Item i && i.ItemType == ItemType.Spell) draggedMagic = i;
        if (DragDropService.Data is Junction junction) draggedMagic = junction.Magic;

        if (draggedMagic == null || !CanJunction(stat))
            return 0;

        return JunctionManager.GetPredictedStatDelta(Character, stat, (Item)draggedMagic);
    }

    private void HandleStatDragStart(Stat stat, Junction? junction)
    {
        if (junction != null) DragDropService.Data = junction;
    }

    private void HandleStatDragEnter(Stat stat)
    {
        var isValid = false;
        if (DragDropService.Data is ItemQuantity iq && iq.Item.ItemType == ItemType.Spell) isValid = true;
        if (DragDropService.Data is Item i && i.ItemType == ItemType.Spell) isValid = true;
        if (DragDropService.Data is Junction) isValid = true;

        if (isValid && CanJunction(stat))
        {
            DragDropService.SetHoveredTarget(Character, stat);
        }
    }

    private void HandleStatDragLeave() => DragDropService.ClearHoveredTarget();

    private void HandleStatDrop(Stat stat)
    {
        if (!CanJunction(stat)) return;

        // Another hero's spell is shared, not taken, so only a hero's own stats swap theirs.
        if (DragDropService.Data is Junction sourceJunction && sourceJunction.Character.Name == Character.Name)
        {
            var sourceChar = sourceJunction.Character;
            var sourceStat = sourceJunction.Stat;
            var sourceMagic = sourceJunction.Magic;

            var targetJunction = JunctionManager.Junctions.FirstOrDefault(j => j.Character.Name == Character.Name && j.Stat.Name == stat.Name);
            var targetMagic = targetJunction?.Magic ?? new Item();

            JunctionManager.JunctionMagic(Character, stat, sourceMagic, resourceManager.UnlockedAbilities);
            JunctionManager.JunctionMagic(sourceChar, sourceStat, targetMagic, resourceManager.UnlockedAbilities);

            SnackbarService.Show($"Swapped {sourceMagic.Name} and {targetMagic.Name ?? "None"}", "info");
        }
        else
        {
            Item? droppedMagic = null;
            if (DragDropService.Data is ItemQuantity iq && iq.Item.ItemType == ItemType.Spell) droppedMagic = iq.Item;
            if (DragDropService.Data is Item i && i.ItemType == ItemType.Spell) droppedMagic = i;
            if (DragDropService.Data is Junction shared) droppedMagic = shared.Magic;

            if (droppedMagic != null)
            {
                var magic = (Item)droppedMagic;
                var prevOwner = JunctionManager.JunctionMagic(Character, stat, magic, resourceManager.UnlockedAbilities);
                if (prevOwner != null)
                {
                    SnackbarService.Show($"{resourceManager.GetHeroName(Character)} moved {magic.Name} from {prevOwner.Stat.Name} to {stat.Name}", "info");
                }
            }
        }

        DragDropService.ClearHoveredTarget();
        DragDropService.Data = null;
    }

    private void HandleTaskDrop(IDroppable task) => OnQuestDrop.InvokeAsync(task);
}