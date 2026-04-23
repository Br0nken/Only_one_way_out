using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    [SerializeField] Image _healthUI;
    [SerializeField] Image _batteryUI;
    PlayerManager _playerManager;

    private void Start()
    {
        _playerManager = GetComponent<PlayerManager>();
        UpdateUIHealth();
    }

    public void UpdateUIBattery()
    {
        _batteryUI.fillAmount = _playerManager.flashlight.CurrentBattery / _playerManager.flashlight.MaxBattery;
    }

    public void UpdateUIHealth()
    {
        _healthUI.fillAmount = _playerManager.playerHealth.PlayerHealthPoints / _playerManager.playerHealth.MaxHealthPoints;
    }
}
