using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    [SerializeField] int _maxSlots = 5;
    public List<InventoryItem> Slots { get; private set; }
    public int MaxSlots => _maxSlots;
    [SerializeField] AudioClip _drop;

    PlayerManager _playerManager;

    private void Awake()
    {
        Slots = new List<InventoryItem>(_maxSlots);
        for (int i = 0; i < _maxSlots; i++)
        {
            Slots.Add(null);
        }
    }

    private void Start()
    {
        _playerManager = GetComponent<PlayerManager>();
    }

    private ItemData GetSlotItemData(InventoryItem slot)
    {
        if (slot == null || slot.IsEmpty) return null;
        if (slot.ItemData != null) return slot.ItemData;

        if (slot.Items != null && slot.Items.Count > 0 && slot.Items[0] is PickableObject pickable && pickable != null)
        {
            return pickable.ItemData;
        }

        return null;
    }

    public bool TryAdd(IPickable item, int preferredSlot = -1)
    {
        for (int i = 0; i < Slots.Count; i++)
        {
            if (Slots[i] != null && Slots[i].CanStackWith(item) &&
                Slots[i].CurrentStack < Slots[i].MaxStack)
            {
                Slots[i].TryAddToStack(item);
                item.OnPickup(_playerManager);
                _playerManager.inventoryUI.UpdateUI();
                return true;
            }
        }

        if (preferredSlot >= 0 && preferredSlot < Slots.Count)
        {
            if (Slots[preferredSlot] == null)
            {
                Slots[preferredSlot] = new InventoryItem(item);
                item.OnPickup(_playerManager);
                _playerManager.inventoryUI.UpdateUI();
                return true;
            }
        }

        for (int i = 0; i < Slots.Count; i++)
        {
            if (Slots[i] == null)
            {
                Slots[i] = new InventoryItem(item);
                item.OnPickup(_playerManager);
                _playerManager.inventoryUI.UpdateUI();
                return true;
            }
        }

        return false;
    }

    public void Remove(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= Slots.Count || Slots[slotIndex] == null)
        {
            Debug.LogWarning($"[DropDebug] Remove прерван: slotIndex={slotIndex}, слот null или вне диапазона");
            return;
        }

        var slot = Slots[slotIndex];
        var dataBeforeRemove = slot.ItemData;
        int countBeforeRemove = slot.CurrentStack;

        var item = slot.RemoveFromStack();

        Debug.Log($"[DropDebug] Slot={slotIndex} | до Remove: count={countBeforeRemove}, data={(dataBeforeRemove != null ? dataBeforeRemove.name : "NULL")} | после Remove: count={slot.CurrentStack}, data={(slot.ItemData != null ? slot.ItemData.name : "NULL")} | item={(item != null ? item.GetType().Name : "NULL")}");

        if (item != null)
        {
            if (item is PickableObject pickable)
            {
                bool isUnityNull = (pickable == null);
                Debug.Log($"[DropDebug] ¬етка PickableObject: isUnityNull={isUnityNull}, dataBeforeRemove={(dataBeforeRemove != null ? dataBeforeRemove.name : "NULL")}");

                if (!isUnityNull)
                {
                    pickable.OnDrop(_playerManager);
                }
                else if (dataBeforeRemove != null)
                {
                    PickableObject.SpawnByItemData(dataBeforeRemove, _playerManager);
                }
                else
                {
                    Debug.LogWarning("[DropDebug] pickable == null и dataBeforeRemove == null Ч спавн невозможен");
                }
            }
            else
            {
                Debug.Log($"[DropDebug] ¬етка IPickable (не PickableObject): {item.GetType().Name}.OnDrop()");
                item.OnDrop(_playerManager);
            }

            if (_playerManager != null && _playerManager.audioSource != null && _drop != null)
            {
                _playerManager.audioSource.clip = _drop;
                _playerManager.audioSource.Play();
            }

            _playerManager.inventoryUI.UpdateUI();
        }

        if (slot.IsEmpty)
        {
            Slots[slotIndex] = null;
            _playerManager.inventoryUI.UpdateUI();
        }
    }

    public void UseItem(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= Slots.Count || Slots[slotIndex] == null) return;

        var item = Slots[slotIndex].Items[Slots[slotIndex].Items.Count - 1];
        if (item is IUseable useable)
        {
            Slots[slotIndex].RemoveFromStack();
            useable.Use(_playerManager);

            if (Slots[slotIndex].IsEmpty)
            {
                Slots[slotIndex] = null;
            }

            _playerManager.inventoryUI.UpdateUI();
        }
    }

    public bool HasItems(ItemData itemData, int requiredCount)
    {
        if (itemData == null || requiredCount <= 0) return false;

        int totalCount = 0;
        foreach (var slot in Slots)
        {
            if (slot != null && !slot.IsEmpty)
            {
                ItemData slotData = GetSlotItemData(slot);
                if (slotData == itemData)
                {
                    totalCount += slot.CurrentStack;
                }
            }
        }
        return totalCount >= requiredCount;
    }

    public void RemoveItems(ItemData itemData, int countToRemove)
    {
        if (itemData == null || countToRemove <= 0) return;

        int remainingToRemove = countToRemove;

        for (int i = 0; i < Slots.Count; i++)
        {
            if (Slots[i] == null || Slots[i].IsEmpty) continue;

            ItemData slotData = GetSlotItemData(Slots[i]);
            if (slotData == itemData)
            {
                while (remainingToRemove > 0 && !Slots[i].IsEmpty)
                {
                    Slots[i].RemoveFromStack();
                    remainingToRemove--;
                }

                if (Slots[i].IsEmpty)
                {
                    Slots[i] = null;
                }
            }

            if (remainingToRemove <= 0) break;
        }

        if (_playerManager != null && _playerManager.inventoryUI != null)
        {
            _playerManager.inventoryUI.UpdateUI();
        }
    }

    public bool CanAffordRecipe(Recipe recipe)
    {
        if (recipe == null || recipe.requiredItems == null) return false;

        foreach (var requiredItem in recipe.requiredItems)
        {
            if (requiredItem == null || !HasItems(requiredItem.itemData, requiredItem.requiredCount))
                return false;
        }
        return true;
    }
}