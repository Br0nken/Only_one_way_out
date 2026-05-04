using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public Flashlight flashlight;
    public Inventory inventory;
    public Transform dropPosition;
    public PlayerInteractor playerInteractor;
    public PlayerHealth playerHealth;
    public AudioSource audioSource;
    public PlayerUI playerUI;
    public InventoryUI inventoryUI;
    public PlayerMovement playerMovement;

    private void Awake()
    {
        flashlight = GetComponentInChildren<Flashlight>();
        inventoryUI = GetComponentInChildren<InventoryUI>();
        inventory = GetComponent<Inventory>();
        playerInteractor = GetComponent<PlayerInteractor>();
        dropPosition = transform;
        playerHealth = GetComponent<PlayerHealth>();
        audioSource = GetComponent<AudioSource>();
        playerUI = GetComponent<PlayerUI>();
        playerMovement = GetComponent<PlayerMovement>();
    }
}