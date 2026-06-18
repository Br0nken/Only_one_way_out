using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CraftingUI : MonoBehaviour
{
    public static CraftingUI Instance;

    [Header("UI")]
    [SerializeField] GameObject craftingPanel;
    [SerializeField] Transform recipesContainer;
    [SerializeField] GameObject recipeButtonPrefab;

    [Header("Uses UI (ВАЖНО)")]
    [SerializeField] private TMP_Text usesText;
    [SerializeField] private TMP_Text workstationNameText;

    private Workstation currentWorkstation;
    private PlayerManager currentPlayer;

    private void Awake()
    {
        Instance = this;
        craftingPanel.SetActive(false);
    }

    public void RefreshUI()
    {
        foreach (Transform child in recipesContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (var recipe in currentWorkstation.AvailableRecipes)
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

            bool canCraft = currentWorkstation.CanCraft(recipe, currentPlayer.inventory);
            button.interactable = canCraft;

            button.onClick.AddListener(() => CraftRecipe(recipe));
        }
    }

    public void UpdateUses(int current, int max)
    {
        if (usesText == null) return;

        usesText.text = $"Использования: {current}/{max}";
    }

    private void UpdateUsesInternal()
    {
        if (currentWorkstation == null) return;
        UpdateUses(currentWorkstation.GetCurrentUses(), currentWorkstation.GetMaxUses());
    }

    private void CraftRecipe(Recipe recipe)
    {
        currentWorkstation.Craft(recipe, currentPlayer);

        RefreshUI();
        UpdateUsesInternal();
    }

    public void HideCraftingMenu()
    {
        craftingPanel.SetActive(false);

        if (usesText != null)
            usesText.text = "";
    }

    private bool wasPausedBefore;

    public void ShowCraftingMenu(Workstation workstation, PlayerManager player)
    {
        currentWorkstation = workstation;
        currentPlayer = player;

        craftingPanel.SetActive(true);

        // Запоминаем была ли пауза
        wasPausedBefore = PauseManager.Instance != null && PauseManager.Instance.IsPaused;

        player.playerUI.HideUIBars();

        RefreshUI();
        UpdateUsesInternal();
    }

    private void Update()
    {
        if (!craftingPanel.activeInHierarchy) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HideCraftingMenu();
            currentPlayer.playerUI.ShowUIBars();
            GameManager.Instance.ignoreNextEscape = true;
            GameManager.Instance.Resume();
        }
    }
}