using UnityEngine;

public class QuotaManager : MonoBehaviour
{
    public static QuotaManager Instance;

    [Header("Quota")]
    public int RequiredQuota = 100;
    public int CurrentQuota = 0;

    [Header("Cycle")]
    public int CurrentCycle = 0;
    public int MaxCycles = 3;

    private bool quotaMet;

    private void Awake()
    {
        Instance = this;
    }

    public void AddValue(int amount)
    {
        if (GameManager.Instance.State != GameState.Playing)
            return;

        CurrentQuota += amount;

        if (CurrentQuota >= RequiredQuota)
        {
            quotaMet = true;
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

    public void UpgradeQuota()
    {
        CurrentQuota = 0;
        CurrentCycle = 0;
        quotaMet = false;

        RequiredQuota = Mathf.RoundToInt(RequiredQuota * 1.5f);
    }
}