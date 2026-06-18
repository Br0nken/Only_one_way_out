using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject playPanel;
    [SerializeField] private GameObject settingsPanel;

    private void Start()
    {
        OpenMain();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsPanel.activeSelf)
                CloseSettings();
            else if (playPanel.activeSelf)
                ClosePlayPanel();
        }
    }

    // --- MAIN ---
    public void OpenPlayPanel()
    {
        mainPanel.SetActive(false);
        playPanel.SetActive(true);
    }

    public void OpenSettings()
    {
        mainPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    public void ExitGame()
    {
        Application.Quit();
    }

    public void OpenMain()
    {
        mainPanel.SetActive(true);
        playPanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    // --- PLAY ---
    public void StartNewGame()
    {
        SaveManager.ClearSave();
        ClearAllRenderTextures();
        SceneManager.LoadScene(1);
    }

    public void ContinueGame()
    {
        ClearAllRenderTextures();
        SceneManager.LoadScene(1);
    }

    private void ClearAllRenderTextures()
    {
        // Сбрасываем активный RenderTexture
        RenderTexture.active = null;

        // Находим и уничтожаем все старые
        var allRTs = FindObjectsOfType<RenderTexture>();
        foreach (var rt in allRTs)
        {
            if (rt != null)
                rt.Release();
        }
    }

    public void ClosePlayPanel()
    {
        playPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    // --- SETTINGS ---
    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    public void StartTutorial()
    {
        ClearAllRenderTextures();
        SceneManager.LoadScene(2);
    }
}