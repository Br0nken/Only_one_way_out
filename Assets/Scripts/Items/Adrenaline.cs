using UnityEngine;

public class Adrenaline : PickableObject, IUseable
{
    [SerializeField] float _damageIncrease = 2f;
    [SerializeField] float _speedIncrease = 2.5f;
    [SerializeField] float _timer;

    [Header("Звуки")]
    [SerializeField] AudioClip _useSound;

    public void Use(PlayerManager player)
    {
        player.playerHealth.DamageMultiplierRoutine(_damageIncrease, _timer);
        player.StartCoroutine(player.playerMovement.SpeedMultiplierRoutine(_speedIncrease, _timer));
        AudioSource _audioSourse = player.audioSource;
        _audioSourse.clip = _useSound;
        _audioSourse.Play();
        Destroy(gameObject);
    }
}