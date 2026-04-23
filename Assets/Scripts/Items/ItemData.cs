using UnityEngine;

public enum LootZone
{
    Common,
    Medical,
    Electrical,
    Any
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
    public int baseWeight = 10;
    public int minCount = 0;
    public int maxCount = 999;

    [Header("Economy")]
    public int value = 10;

    [Header("Prefab")]
    public GameObject prefab;
}