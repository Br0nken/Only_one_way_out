using UnityEngine;

public class PlacedObject : PickableObject, IUseable
{
    [SerializeField] private GameObject placedPrefab;
    [SerializeField] private float placeDistance = 1f;

    [Header("Звуки")]
    [SerializeField] AudioClip _placeSound;

    public void Use(PlayerManager player)
    {
        // Получаем позицию мыши в мире
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0f;

        // Направление от игрока к мыши
        Vector2 dir = (mouseWorldPos - player.transform.position).normalized;

        // Если мышь слишком близко — используем последнее направление движения
        if (dir.magnitude < 0.1f)
        {
            dir = player.playerMovement.LastMoveDirection;
            if (dir == Vector2.zero)
                dir = Vector2.down;
        }

        // Округляем до 4 направлений
        Vector2 snappedDir = SnapTo4(dir);

        Vector3 spawnPos = player.transform.position + (Vector3)(snappedDir * placeDistance);
        float angle = GetRotation(snappedDir);

        Instantiate(placedPrefab, spawnPos, Quaternion.Euler(0, 0, angle));

        AudioSource audioSource = player.audioSource;
        audioSource.clip = _placeSound;
        audioSource.Play();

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