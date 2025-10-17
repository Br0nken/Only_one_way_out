using UnityEngine;

public class ThornProjectile : MonoBehaviour
{
    [SerializeField] float _damage = 15f;
    [SerializeField] float _stunDuration = 3f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerManager player = other.GetComponent<PlayerManager>();
        if (player != null)
        {
            player.playerHealth.TakeDamage(_damage);
            Destroy(gameObject);
            return;
        }

        if (other.CompareTag("Wall"))
        {
            Destroy(gameObject);
        }
    }
}