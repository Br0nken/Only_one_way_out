using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Workstation : MonoBehaviour, IInteractable
{
    [SerializeField] protected WorkstationType workstationType;

    [Header("Uses")]
    [SerializeField] int _maxUses = 3;
    [SerializeField] int _currentUses;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Sprite _brokenSprite;

    [Header("Audio")]
    [SerializeField] AudioSource _audioSource;
    [SerializeField] AudioClip _craftSound;
    [SerializeField] AudioClip _breakSound;

    private List<Recipe> _cachedRecipes;

    public IReadOnlyList<Recipe> AvailableRecipes => _cachedRecipes;

    public int GetCurrentUses() => _currentUses;
    public int GetMaxUses() => _maxUses;

    public string InteractionText =>
        _currentUses > 0 ? "Êנאפעטעü [F]" : "";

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

    public bool CanInteract(PlayerManager player)
    {
        return _currentUses > 0;
    }

    public void Interact(PlayerManager player)
    {
        if (_currentUses <= 0) return;

        LoadRecipes();
        GameManager.Instance.Pause(false);
        CraftingUI.Instance.ShowCraftingMenu(this, player);
    }

    public bool CanCraft(Recipe recipe, Inventory inventory)
    {
        if (_currentUses <= 0) return false;
        return inventory.CanAffordRecipe(recipe);
    }

    public void Craft(Recipe recipe, PlayerManager player)
    {
        if (!CanCraft(recipe, player.inventory)) return;

        foreach (var req in recipe.requiredItems)
        {
            player.inventory.RemoveItems(req.itemData, req.requiredCount);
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

        _audioSource?.PlayOneShot(_craftSound);

        _currentUses--;

        if (_currentUses <= 0)
        {
            OnBroken();
        }
    }

    private void OnBroken()
    {
        if (_spriteRenderer != null && _brokenSprite != null)
            _spriteRenderer.sprite = _brokenSprite;

        if (_breakSound != null)
            _audioSource.PlayOneShot(_breakSound);
    }

    public int GetUses()
    {
        return _currentUses;
    }
}