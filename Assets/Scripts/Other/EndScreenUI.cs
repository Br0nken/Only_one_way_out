using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EndScreenUI : MonoBehaviour
{
    [SerializeField] TMP_Text titleText;
    [SerializeField] Button primaryButton;
    [SerializeField] Button secondaryButton;
    [SerializeField] GameObject bars;

    public void Setup(bool success)
    {
        if (success)
        {
            titleText.text = "ÊÂÎÒÀ ÂÛÏÎËÍÅÍÀ";

            primaryButton.GetComponentInChildren<TMP_Text>().text = "Ïğîäîëæèòü";
            primaryButton.onClick.RemoveAllListeners();
            primaryButton.onClick.AddListener(() =>
            {
                GameManager.Instance.Restart();
            });
        }
        else
        {
            titleText.text = "ÈÃĞÀ ÎÊÎÍ×ÅÍÀ";

            primaryButton.GetComponentInChildren<TMP_Text>().text = "Íîâàÿ èãğà";
            primaryButton.onClick.RemoveAllListeners();
            primaryButton.onClick.AddListener(() =>
            {
                GameManager.Instance.Restart();
            });
        }

        secondaryButton.GetComponentInChildren<TMP_Text>().text = "Â ìåíş";
        secondaryButton.onClick.RemoveAllListeners();
        secondaryButton.onClick.AddListener(() =>
        {
            GameManager.Instance.MainMenu();
        });
    }
}