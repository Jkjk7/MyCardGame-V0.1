using UnityEngine;

public static class PlayerProfile
{
    private const string WinsKey = "run_wins";
    private const string RunsKey = "run_total";

    public static int TotalRuns
    {
        get => PlayerPrefs.GetInt(RunsKey, 0);
        set => PlayerPrefs.SetInt(RunsKey, value);
    }

    public static int TotalWins
    {
        get => PlayerPrefs.GetInt(WinsKey, 0);
        set => PlayerPrefs.SetInt(WinsKey, value);
    }

    public static void RecordRunFinished(bool won)
    {
        TotalRuns = TotalRuns + 1;
        if (won)
            TotalWins = TotalWins + 1;
        PlayerPrefs.Save();
    }
}
