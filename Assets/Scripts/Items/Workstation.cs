using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Workstation : MonoBehaviour, IInteractable
{
    [SerializeField] protected WorkstationType workstationType;
    [SerializeField] int _maxUses = 3;
    [SerializeField] int _currentUses;

    [Header("Звуки")]
    [SerializeField] AudioSource _audioSource;
    [SerializeField] AudioClip _craftSound;
    [SerializeField] AudioClip _breakSound;

    private List<Recipe> _cachedRecipes;
    public IReadOnlyList<Recipe> AvailableRecipes => _cachedRecipes;

    public string InteractionText => _currentUses > 0 ? "Крафтить [E]" : "Сломан";

    void Start()
    {
        _currentUses = _maxUses;
        _audioSource = GetComponent<AudioSource>();
        LoadRecipes();
    }

    private void LoadRecipes()
    {
        Recipe[] allRecipes = Resources.LoadAll<Recipe>("Recipes");
        _cachedRecipes = allRecipes
            .Where(r => r.workstationType == workstationType ||
                       r.workstationType == WorkstationType.Any)
            .ToList();
    }

    public bool CanInteract(PlayerManager player) => _currentUses > 0;

    public void Interact(PlayerManager player)
    {
        LoadRecipes();
        CraftingUI.Instance.ShowCraftingMenu(this, player);
    }

    public bool CanCraft(Recipe recipe, Inventory inventory)
    {
        if (_currentUses == 0) return false;
        return inventory.CanAffordRecipe(recipe);
    }

    public void Craft(Recipe recipe, PlayerManager player)
    {
        if (!CanCraft(recipe, player.inventory)) return;

        foreach (var requiredItem in recipe.requiredItems)
        {
            player.inventory.RemoveItems(requiredItem.itemData, requiredItem.requiredCount);
        }

        for (int i = 0; i < recipe.resultCount; i++)
        {
            Vector3 spawnPos = player.transform.position;
            var result = Instantiate(recipe.resultPrefab, spawnPos, Quaternion.identity);

            var pickable = result.GetComponent<IPickable>();
            if (pickable != null)
            {
                if (player.inventory.TryAdd(pickable, player.playerInteractor.CurrentSlot))
                {
                    pickable.OnPickup(player);
                }
            }
        }

        _audioSource.clip = _craftSound;
        _audioSource.Play();

        _currentUses--;

        if (_currentUses == 0)
        {
            StartCoroutine(PlayBreakSoundAfterDelay());
        }
    }

    private IEnumerator PlayBreakSoundAfterDelay()
    {
        yield return new WaitForSeconds(_craftSound.length);
        _audioSource.clip = _breakSound;
        _audioSource.Play();
    }
}