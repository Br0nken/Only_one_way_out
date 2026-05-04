using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    [SerializeField] Image _healthUI;
    [SerializeField] Image _batteryUI;
    [SerializeField] Image _fireUI;
    [SerializeField] GameObject _flashlightUI;
    [SerializeField] GameObject _torchUI;
    PlayerManager _playerManager;

    [SerializeField] GameObject _bars;

    bool torchUsed;

    float fireTime;
    float remainingTime;

    private void Start()
    {
        _playerManager = GetComponent<PlayerManager>();
        UpdateUIHealth();
    }

    void Update()
    {
        if (torchUsed)
        {
            remainingTime -= Time.deltaTime;
            _fireUI.fillAmount = remainingTime / fireTime;

            if (remainingTime <= 0)
            {
                torchUsed = false;
                _playerManager.flashlight.UseTorch(false);
                _flashlightUI.SetActive(true);
                _torchUI.SetActive(false);
            }
        }
    }

    public void UpdateUIBattery()
    {
        _batteryUI.fillAmount = _playerManager.flashlight.CurrentBattery / _playerManager.flashlight.MaxBattery;
    }

    public void UpdateUIHealth()
    {
        _healthUI.fillAmount = _playerManager.playerHealth.PlayerHealthPoints / _playerManager.playerHealth.MaxHealthPoints;
    }

    public void UpdateUIFire(float time, float curBatt)
    {
        _flashlightUI.SetActive(false);
        _torchUI.SetActive(true);
        torchUsed = true;
        fireTime = time;
        remainingTime = time;
    }

    public void HideUIBars()
    {
        _bars.SetActive(false);
        _playerManager.playerInteractor.IsInteractingNow = true;
        Time.timeScale = 0f;
    }

    public void ShowUIBars()
    {
        _bars.SetActive(true);
        _playerManager.playerInteractor.IsInteractingNow = false;
        Time.timeScale = 1f;
    }
}
