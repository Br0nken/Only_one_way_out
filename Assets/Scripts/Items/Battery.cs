using UnityEngine;

public class Battery : PickableObject, IUseable
{
    [SerializeField] float _chargeAmount = 30f;

    [Header("Звуки")]
    [SerializeField] AudioClip _batterySound;

    public void Use(PlayerManager player)
    {
        player.flashlight.Recharge(_chargeAmount);
        player.playerUI.UpdateUIBattery();
        AudioSource _audioSourse = player.audioSource;
        _audioSourse.clip = _batterySound;
        _audioSourse.Play();
        Destroy(gameObject);
    }
}