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

    public GameState State { get; private set; }

    [SerializeField] private GameObject endScreenUI;

    private void Awake()
    {
        Instance = this;
    }

    public void PlayerDied()
    {
        if (State != GameState.Playing) return;

        State = GameState.PlayerDead;
        SetGameOverState();
        ShowEndScreen(false);
    }

    public void TimeUp()
    {
        if (State != GameState.Playing) return;

        State = GameState.TimeUp;
        SetGameOverState();
        ShowEndScreen(false);
    }

    public void QuotaCompleted()
    {
        if (State != GameState.Playing) return;

        State = GameState.QuotaCompleted;
        SetGameOverState();
        ShowEndScreen(true);
    }

    private void ShowEndScreen(bool quotaSuccess)
    {
        endScreenUI.SetActive(true);
        Time.timeScale = 0f;

        EndScreenUI ui = endScreenUI.GetComponent<EndScreenUI>();
        ui.Setup(quotaSuccess);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }

    public void SetGameOverState()
    {
        Time.timeScale = 0f;
        if (player != null)
        {
            player.playerInteractor.IsInteractingNow = true;
            player.playerUI.HideUIBars();
        }
    }
}