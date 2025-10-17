using UnityEngine;

public class Battery : PickableObject, IUseable
{
    [SerializeField] float _chargeAmount = 30f;

    [Header("Звуки")]
    [SerializeField] AudioClip _batterySound;

    public void Use(PlayerManager player)
    {
        player.Flashlight.Recharge(_chargeAmount);
        AudioSource _audioSourse = player.audioSource;
        _audioSourse.clip = _batterySound;
        _audioSourse.Play();
        Destroy(gameObject);
    }
}