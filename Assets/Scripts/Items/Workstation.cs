using System.Collections;
using UnityEngine;

public class Workstation : MonoBehaviour, IInteractable
{
    public Recipe[] availableRecipes;
    [SerializeField] protected WorkstationType workstationType;
    [SerializeField] int _maxUses = 3;
    [SerializeField] int _currentUses;

    [Header("Звуки")]
    [SerializeField] AudioSource _audioSource;
    [SerializeField] AudioClip _craftSound;
    [SerializeField] AudioClip _breakSound;

    public string InteractionText => _currentUses > 0 ? "Крафтить [E]" : "Сломан";

    void Start()
    {
        _currentUses = _maxUses;
        _audioSource = GetComponent<AudioSource>();
    }

    public bool CanInteract(PlayerManager player) => _currentUses > 0;

    public void Interact(PlayerManager player)
    {
        CraftingUI.Instance.ShowCraftingMenu(this, player.Inventory);
    }

    public bool CanCraft(Recipe recipe, Inventory inventory)
    {
        foreach (var requiredItem in recipe.requiredItems)
        {
            if (!inventory.HasItems(requiredItem.itemData, requiredItem.requiredCount))
                return false;
        }
        if(_currentUses == 0)
        {
            return false;
        }
        return true;
    }

    public void Craft(Recipe recipe, Inventory inventory)
    {
        if (!CanCraft(recipe, inventory)) return;

        foreach (var requiredItem in recipe.requiredItems)
        {
            inventory.RemoveItems(requiredItem.itemData, requiredItem.requiredCount);
        }

        for (int i = 0; i < recipe.resultCount; i++)
        {
            Vector3 spawnPos = PlayerManager.Instance.transform.position;
            var result = Instantiate(recipe.resultPrefab, spawnPos, Quaternion.identity);

            var pickable = result.GetComponent<IPickable>();
            if (pickable != null)
            {
                if (inventory.TryAdd(pickable, PlayerManager.Instance.playerInteractor.CurrentSlot))
                {
                    pickable.OnPickup(PlayerManager.Instance);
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