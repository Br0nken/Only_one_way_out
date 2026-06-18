using UnityEngine;

public class MedStation : MonoBehaviour, IInteractable
{
    [SerializeField] private float _healAmount = 100f;

    [Header("Audio")]
    [SerializeField] AudioSource _audioSource;
    [SerializeField] AudioClip _healSound;

    bool alreadyUsed;

    public string InteractionText =>
        !alreadyUsed ? "Восстановить здоровье[F]" : "";

    public bool CanInteract(PlayerManager player)
    {
        return !alreadyUsed;
    }

    public void Interact(PlayerManager player)
    {
        if (alreadyUsed) return;
        player.playerHealth.Heal(_healAmount);
        _audioSource?.PlayOneShot(_healSound);
        alreadyUsed = true;
    }
}