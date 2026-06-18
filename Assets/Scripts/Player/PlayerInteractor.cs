using UnityEngine;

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

    private bool IsBlocked()
    {
        return IsInteractingNow || GameManager.Instance.InputLocked;
    }

    private void Update()
    {
        if (IsBlocked()) return;

        HandlePickUp();
        HandleInventoryInput();
        HandleInteraction();
        UpdateInteractionHint();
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

        if (interactable != null)
        {
            hasSomething = true;
            hint += interactable.InteractionText;
        }
        else if (useable != null)
        {
            hasSomething = true;
            hint += "использовать [F]\n";
        }

        if (hasSomething)
            InteractionHintUI.Instance.Show(hint);
        else
            InteractionHintUI.Instance.Hide();
    }

    private T FindClosestInteractable<T>() where T : class
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, _interactDistance);
        if (hits.Length == 0) return null;

        T closest = null;
        float closestDist = float.MaxValue;

        foreach (var c in hits)
        {
            if (!c.TryGetComponent<T>(out var obj)) continue;

            float dist = Vector2.Distance(transform.position, c.transform.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = obj;
            }
        }

        return closest;
    }

    private void HandleInteraction()
    {
        if (!Input.GetKeyDown(KeyCode.F)) return;

        var interactable = FindClosestInteractable<IInteractable>();
        var useable = FindClosestInteractable<IUseable>();

        if (interactable != null)
            interactable.Interact(_playerManager);
        else if (useable != null)
            useable.Use(_playerManager);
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

                AudioSource a = _playerManager.audioSource;
                a.clip = _pickUp;
                a.Play();
            }
        }
    }

    private void HandleInventoryInput()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll > 0f)
        {
            _currentSlot = (_currentSlot + 1) % _playerManager.inventory.MaxSlots;
            _playerManager.inventoryUI.UpdateUI();
        }
        else if (scroll < 0f)
        {
            _currentSlot--;
            if (_currentSlot < 0) _currentSlot = _playerManager.inventory.MaxSlots - 1;
            _playerManager.inventoryUI.UpdateUI();
        }

        for (int i = 0; i < 7; i++)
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
                _playerManager.inventory.UseItem(_currentSlot);
        }

        if (Input.GetKeyDown(KeyCode.G))
        {
            if (_currentSlot < _playerManager.inventory.Slots.Count)
                _playerManager.inventory.Remove(_currentSlot);
        }
    }
}