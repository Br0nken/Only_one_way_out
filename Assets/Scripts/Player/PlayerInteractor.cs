using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] float _interactDistance = 1.5f;
    int _currentSlot = 0;
    public int CurrentSlot => _currentSlot;

    [SerializeField] AudioClip _pickUp;


    private void Update()
    {
        HandlePickUp();
        Handle_inventoryInput();
        HandleInteraction();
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
                useable.Use(PlayerManager.Instance);
            }
            else
            {
                interactable.Interact(PlayerManager.Instance);
            }
        }
        else if (interactable != null)
        {
            interactable.Interact(PlayerManager.Instance);
        }
        else if (useable != null)
        {
            useable.Use(PlayerManager.Instance);
        }
    }

    private void HandlePickUp()
    {
        if (!Input.GetKeyDown(KeyCode.E)) return;

        var pickable = FindClosestInteractable<IPickable>();
        if (pickable != null)
        {
            if (PlayerManager.Instance.Inventory.TryAdd(pickable, _currentSlot))
            {
                pickable.OnPickup(PlayerManager.Instance);
                AudioSource _audioSourse = PlayerManager.Instance.audioSource;
                _audioSourse.clip = _pickUp;
                _audioSourse.Play();
            }
        }
    }

    private void Handle_inventoryInput()
    {
        for (int i = 0; i < 5; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                _currentSlot = i;
            }
        }

        if (Input.GetKeyDown(KeyCode.T))
        {
            if (_currentSlot < PlayerManager.Instance.Inventory.Slots.Count)
            {
                PlayerManager.Instance.Inventory.UseItem(_currentSlot);
            }
        }

        if (Input.GetKeyDown(KeyCode.G))
        {
            if (_currentSlot < PlayerManager.Instance.Inventory.Slots.Count)
            {
                PlayerManager.Instance.Inventory.Remove(_currentSlot);
            }
        }
    }
}