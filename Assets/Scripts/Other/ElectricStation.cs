using UnityEngine;

public class ElectricStation : MonoBehaviour, IInteractable
{
    [SerializeField] private float _rechargeAmount = 100f;

    [Header("Audio")]
    [SerializeField] AudioSource _audioSource;
    [SerializeField] AudioClip _rechargeSound;

    bool alreadyUsed;

    public string InteractionText =>
        !alreadyUsed ? "Зарядить фонарик [F]" : "";

    public bool CanInteract(PlayerManager player)
    {
        return !alreadyUsed;
    }

    public void Interact(PlayerManager player)
    {
        if (alreadyUsed) return;
        player.flashlight.Recharge(_rechargeAmount);
        _audioSource?.PlayOneShot(_rechargeSound);
        alreadyUsed = true;
    }
}
