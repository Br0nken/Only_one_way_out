using UnityEngine;

[CreateAssetMenu(fileName = "New Recipe", menuName = "Survival/Recipe")]
public class Recipe : ScriptableObject
{
    public string recipeName;
    public RequiredItem[] requiredItems;
    public GameObject resultPrefab;
    public int resultCount;
    public WorkstationType workstationType;
}

public enum WorkstationType
{
    Workbench,
    MedicalTable,
    ElectricalTable,
    Any
}