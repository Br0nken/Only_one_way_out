using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance;

    public Flashlight Flashlight;
    public Inventory Inventory;
    public Transform dropPosition;
    public PlayerInteractor playerInteractor;
    public PlayerHealth playerHealth;
    public AudioSource audioSource;

    private void Awake()
    {
        Instance = this;
        Flashlight = GetComponentInChildren<Flashlight>();
        Inventory = GetComponent<Inventory>();
        playerInteractor = GetComponent<PlayerInteractor>();
        dropPosition = this.transform;
        playerHealth = GetComponent<PlayerHealth>();
        audioSource = GetComponent<AudioSource>();
    }
}