using UnityEngine;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance;

    [SerializeField] GameObject pausePanel;
    public GameObject settingsPanel;

    public bool IsPaused => pausePanel.activeSelf;

    private void Awake()
    {
        Instance = this;

        pausePanel.SetActive(false);
    }

    public void OpenPause()
    {
        pausePanel.SetActive(true);
        settingsPanel.SetActive(false);
    }

    public void ClosePause()
    {
        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    public void OpenSettings()
    {
        pausePanel.SetActive(false);
        settingsPanel.SetActive(true);
        settingsPanel.GetComponent<SettingsMenu>()?.Open();
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    //  нопки в меню паузы
    public void ResumeGame()
    {
        GameManager.Instance.Resume();
    }

    public void MainMenu()
    {
        GameManager.Instance.MainMenu();
    }
}