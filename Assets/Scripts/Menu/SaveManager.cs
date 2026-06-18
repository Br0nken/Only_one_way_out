using UnityEngine;

public static class SaveManager
{
    private const string RunsKey = "RunsCompleted";
    private const string HasSaveKey = "HasSave";

    public static void SaveRun(int runs)
    {
        PlayerPrefs.SetInt(RunsKey, runs);
        PlayerPrefs.SetInt(HasSaveKey, 1);
        PlayerPrefs.Save();
    }

    public static int LoadRuns()
    {
        return PlayerPrefs.GetInt(RunsKey, 0);
    }

    public static bool HasSave()
    {
        return PlayerPrefs.GetInt(HasSaveKey, 0) == 1;
    }

    public static void ClearSave()
    {
        PlayerPrefs.DeleteKey(RunsKey);
        PlayerPrefs.DeleteKey(HasSaveKey);
    }
}