using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    Playing,
    QuotaCompleted,
    PlayerDead,
    TimeUp
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [SerializeField] PlayerManager player;
    [SerializeField] GameObject pauseMenuUI;
    [SerializeField] GameObject endScreenUI;

    public bool ignoreNextEscape = false;

    public GameState State { get; private set; }

    private bool isPaused;

    private bool isTutorial = false;

    void Start()
    {
        // Если сцена обучения (проверь по build index или имени)
        if (SceneManager.GetActiveScene().buildIndex == 2) // допустим обучение - сцена 2
            isTutorial = true;
    }

    private void Awake()
    {
        Instance = this;
        AudioListener.volume = PlayerPrefs.GetFloat("volume", 1f);
    }

    private void Update()
    {
        if (State != GameState.Playing)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
            HandleEscape();
    }

    private void HandleEscape()
    {
        if (ignoreNextEscape)
        {
            ignoreNextEscape = false;
            return;
        }

        // остальное без изменений
        if (PauseManager.Instance != null &&
            PauseManager.Instance.settingsPanel.activeSelf)
        {
            PauseManager.Instance.CloseSettings();
            return;
        }

        if (isPaused)
        {
            Resume();
            return;
        }

        Pause();
    }

    public void Pause(bool showMenu = true)
    {
        if (isPaused) return;

        isPaused = true;
        Time.timeScale = 0f;

        if (player != null)
            player.playerUI.HideUIBars();

        if (showMenu)
        {
            pauseMenuUI.SetActive(true);
            PauseManager.Instance?.OpenPause();
        }
    }

    public void Resume()
    {
        if (!isPaused) return;

        isPaused = false;

        pauseMenuUI.SetActive(false);
        PauseManager.Instance?.ClosePause();

        UnlockGame();
    }

    private void LockGame()
    {
        Time.timeScale = 0f;

        if (player != null)
            player.playerUI.HideUIBars();
    }

    private void UnlockGame()
    {
        Time.timeScale = 1f;

        if (player != null)
            player.playerUI.ShowUIBars();
    }

    public bool InputLocked => isPaused || State != GameState.Playing;

    // END GAME (без изменений)
    public void PlayerDied()
    {
        State = GameState.PlayerDead;

        // Останавливаем музыку монстра
        MonsterAI monster = FindObjectOfType<MonsterAI>();
        if (monster != null)
            monster.OnPlayerKilled();

        ShowEnd(false);
    }
    public void TimeUp() { State = GameState.TimeUp; ShowEnd(false); }

    public void QuotaCompleted()
    {
        State = GameState.QuotaCompleted;
        SaveManager.SaveRun(SaveManager.LoadRuns() + 1);
        ShowEnd(true);
    }

    void ShowEnd(bool success)
    {
        endScreenUI.SetActive(true);
        endScreenUI.GetComponent<EndScreenUI>().Setup(success, isTutorial);
        LockGame();
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void StartNewGame()
    {
        Time.timeScale = 1f;
        SaveManager.ClearSave();
        SceneManager.LoadScene(1); // сцена игры
    }

    public void RestartTutorial()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // перезапуск обучения
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;

        var fovs = FindObjectsOfType<FOVSystem>();
        foreach (var fov in fovs)
            Destroy(fov.gameObject);

        Resources.UnloadUnusedAssets();
        SceneManager.LoadScene(0);
    }
}