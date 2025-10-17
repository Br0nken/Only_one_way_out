using UnityEngine;

public class Trap : PickableObject
{
    [SerializeField] float _damage = 20f;

    private void OnTriggerEnter2D(Collider2D other)
    {
    }
}