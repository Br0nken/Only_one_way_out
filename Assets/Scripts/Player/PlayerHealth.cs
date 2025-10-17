using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    float _playerHealthPoints = 10f;
    public float PlayerHealthPoints => _playerHealthPoints;

    public void Heal(float amount)
    {
        _playerHealthPoints = Mathf.Min(100, _playerHealthPoints + amount);
    }

    public void TakeDamage(float amount)
    {
        _playerHealthPoints = Mathf.Max(0, _playerHealthPoints - amount);
    }
}
