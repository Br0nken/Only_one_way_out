using UnityEngine;

public class Torch : PickableObject, IUseable
{
    [SerializeField] float _timeAmount = 60f;

    [Header("Звуки")]
    [SerializeField] AudioClip _fireSound;

    public void Use(PlayerManager player)
    {
        player.playerUI.UpdateUIFire(_timeAmount, player.flashlight.CurrentBattery);
        player.flashlight.UseTorch(true);
        AudioSource _audioSourse = player.audioSource;
        _audioSourse.clip = _fireSound;
        _audioSourse.Play();
        Destroy(gameObject);
    }
}
