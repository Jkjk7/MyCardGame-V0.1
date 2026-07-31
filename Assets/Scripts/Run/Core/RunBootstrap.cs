using UnityEngine;
using UnityEngine.SceneManagement;

public static class RunBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AfterSceneLoad()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (RunManager.Instance == null)
        {
            var runGo = new GameObject("RunManager");
            runGo.AddComponent<RunManager>();
        }

        UISetup.EnsureEventSystem();
        BattleUIFonts.GetDefault();

        if (sceneName == RunManager.MapSceneName)
            RunManager.EnsureMapSceneController();
    }
}
