// EndScreenUI.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EndScreenUI : MonoBehaviour
{
    [SerializeField] TMP_Text titleText;
    [SerializeField] Button primaryButton;
    [SerializeField] Button secondaryButton;

    public void Setup(bool success, bool isTutorial = false)
    {
        if (success)
        {
            if (isTutorial)
            {
                titleText.text = "Œ¡”◊≈Õ»≈ œ–Œ…ƒ≈ÕŒ";
                primaryButton.GetComponentInChildren<TMP_Text>().text = "»„‡Ú¸";
                primaryButton.onClick.RemoveAllListeners();
                primaryButton.onClick.AddListener(() =>
                {
                    GameManager.Instance.StartNewGame();
                });
            }
            else
            {
                titleText.text = " ¬Œ“¿ ¬€œŒÀÕ≈Õ¿";
                primaryButton.GetComponentInChildren<TMP_Text>().text = "œÓ‰ÓÎÊËÚ¸";
                primaryButton.onClick.RemoveAllListeners();
                primaryButton.onClick.AddListener(() =>
                {
                    GameManager.Instance.Restart();
                });
            }
        }
        else
        {
            if (isTutorial)
            {
                titleText.text = "¬€ œŒ√»¡À»";
                primaryButton.GetComponentInChildren<TMP_Text>().text = "«‡ÌÓ‚Ó";
                primaryButton.onClick.RemoveAllListeners();
                primaryButton.onClick.AddListener(() =>
                {
                    GameManager.Instance.RestartTutorial();
                });
            }
            else
            {
                titleText.text = "»√–¿ Œ ŒÕ◊≈Õ¿";
                primaryButton.GetComponentInChildren<TMP_Text>().text = "ÕÓ‚‡ˇ Ë„‡";
                primaryButton.onClick.RemoveAllListeners();
                primaryButton.onClick.AddListener(() =>
                {
                    GameManager.Instance.Restart();
                });
            }
        }

        secondaryButton.GetComponentInChildren<TMP_Text>().text = "¬ ÏÂÌ˛";
        secondaryButton.onClick.RemoveAllListeners();
        secondaryButton.onClick.AddListener(() =>
        {
            GameManager.Instance.MainMenu();
        });
    }
}