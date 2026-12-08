using System.Collections;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    Rigidbody2D _body;
    [SerializeField] Animator _animator;

    float _horizontal;
    float _vertical;

    [SerializeField] float _runSpeed = 20.0f;

    bool facingRight = true;

    [SerializeField] GameObject body;

    Vector3 _baseScale;

    public Vector2 LastMoveDirection { get; private set; }
    public bool IsMoving { get; private set; }

    void Start()
    {
        _body = GetComponent<Rigidbody2D>();
        _baseScale = body.transform.localScale;
    }

    void Update()
    {
        if (LevelGeneratorCoordinator.IsLevelLoading) { _horizontal = 0f; _vertical = 0f; return; }

        _horizontal = Input.GetAxisRaw("Horizontal");
        _vertical = Input.GetAxisRaw("Vertical");

        Vector2 input = new Vector2(_horizontal, _vertical);

        IsMoving = input != Vector2.zero;

        _animator.SetBool("IsRunning", IsMoving);

        if (IsMoving)
        {
            LastMoveDirection = input.normalized;
        }
    }

    void FixedUpdate()
    {
        Vector2 dir = new Vector2(_horizontal, _vertical).normalized;

        if (!facingRight && _horizontal > 0)
            Flip();
        else if (facingRight && _horizontal < 0)
            Flip();

        _body.linearVelocity = dir * _runSpeed;
    }

    void Flip()
    {
        facingRight = !facingRight;

        float direction = facingRight ? 1f : -1f;

        body.transform.localScale = new Vector3(
            _baseScale.x * direction,
            _baseScale.y,
            _baseScale.z
        );
    }

    public IEnumerator SpeedMultiplierRoutine(float multi, float time)
    {
        float speed = _runSpeed;
        _runSpeed *= multi;
        yield return new WaitForSeconds(time);
        _runSpeed = speed;
    }
}