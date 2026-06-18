using UnityEngine;

public enum LootZone
{
    Common,
    Medical,
    Electrical,
    Any
}

[System.Serializable]
public class ZoneSpawnSettings
{
    public LootZone zone;
    public int weight = 10;
    public int minCount = 1;
    public int maxCount = 999;
}

[CreateAssetMenu(fileName = "New Item", menuName = "Survival/Item")]
public class ItemData : ScriptableObject
{
    [Header("Base")]
    public string itemName;
    public Sprite icon;
    public bool isStackable = true;
    public int maxStackSize = 1;

    [Header("Spawn Settings")]
    public LootZone[] zones;

    [Header("Zone-specific settings (optional)")]
    public ZoneSpawnSettings[] zoneOverrides;

    public int baseWeight = 10;
    public int minCount = 0;
    public int maxCount = 999;

    [Header("Economy")]
    public int value = 10;

    [Header("Prefab")]
    public GameObject prefab;

    // Вспомогательный метод для получения настроек под зону
    public void GetSpawnSettings(LootZone targetZone, out int weight, out int minCount, out int maxCount)
    {
        if (zoneOverrides != null)
        {
            foreach (var ov in zoneOverrides)
            {
                if (ov.zone == targetZone)
                {
                    weight = ov.weight;
                    minCount = ov.minCount;
                    maxCount = ov.maxCount;
                    return;
                }
            }
        }

        // Дефолтные
        weight = baseWeight;
        minCount = this.minCount;
        maxCount = this.maxCount;
    }
}