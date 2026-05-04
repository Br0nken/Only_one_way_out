using UnityEngine;

public class QuotaPit : MonoBehaviour, IInteractable
{

    [SerializeField] AudioSource _audioSource;
    [SerializeField] AudioClip _dropSound;

    public string InteractionText => "—бросить предмет [F]";
    public bool CanInteract(PlayerManager player)
    {
        var inv = player.inventory;
        int slot = player.playerInteractor.CurrentSlot;

        return slot < inv.Slots.Count && inv.Slots[slot] != null;
    }

    public void Interact(PlayerManager player)
    {
        var inv = player.inventory;
        int slot = player.playerInteractor.CurrentSlot;

        if (slot >= inv.Slots.Count) return;

        var inventoryItem = inv.Slots[slot];
        if (inventoryItem == null) return;

        var pickable = inventoryItem.Items[0] as PickableObject;
        if (pickable == null) return;

        int value = pickable.ItemData.value;

        QuotaManager.Instance.AddValue(value);

        inventoryItem.RemoveFromStack();

        if (inventoryItem.IsEmpty)
        {
            inv.Slots[slot] = null;
        }

        player.inventoryUI.UpdateUI();

        _audioSource?.PlayOneShot(_dropSound);

        if (QuotaUI.Instance.IsOpened)
            QuotaUI.Instance.Refresh();
    }
}