using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] float _interactDistance = 1.5f;
    int _currentSlot = 0;
    public int CurrentSlot => _currentSlot;

    [SerializeField] AudioClip _pickUp;

    PlayerManager _playerManager;

    public bool IsInteractingNow = false;

    private void Start()
    {
        _playerManager = GetComponent<PlayerManager>();
    }

    private void UpdateInteractionHint()
    {
        var interactable = FindClosestInteractable<IInteractable>();
        var useable = FindClosestInteractable<IUseable>();
        var pickable = FindClosestInteractable<IPickable>();

        string hint = "";

        bool hasSomething = false;

        if (pickable != null)
        {
            hasSomething = true;
            hint += "подобрать [E]\n";
        }

        if (useable != null)
        {
            hasSomething = true;
            hint += "использовать [F]\n";
        }

        if (interactable != null)
        {
            if (interactable is QuotaPit pit)
            {
                if (!pit.CanInteract(_playerManager))
                {
                    InteractionHintUI.Instance.Hide();
                    return;
                }

                hasSomething = true;
                hint += interactable.InteractionText;
            }
            else
            {
                hasSomething = true;
                hint += interactable.InteractionText;
            }
        }

        if (hasSomething)
            InteractionHintUI.Instance.Show(hint);
        else
            InteractionHintUI.Instance.Hide();
    }
    private void Update()
    {
        if (IsInteractingNow) return;
        HandlePickUp();
        HandleInventoryInput();
        HandleInteraction();
        UpdateInteractionHint();
    }

    private T FindClosestInteractable<T>() where T : class
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, _interactDistance);
        if (hits.Length == 0) return null;

        T closestInteractable = null;
        float closestDistance = float.MaxValue;

        foreach (var collider in hits)
        {
            if (!collider.TryGetComponent<T>(out var interactable)) continue;

            float distance = Vector2.Distance(transform.position, collider.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestInteractable = interactable;
            }
        }

        return closestInteractable;
    }

    private void HandleInteraction()
    {
        if (!Input.GetKeyDown(KeyCode.F)) return;

        var interactable = FindClosestInteractable<IInteractable>();
        var useable = FindClosestInteractable<IUseable>();

        if (interactable != null && useable != null)
        {
            float interactableDist = Vector2.Distance(transform.position,
                (interactable as MonoBehaviour).transform.position);
            float useableDist = Vector2.Distance(transform.position,
                (useable as MonoBehaviour).transform.position);

            if (useableDist < interactableDist * 0.7f)
            {
                useable.Use(_playerManager);
            }
            else
            {
                interactable.Interact(_playerManager);
            }
        }
        else if (interactable != null)
        {
            interactable.Interact(_playerManager);
        }
        else if (useable != null)
        {
            useable.Use(_playerManager);
        }
    }

    private void HandlePickUp()
    {
        if (!Input.GetKeyDown(KeyCode.E)) return;

        var pickable = FindClosestInteractable<IPickable>();
        if (pickable != null)
        {
            if (_playerManager.inventory.TryAdd(pickable, _currentSlot))
            {
                pickable.OnPickup(_playerManager);
                AudioSource _audioSourse = _playerManager.audioSource;
                _audioSourse.clip = _pickUp;
                _audioSourse.Play();
            }
        }
    }

    private void HandleInventoryInput()
    {
        for (int i = 0; i < 5; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                _currentSlot = i;
                _playerManager.inventoryUI.UpdateUI();
            }
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (_currentSlot < _playerManager.inventory.Slots.Count)
            {
                _playerManager.inventory.UseItem(_currentSlot);
            }
        }

        if (Input.GetKeyDown(KeyCode.G))
        {
            if (_currentSlot < _playerManager.inventory.Slots.Count)
            {
                _playerManager.inventory.Remove(_currentSlot);
            }
        }
    }
}