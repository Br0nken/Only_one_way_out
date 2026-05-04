using UnityEngine;
using TMPro;

public class InteractionHintUI : MonoBehaviour
{
    public static InteractionHintUI Instance;

    [SerializeField] private TMP_Text hintText;

    private void Awake()
    {
        Instance = this;
        Hide();
    }

    public void Show(string text)
    {
        hintText.gameObject.SetActive(true);
        hintText.text = text;
    }

    public void Hide()
    {
        hintText.gameObject.SetActive(false);
    }
}