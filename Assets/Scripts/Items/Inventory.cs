using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.PlayerLoop;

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
        if (slotIndex < 0 || slotIndex >= Slots.Count || Slots[slotIndex] == null) return;

        var item = Slots[slotIndex].RemoveFromStack();
        if (item != null)
        {
            item.OnDrop(_playerManager);
            AudioSource _audioSourse = _playerManager.audioSource;
            _audioSourse.clip = _drop;
            _audioSourse.Play();
            _playerManager.inventoryUI.UpdateUI();
        }

        if (Slots[slotIndex].IsEmpty)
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
        int totalCount = 0;
        foreach (var slot in Slots)
        {
            if (slot != null && !slot.IsEmpty)
            {
                var pickable = slot.Items[0] as PickableObject;
                if (pickable != null && pickable.ItemData == itemData)
                {
                    totalCount += slot.CurrentStack;
                }
            }
        }
        return totalCount >= requiredCount;
    }

    public void RemoveItems(ItemData itemData, int countToRemove)
    {
        int remainingToRemove = countToRemove;

        for (int i = 0; i < Slots.Count; i++)
        {
            _playerManager.inventoryUI.UpdateUI();
            if (Slots[i] == null || Slots[i].IsEmpty) continue;

            var pickable = Slots[i].Items[0] as PickableObject;
            if (pickable != null && pickable.ItemData == itemData)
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
    }

    public bool CanAffordRecipe(Recipe recipe)
    {
        foreach (var requiredItem in recipe.requiredItems)
        {
            if (!HasItems(requiredItem.itemData, requiredItem.requiredCount))
                return false;
        }
        return true;
    }
}