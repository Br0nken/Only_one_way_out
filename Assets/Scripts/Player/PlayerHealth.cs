using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    float _playerHealthPoints = 10f;
    public float PlayerHealthPoints => _playerHealthPoints;

    [SerializeField] float _maxHealthPoints;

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
        _playerHealthPoints = Mathf.Max(0, _playerHealthPoints - amount);
        _playerManager.playerUI.UpdateUIHealth();
    }
}
