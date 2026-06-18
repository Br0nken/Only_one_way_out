using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Trap : MonoBehaviour
{
    [SerializeField] float _stunDuration;
    [SerializeField] float _damage;
    [SerializeField] float _timer;

    [Header("Audio")]
    [SerializeField] AudioSource _audioSource;
    [SerializeField] AudioClip _stepSound;

    private void Start()
    {
        StartCoroutine(LifeRoutine());
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Игнорируем если коллайдер триггерный (тело)
        if (collision.isTrigger)
            return;

        if (collision.CompareTag("Monster"))
        {
            _audioSource?.PlayOneShot(_stepSound);
            IStunnable stunnable = collision.GetComponent<IStunnable>();
            if (stunnable != null)
            {
                stunnable.Stun(_stunDuration);
            }
        }

        if (collision.CompareTag("Player"))
        {
            PlayerManager player = collision.gameObject.GetComponent<PlayerManager>();
            if (player != null)
            {
                player.playerHealth.TakeDamage(_damage);
                _audioSource?.PlayOneShot(_stepSound);
            }
        }
    }

    public IEnumerator LifeRoutine()
    {
        yield return new WaitForSeconds(_timer);
        Destroy(gameObject);
    }
}