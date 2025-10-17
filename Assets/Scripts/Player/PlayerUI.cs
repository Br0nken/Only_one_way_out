using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    [SerializeField] Image _healthUI;
    [SerializeField] Image _batteryUI;

    private void Update()
    {
        _healthUI.fillAmount = PlayerManager.Instance.playerHealth.PlayerHealthPoints / 100;
        _batteryUI.fillAmount = PlayerManager.Instance.Flashlight.CurrentBattery / 100;
    }
}
