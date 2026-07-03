using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class StartingItem
{
    public ItemData item;
    [Min(1)] public int quantity = 1;
}

public class Inventory : MonoBehaviour
{
    public static Inventory Instance { get; private set; }

    [SerializeField] private int totalSlots = 45;
    [SerializeField] private StartingItem[] startingItems;
    public const int HotbarSize = 9;

    public List<InventorySlot> Slots { get; private set; }
    public int SelectedHotbarIndex { get; private set; }

    public event Action OnInventoryChanged;
    public event Action<int> OnHotbarSelectionChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        Slots = new List<InventorySlot>(totalSlots);
        for (int i = 0; i < totalSlots; i++)
            Slots.Add(new InventorySlot());

        if (startingItems != null)
            foreach (var si in startingItems)
                if (si.item != null) AddItem(si.item, si.quantity);
    }

    public bool AddItem(ItemData item, int quantity = 1)
    {
        // top up existing stacks first
        for (int i = 0; i < Slots.Count && quantity > 0; i++)
        {
            var s = Slots[i];
            if (!s.IsEmpty && s.item == item && s.quantity < item.maxStackSize)
            {
                int add = Mathf.Min(item.maxStackSize - s.quantity, quantity);
                s.quantity += add;
                quantity   -= add;
            }
        }

        // drop whatever's left into empty slots
        for (int i = 0; i < Slots.Count && quantity > 0; i++)
        {
            var s = Slots[i];
            if (s.IsEmpty)
            {
                int add = Mathf.Min(item.maxStackSize, quantity);
                s.Set(item, add);
                quantity -= add;
            }
        }

        OnInventoryChanged?.Invoke();
        return quantity == 0; 
    }

    public void SplitSlot(int sourceIndex, int targetIndex, int amount)
    {
        if (sourceIndex == targetIndex) return;
        var source = Slots[sourceIndex];
        var target = Slots[targetIndex];
        if (source.IsEmpty || amount <= 0) return;

        amount = Mathf.Min(amount, source.quantity);

        if (target.IsEmpty)
        {
            ItemData item = source.item;
            source.quantity -= amount;
            if (source.quantity <= 0) source.Clear();
            target.Set(item, amount);
        }
        else if (target.item == source.item)
        {
            int canAdd = Mathf.Min(amount, source.item.maxStackSize - target.quantity);
            source.quantity -= canAdd;
            if (source.quantity <= 0) source.Clear();
            target.quantity += canAdd;
        }

        OnInventoryChanged?.Invoke();
    }

    public void SwapSlots(int a, int b)
    {
        if (a == b || a < 0 || b < 0 || a >= Slots.Count || b >= Slots.Count) return;

        var slotA = Slots[a];
        var slotB = Slots[b];

        // same item -> merge into one stack instead of swapping the two slots
        if (!slotA.IsEmpty && !slotB.IsEmpty && slotA.item == slotB.item)
        {
            int space    = slotB.item.maxStackSize - slotB.quantity;
            int transfer = Mathf.Min(space, slotA.quantity);
            if (transfer > 0)
            {
                slotB.quantity += transfer;
                slotA.quantity -= transfer;
                if (slotA.quantity <= 0) slotA.Clear();
                OnInventoryChanged?.Invoke();
                return;
            }
        }

        (Slots[a], Slots[b]) = (Slots[b], Slots[a]);
        OnInventoryChanged?.Invoke();
    }

    public void RemoveAt(int index, int quantity = 1)
    {
        if (index < 0 || index >= Slots.Count) return;
        var s = Slots[index];
        if (s.IsEmpty) return;

        s.quantity -= quantity;
        if (s.quantity <= 0) s.Clear();

        OnInventoryChanged?.Invoke();
    }

    public void SelectHotbarSlot(int index)
    {
        if (index < 0 || index >= HotbarSize || index == SelectedHotbarIndex) return;
        SelectedHotbarIndex = index;
        OnHotbarSelectionChanged?.Invoke(index);
    }

    public InventorySlot GetSelectedSlot() => Slots[SelectedHotbarIndex];

    public int CountItem(ItemData item)
    {
        int total = 0;
        foreach (var s in Slots)
            if (!s.IsEmpty && s.item == item) total += s.quantity;
        return total;
    }

    public void LoadSlots(SlotSave[] saved, System.Collections.Generic.Dictionary<string, ItemData> lookup)
    {
        foreach (var s in Slots) s.Clear();
        if (saved == null) { OnInventoryChanged?.Invoke(); return; }
        for (int i = 0; i < saved.Length && i < Slots.Count; i++)
        {
            var sv = saved[i];
            if (string.IsNullOrEmpty(sv.itemName)) continue;
            if (lookup.TryGetValue(sv.itemName, out var item))
                Slots[i].Set(item, sv.quantity);
        }
        OnInventoryChanged?.Invoke();
    }

    public bool RemoveItem(ItemData item, int quantity)
    {
        if (CountItem(item) < quantity) return false;
        for (int i = 0; i < Slots.Count && quantity > 0; i++)
        {
            var s = Slots[i];
            if (s.IsEmpty || s.item != item) continue;
            int take = Mathf.Min(s.quantity, quantity);
            s.quantity -= take;
            quantity   -= take;
            if (s.quantity <= 0) s.Clear();
        }
        OnInventoryChanged?.Invoke();
        return true;
    }
}
