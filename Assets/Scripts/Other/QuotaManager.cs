using UnityEngine;

public class QuotaManager : MonoBehaviour
{
    public static QuotaManager Instance;

    [Header("Quota")]
    public int RequiredQuota;
    public int CurrentQuota = 0;

    [Header("Cycle")]
    public int CurrentCycle = 0;
    public int MaxCycles = 3;

    [Header("Scaling")]
    [SerializeField] private int baseQuota = 100;
    [SerializeField] private float multiplier = 1.5f;

    private bool quotaMet;

    private void Awake()
    {
        Instance = this;
        CalculateQuotaFromSave();
    }

    private void CalculateQuotaFromSave()
    {
        int runs = SaveManager.LoadRuns();
        RequiredQuota = Mathf.RoundToInt(baseQuota * Mathf.Pow(multiplier, runs));
    }

    public void AddValue(int amount)
    {
        if (GameManager.Instance.State != GameState.Playing)
            return;

        CurrentQuota += amount;

        if (CurrentQuota >= RequiredQuota)
        {
            quotaMet = true;

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex == 2)
            {
                GameManager.Instance.QuotaCompleted();
            }
        }
    }

    public void EndOfNight()
    {
        if (GameManager.Instance.State != GameState.Playing)
            return;

        CurrentCycle++;

        if (quotaMet)
        {
            GameManager.Instance.QuotaCompleted();
            return;
        }

        if (CurrentCycle >= MaxCycles)
        {
            GameManager.Instance.TimeUp();
            return;
        }
    }

    public void ResetForNextRun()
    {
        CurrentQuota = 0;
        CurrentCycle = 0;
        quotaMet = false;

        CalculateQuotaFromSave();
    }
}