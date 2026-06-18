// TutorialSignUI.cs
using UnityEngine;
using TMPro;

public class TutorialSignUI : MonoBehaviour
{
    public static TutorialSignUI Instance;

    [SerializeField] GameObject panel;
    [SerializeField] TMP_Text messageText;

    private PlayerManager currentPlayer;
    private bool wasPausedBefore;

    private void Awake()
    {
        Instance = this;
        panel.SetActive(false);
    }

    public void Show(string message, PlayerManager player)
    {
        currentPlayer = player;

        wasPausedBefore = PauseManager.Instance != null && PauseManager.Instance.IsPaused;

        messageText.text = message;
        panel.SetActive(true);

        if (currentPlayer != null)
            currentPlayer.playerUI.HideUIBars();

        GameManager.Instance.Pause(false);
    }

    private void Update()
    {
        if (!panel.activeInHierarchy) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
        }
    }

    private void Close()
    {
        panel.SetActive(false);

        if (currentPlayer != null)
            currentPlayer.playerUI.ShowUIBars();

        GameManager.Instance.ignoreNextEscape = true;
        GameManager.Instance.Resume();
    }
}