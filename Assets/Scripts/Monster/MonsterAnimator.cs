using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MonsterAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private Transform spriteTransform;

    private Rigidbody2D rb;
    private Vector3 baseScale;
    private bool facingRight = true; // false = смотрит налево

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (spriteTransform == null && animator != null)
            spriteTransform = animator.transform;

        if (spriteTransform != null)
            baseScale = spriteTransform.localScale;

        // ”беждаемс€, что смотрит налево
        if (spriteTransform != null && baseScale.x > 0)
        {
            spriteTransform.localScale = new Vector3(-baseScale.x, baseScale.y, baseScale.z);
            baseScale = spriteTransform.localScale;
        }
    }

    void Update()
    {
        if (animator == null) return;

        float currentSpeed = rb.linearVelocity.magnitude;
        bool isMoving = currentSpeed > 0.1f;

        animator.SetBool("IsMoving", isMoving);

        if (!isMoving) return;

        //  ак у игрока: если скорость по X > порога
        float horizontal = rb.linearVelocity.x;

        if (facingRight && horizontal > 0)
            Flip();
        else if (!facingRight && horizontal < 0)
            Flip();
    }

    void Flip()
    {
        facingRight = !facingRight;

        if (spriteTransform != null)
        {
            float direction = facingRight ? 1f : -1f;
            spriteTransform.localScale = new Vector3(
                Mathf.Abs(baseScale.x) * direction,
                baseScale.y,
                baseScale.z
            );
        }
    }
}