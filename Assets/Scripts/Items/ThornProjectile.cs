using UnityEngine;

public class ThornProjectile : MonoBehaviour
{
    [SerializeField] float _stunDuration = 1f;

    [Header("Audio")]
    [SerializeField] AudioSource _audioSource;
    [SerializeField] AudioClip _thornSound;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Wall"))
        {
            Destroy(gameObject);
        }
        
        if (collision.CompareTag("Monster"))
        {
            _audioSource?.PlayOneShot(_thornSound);
            gameObject.GetComponent<SpriteRenderer>().enabled = false;
            IStunnable stunnable = collision.GetComponent<IStunnable>();
            if (stunnable != null)
            {
                stunnable.Stun(_stunDuration);
            }
            BoxCollider2D collider2D = gameObject.GetComponent<BoxCollider2D>();
            collider2D.enabled = false;
            Destroy(gameObject, 2f);
        }
    }
}