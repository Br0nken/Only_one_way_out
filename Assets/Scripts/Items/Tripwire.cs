using System.Collections;
using UnityEngine;

public class Tripwire : MonoBehaviour
{
    [SerializeField] float _stunDuration;
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _triggerSound;

    private bool _triggered = false;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (_triggered) return;

        if (collision.CompareTag("Monster"))
        {
            Trigger();
            IStunnable stunnable = collision.GetComponent<IStunnable>();
            if (stunnable != null)
            {
                stunnable.Stun(_stunDuration);
            }
        }
        else
        {
            if (collision.CompareTag("Player"))
            {
                Trigger();
            }
        }
    }

    private void Trigger()
    {
        _triggered = true;

        if (_audioSource != null && _triggerSound != null)
        {
            _audioSource.PlayOneShot(_triggerSound);
        }

        gameObject.GetComponent<SpriteRenderer>().enabled = false;

        Destroy(gameObject, 2f);
    }
}