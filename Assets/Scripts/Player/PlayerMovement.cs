using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    Rigidbody2D _body;

    float _horizontal;
    float _vertical;
    float _moveLimiter = Mathf.Sqrt(2) / 2;

    [SerializeField]
    float _runSpeed = 20.0f;

    void Start()
    {
        _body = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        _horizontal = Input.GetAxisRaw("Horizontal");
        _vertical = Input.GetAxisRaw("Vertical");
    }

    void FixedUpdate()
    {
        if (_horizontal != 0 && _vertical != 0)
        {
            _horizontal *= _moveLimiter;
            _vertical *= _moveLimiter;
        }

        _body.linearVelocity = new Vector2(_horizontal * _runSpeed * Time.deltaTime, _vertical * _runSpeed * Time.deltaTime);
    }
}
