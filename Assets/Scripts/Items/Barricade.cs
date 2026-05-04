using UnityEngine;

public class Barricade : MonoBehaviour, IInteractable, IDamageable
{
    [SerializeField] float _health = 100f;

    [Header("Audio")]
    [SerializeField] AudioSource _audioSource;
    [SerializeField] AudioClip _breakSound;
    public string InteractionText => "Сломать баррикаду [F]";

    public bool CanInteract(PlayerManager player)
    {
        return true;
    }

    public void Interact(PlayerManager player)
    {
        TakeDamage(_health);
    }

    public void TakeDamage(float amount)
    {
        _health -= amount;
        _audioSource?.PlayOneShot(_breakSound);
        if (_health <= 0)
        {
            Destroy(gameObject);
        }
    }
}
