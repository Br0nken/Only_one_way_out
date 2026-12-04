using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class InventoryItem
{
    public List<IPickable> Items { get; private set; } = new List<IPickable>();
    public ItemData ItemData { get; private set; }
    public int CurrentStack => Items.Count;
    public int MaxStack => ItemData != null ? ItemData.maxStackSize : (Items.Count > 0 ? Items[0].StackSize : 0);
    public bool IsEmpty => Items.Count == 0;

    public InventoryItem(IPickable item)
    {
        if (item is PickableObject pickable)
        {
            ItemData = pickable.ItemData;
        }
        Items.Add(item);
    }

    public bool CanStackWith(IPickable other)
    {
        if (IsEmpty) return false;

        var otherPickable = other as PickableObject;
        ItemData currentData = ItemData != null ? ItemData : (Items[0] as PickableObject)?.ItemData;

        return currentData != null &&
               otherPickable != null &&
               currentData.isStackable &&
               currentData == otherPickable.ItemData &&
               CurrentStack < MaxStack;
    }

    public bool TryAddToStack(IPickable item)
    {
        if (!CanStackWith(item)) return false;

        if (ItemData == null && item is PickableObject pickable)
        {
            ItemData = pickable.ItemData;
        }

        Items.Add(item);
        return true;
    }

    public IPickable RemoveFromStack()
    {
        if (IsEmpty) return null;

        var item = Items[Items.Count - 1];
        Items.RemoveAt(Items.Count - 1);

        if (Items.Count == 0)
        {
            ItemData = null;
        }

        return item;
    }
}