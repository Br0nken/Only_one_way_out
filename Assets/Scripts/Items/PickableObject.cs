using System.Collections.Generic;
using UnityEngine;

public abstract class PickableObject : MonoBehaviour, IPickable
{
    [SerializeField] ItemData _itemData;
    [SerializeField] private GameObject _dropPrefab;

    public Sprite Icon => _itemData.icon;
    public bool IsStackable => _itemData.isStackable;
    public int StackSize => _itemData.maxStackSize;
    public ItemData ItemData => _itemData;
    public GameObject DropPrefab => _dropPrefab;

    private static readonly Dictionary<ItemData, GameObject> _resourcesPrefabCache =
        new Dictionary<ItemData, GameObject>();

    void Start()
    {
        transform.parent = null;
    }

    public virtual void OnPickup(PlayerManager player)
    {
        if (_itemData != null)
        {
            GameObject resolved = ResolvePrefab(_itemData, _dropPrefab);
            if (resolved != null)
            {
                _resourcesPrefabCache[_itemData] = resolved;
            }
        }

        Destroy(gameObject);
    }

    public virtual void OnDrop(PlayerManager player)
    {
        SpawnDropped(player);
    }

    public void SpawnDropped(PlayerManager player)
    {
        if (player == null)
        {
            Debug.LogWarning("[DropDebug] SpawnDropped: player == null");
            return;
        }

        if (player.dropPosition == null)
        {
            Debug.LogWarning($"[DropDebug] SpawnDropped: у {player.name} не назначен dropPosition");
            return;
        }

        GameObject prefab = ResolvePrefab(_itemData, _dropPrefab);
        if (prefab != null)
        {
            Vector3 pos = player.dropPosition.position;
            GameObject spawned = Instantiate(prefab, pos, Quaternion.identity);
            Debug.Log($"[DropDebug] SpawnDropped создал {prefab.name} в {pos} (факт: {spawned.transform.position})");
        }
        else
        {
            Debug.LogWarning($"[DropDebug] SpawnDropped: не удалось найти префаб для {name}", this);
        }
    }

    public static void SpawnByItemData(ItemData data, PlayerManager player)
    {
        if (data == null)
        {
            Debug.LogWarning("[DropDebug] SpawnByItemData: data == null");
            return;
        }

        if (player == null)
        {
            Debug.LogWarning("[DropDebug] SpawnByItemData: player == null");
            return;
        }

        if (player.dropPosition == null)
        {
            Debug.LogWarning($"[DropDebug] SpawnByItemData: у {player.name} не назначен dropPosition");
            return;
        }

        GameObject prefab = ResolvePrefab(data, null);
        if (prefab != null)
        {
            Vector3 pos = player.dropPosition.position;
            GameObject spawned = Instantiate(prefab, pos, Quaternion.identity);
            Debug.Log($"[DropDebug] SpawnByItemData создал {prefab.name} (data={data.name}) в {pos} (факт: {spawned.transform.position})");
        }
        else
        {
            Debug.LogWarning($"[DropDebug] SpawnByItemData: не найден префаб в Resources/Items для data={data.name}");
        }
    }

    public static GameObject ResolvePrefab(ItemData data, GameObject fallbackPrefab)
    {
        if (data != null && _resourcesPrefabCache.TryGetValue(data, out GameObject cached) && cached != null)
            return cached;

        if (data != null && data.prefab != null)
        {
            _resourcesPrefabCache[data] = data.prefab;
            return data.prefab;
        }

        GameObject loaded = null;
        if (data != null)
        {
            if (!string.IsNullOrEmpty(data.name))
                loaded = Resources.Load<GameObject>($"Items/{data.name}");

            if (loaded == null && !string.IsNullOrEmpty(data.itemName))
                loaded = Resources.Load<GameObject>($"Items/{data.itemName}");
        }

        if (loaded != null)
        {
            if (data != null)
                _resourcesPrefabCache[data] = loaded;
            return loaded;
        }

        if (fallbackPrefab != null)
            return fallbackPrefab;

        return null;
    }
}