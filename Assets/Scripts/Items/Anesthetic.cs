using UnityEngine;

public class Anesthetic : PickableObject, IUseable
{
    [SerializeField] float _healAmount = 10f;
    [SerializeField] float _damageDecrease = 0.5f;
    [SerializeField] float _timer;

    [Header("Звуки")]
    [SerializeField] AudioClip _healSound;

    public void Use(PlayerManager player)
    {
        player.playerHealth.Heal(_healAmount);
        player.StartCoroutine(player.playerHealth.DamageMultiplierRoutine(_damageDecrease, _timer));
        AudioSource _audioSourse = player.audioSource;
        _audioSourse.clip = _healSound;
        _audioSourse.Play();
        Destroy(gameObject);
    }
}