using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.Rendering.Universal;

public class Flashlight : MonoBehaviour
{
    [Header("Настройки")]
    [SerializeField] float _maxBattery = 100f;
    [SerializeField] float _drainSpeed = 1f;

    [Header("Референсы")]
    [SerializeField] Light2D _flashLight;

    [Header("Ссылки")]
    [SerializeField] float _currentBattery;
    bool _isOn = true;

    [Header("Звуки")]
    AudioSource _audioSource;
    [SerializeField] AudioClip _switchOn;
    [SerializeField] AudioClip _switchOff;

    public float CurrentBattery => _currentBattery;
    public float MaxBattery => _maxBattery;

    PlayerManager _playerManager;

    [SerializeField] GameObject torch;

    bool torchActive;

    [SerializeField] GameObject hand;
    [SerializeField] GameObject body;

    private void Start()
    {
        _currentBattery = _maxBattery;
        _playerManager = GetComponentInParent<PlayerManager>();
        _audioSource = GetComponent<AudioSource>();
    }

    private void Update()
    {
        if (_playerManager.playerInteractor.IsInteractingNow) return;
        RotateTowardsMouse();

        if (_isOn)
        {
            _currentBattery -= _drainSpeed * Time.deltaTime;
            _playerManager.playerUI.UpdateUIBattery();

            if (_currentBattery <= 0)
            {
                _currentBattery = 0;
                Toggle(false);
            }
        }

        if (Input.GetMouseButtonDown(1) && _currentBattery > 0 && !torchActive)
        {
            Toggle(!_isOn);
        }
    }

    public void UseTorch(bool isActive)
    {
        if (isActive && _flashLight.enabled == true)
        {
            Toggle(!isActive);
        }
        body.SetActive(!isActive);
        hand.SetActive(!isActive);
        torch.SetActive(isActive);
        torchActive = isActive;
        if (!isActive)
        {
            _playerManager.playerUI.UpdateUIBattery();
        }
    }

    void RotateTowardsMouse()
    {
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 direction = (mousePos - transform.position).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    public void Toggle(bool state)
    {
        _isOn = state;
        _flashLight.enabled = state;
        if (state)
        {
            _audioSource.clip = _switchOn;
            _audioSource.Play();
        }
        else
        {
            _audioSource.clip = _switchOff;
            _audioSource.Play();
        }
    }

    public void Recharge(float rechargePerBattery)
    {
        _currentBattery = Mathf.Min(_maxBattery, _currentBattery + rechargePerBattery);
        _playerManager.playerUI.UpdateUIBattery();
    }
}
