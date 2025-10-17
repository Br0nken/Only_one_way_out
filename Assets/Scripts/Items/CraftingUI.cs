using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class CraftingUI : MonoBehaviour
{
    public static CraftingUI Instance;

    [SerializeField] GameObject craftingPanel;
    [SerializeField] Transform recipesContainer;
    [SerializeField] GameObject recipeButtonPrefab;

    private Workstation currentWorkstation;
    private Inventory playerInventory;

    private void Awake()
    {
        Instance = this;
        craftingPanel.SetActive(false);
    }

    public void ShowCraftingMenu(Workstation workstation, Inventory inventory)
    {
        currentWorkstation = workstation;
        playerInventory = inventory;
        craftingPanel.SetActive(true);

        foreach (Transform child in recipesContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (var recipe in workstation.availableRecipes)
        {
            var buttonObj = Instantiate(recipeButtonPrefab, recipesContainer);
            var button = buttonObj.GetComponent<Button>();
            var text = buttonObj.GetComponentInChildren<TMP_Text>();

            string costText = "";
            foreach (var cost in recipe.requiredItems)
            {
                costText += $"{cost.itemData.itemName} x{cost.requiredCount} ";
            }

            text.text = $"{recipe.recipeName}\n<size=70%>{costText}</size>";

            bool canCraft = currentWorkstation.CanCraft(recipe, playerInventory);
            button.interactable = canCraft;

            button.onClick.AddListener(() => CraftRecipe(recipe));
        }
    }

    public void HideCraftingMenu()
    {
        craftingPanel.SetActive(false);
    }

    private void CraftRecipe(Recipe recipe)
    {
        currentWorkstation.Craft(recipe, playerInventory);
    }

    private void Update()
    {
        if (craftingPanel.activeInHierarchy && Input.GetKeyDown(KeyCode.Escape))
        {
            HideCraftingMenu();
        }
    }
}