using UnityEngine;

public class WallRemover : MonoBehaviour
{
    public string TargetTag = "Wall";
    
    public void OnTriggerEnter2D(Collider2D collision)
    {        
        if (collision.CompareTag(TargetTag))
        {
            collision.gameObject.isStatic = false;
            Destroy(collision.gameObject);
            Destroy(gameObject, 15f);
        }
    }
}