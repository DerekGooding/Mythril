namespace Mythril.Data;

public class InventoryManager(GameStore gameStore, GameContent content)
{
    private readonly GameStore _gameStore = gameStore;
    private readonly Items _items = content.Items;

    public int MagicCapacity => _gameStore.State.MagicCapacity;

    public void TogglePin(string itemName) => _gameStore.Dispatch(new TogglePinAction(itemName));

    public bool IsPinned(string itemName) => _gameStore.State.PinnedItems.Contains(itemName);

    public IEnumerable<ItemQuantity> GetPinnedItems() =>
        _items.All.Where(i => IsPinned(i.Name)).Select(i => new ItemQuantity(i, GetQuantity(i)));

    public void Add(Item item, int quantity = 1)
    {
        if (quantity <= 0) return;
        _gameStore.Dispatch(new AddResourceAction(item.Name, quantity));
    }

    public bool Remove(Item item, int quantity = 1)
    {
        if (quantity <= 0) return true;
        if (!Has(item, quantity)) return false;

        _gameStore.Dispatch(new SpendResourceAction(item.Name, quantity));
        return true;
    }

    public bool Has(Item item, int quantity = 1)
    {
        if (quantity <= 0) return true;
        return _gameStore.State.Inventory.GetValueOrDefault(item.Name) >= quantity;
    }

    public int GetQuantity(Item item) => _gameStore.State.Inventory.GetValueOrDefault(item.Name);

    public void Clear() => _gameStore.Dispatch(new ClearInventoryAction());

    /// <summary>In the order of the content file. That of the stored inventory is different each time the game is opened.</summary>
    public IEnumerable<ItemQuantity> GetAll() =>
        _items.All.Where(i => _gameStore.State.Inventory.ContainsKey(i.Name)).Select(i => new ItemQuantity(i, GetQuantity(i)));

    public IEnumerable<ItemQuantity> GetItems() => GetAll().Where(i => i.Item.ItemType != ItemType.Spell);

    public IEnumerable<ItemQuantity> GetSpells() => GetAll().Where(i => i.Item.ItemType == ItemType.Spell);
}
