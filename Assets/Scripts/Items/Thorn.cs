using UnityEngine;

public class Thorn : PickableObject, IUseable
{
    [SerializeField] float _throwForce = 10f;
    [SerializeField] float _damage = 15f;
    [SerializeField] float _stunDuration = 3f;
    [SerializeField] GameObject _thornProjectilePrefab;

    [Header("Звуки")]
    [SerializeField] AudioClip _throwSound;

    public void Use(PlayerManager player)
    {
        Vector2 direction = (Camera.main.ScreenToWorldPoint(Input.mousePosition) -
                           player.transform.position).normalized;

        var projectile = Instantiate(_thornProjectilePrefab,
                                   player.transform.position,
                                   Quaternion.identity);

        Rigidbody2D rb = projectile.GetComponent<Rigidbody2D>();
        rb.linearVelocity = direction * _throwForce;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        projectile.transform.rotation = Quaternion.Euler(0, 0, angle);

        var thornProjectile = projectile.GetComponent<ThornProjectile>();

        AudioSource _audioSourse = player.audioSource;
        _audioSourse.clip = _throwSound;
        _audioSourse.Play();

        Destroy(gameObject);
    }
}