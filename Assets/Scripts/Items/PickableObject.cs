using UnityEngine;

public abstract class PickableObject : MonoBehaviour, IPickable
{
    [SerializeField] ItemData _itemData;

    public Sprite Icon => _itemData.icon;
    public bool IsStackable => _itemData.isStackable;
    public int StackSize => _itemData.maxStackSize;
    public ItemData ItemData => _itemData;

    void Start()
    {
        transform.parent = null;
    }

    public virtual void OnPickup(PlayerManager player)
    {
        gameObject.SetActive(false);
    }

    public virtual void OnDrop(PlayerManager player)
    {
        transform.position = player.dropPosition.position;
        gameObject.SetActive(true);
    }
}