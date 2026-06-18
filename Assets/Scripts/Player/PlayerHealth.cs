using UnityEngine;
using System.Collections;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    float _playerHealthPoints = 100f;
    public float PlayerHealthPoints => _playerHealthPoints;

    [SerializeField] float _maxHealthPoints;

    [Header("Audio")]
    [SerializeField] AudioSource _audioSource;
    [SerializeField] AudioClip _damageSound;

    float _damageMultiplier = 1f;

    public float MaxHealthPoints => _maxHealthPoints;

    PlayerManager _playerManager;

    private void Start()
    {
        _playerManager = GetComponent<PlayerManager>();
    }

    public void Heal(float amount)
    {
        _playerHealthPoints = Mathf.Min(_maxHealthPoints, _playerHealthPoints + amount);
        _playerManager.playerUI.UpdateUIHealth();
    }

    public void TakeDamage(float amount)
    {
        _playerHealthPoints = Mathf.Max(0, _playerHealthPoints - amount*_damageMultiplier);
        _audioSource?.PlayOneShot(_damageSound);
        _playerManager.playerUI.UpdateUIHealth();
        if (_playerHealthPoints <= 0)
        {
            GameManager.Instance.PlayerDied();
        }
    }

    public IEnumerator DamageMultiplierRoutine(float multi, float time)
    {
        _damageMultiplier = multi;
        yield return new WaitForSeconds(time);
        _damageMultiplier = 1f;
    }
}
