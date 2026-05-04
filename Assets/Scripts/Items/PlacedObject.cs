using UnityEngine;

public class PlacedObject : PickableObject, IUseable
{
    [SerializeField] private GameObject placedPrefab;
    [SerializeField] private float placeDistance = 1f;

    [Header("Звуки")]
    [SerializeField] AudioClip _placeSound;

    public void Use(PlayerManager player)
    {
        var movement = player.playerMovement;

        Vector2 dir = movement.LastMoveDirection;

        if (dir == Vector2.zero)
            dir = Vector2.down;

        Vector2 snappedDir = SnapTo4(dir);

        Vector2 finalDir;

        if (movement.IsMoving)
        {
            finalDir = -snappedDir;
        }
        else
        {
            finalDir = snappedDir;
        }

        Vector3 spawnPos = player.transform.position + (Vector3)(finalDir * placeDistance);

        float angle = GetRotation(finalDir);

        Instantiate(placedPrefab, spawnPos, Quaternion.Euler(0, 0, angle));

        AudioSource _audioSourse = player.audioSource;
        _audioSourse.clip = _placeSound;
        _audioSourse.Play();

        Destroy(gameObject);
    }

    private Vector2 SnapTo4(Vector2 dir)
    {
        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
            return dir.x > 0 ? Vector2.right : Vector2.left;
        else
            return dir.y > 0 ? Vector2.up : Vector2.down;
    }

    private float GetRotation(Vector2 dir)
    {
        if (dir == Vector2.up) return 0f;
        if (dir == Vector2.right) return -90f;
        if (dir == Vector2.down) return 180f;
        if (dir == Vector2.left) return 90f;

        return 0f;
    }
}