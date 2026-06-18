using UnityEngine;

public class WallRemover : MonoBehaviour
{
    public string TargetTag = "Wall";

    private void OnTriggerEnter2D(Collider2D collision)
    {
        TryRemoveWall(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        TryRemoveWall(collision);
    }

    private void TryRemoveWall(Collider2D collision)
    {
        if (collision != null && collision.gameObject != null && collision.CompareTag(TargetTag))
        {
            collision.gameObject.isStatic = false;
            Destroy(collision.gameObject);
        }
    }
}