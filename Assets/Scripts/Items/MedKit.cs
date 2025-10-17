using UnityEngine;

public class MedKit : PickableObject, IUseable
{
    [SerializeField] float _healAmount = 20f;

    [Header("Звуки")]
    [SerializeField] AudioClip _healSound;

    public void Use(PlayerManager player)
    {
        player.playerHealth.Heal(_healAmount);
        AudioSource _audioSourse = player.audioSource;
        _audioSourse.clip = _healSound;
        _audioSourse.Play();
        Destroy(gameObject);
    }
}