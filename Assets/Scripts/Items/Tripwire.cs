using System.Collections;
using UnityEngine;

public class Tripwire : MonoBehaviour
{
    [SerializeField] float _stunDuration = 0.5f;
    [SerializeField] float _deafDuration = 5f;
    [SerializeField] float _slowDuration = 3f;
    [SerializeField] float _slowAmount = 0.5f; // 0.5 = половина скорости

    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _triggerSound;

    private bool _triggered = false;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (_triggered) return;
        if (collision.isTrigger) return;

        if (collision.CompareTag("Monster"))
        {
            Trigger();

            IStunnable stunnable = collision.GetComponent<IStunnable>();
            if (stunnable != null)
            {
                stunnable.Stun(_stunDuration);
            }

            MonsterAI monsterAI = collision.GetComponent<MonsterAI>();
            if (monsterAI != null)
            {
                monsterAI.SetDeaf(_deafDuration);
                monsterAI.ApplySlow(_slowDuration, _slowAmount);
            }
        }
        else if (collision.CompareTag("Player"))
        {
            Trigger();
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