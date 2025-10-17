using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class InventoryItem
{
    public List<IPickable> Items { get; private set; } = new List<IPickable>();
    public int CurrentStack => Items.Count;
    public int MaxStack => Items.Count > 0 ? Items[0].StackSize : 0;
    public bool IsEmpty => Items.Count == 0;

    public InventoryItem(IPickable item)
    {
        Items.Add(item);
    }

    public bool CanStackWith(IPickable other)
    {
        if (IsEmpty) return false;

        var thisPickable = Items[0] as PickableObject;
        var otherPickable = other as PickableObject;

        return thisPickable != null &&
               otherPickable != null &&
               Items[0].IsStackable &&
               thisPickable.ItemData == otherPickable.ItemData &&
               CurrentStack < MaxStack;
    }

    public bool TryAddToStack(IPickable item)
    {
        if (!CanStackWith(item)) return false;
        Items.Add(item);
        return true;
    }

    public IPickable RemoveFromStack()
    {
        if (IsEmpty) return null;

        var item = Items[Items.Count - 1];
        Items.RemoveAt(Items.Count - 1);
        return item;
    }
}