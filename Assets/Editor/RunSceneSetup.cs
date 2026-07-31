#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RunSceneSetup
{
    private const string MapScenePath = "Assets/Scenes/MapScene.unity";
    private const string BattleScenePath = "Assets/Scenes/BattleScene.unity";

    [MenuItem("Run/Create Roguelike Scenes")]
    public static void CreateRoguelikeScenes()
    {
        EnsureScenesFolder();

        CreateMapScene();
        CreateBattleScene();
        SetBuildSettings();
        AssetDatabase.Refresh();
        Debug.Log("[RunSceneSetup] MapScene + BattleScene 已创建，Build Settings 已更新。");
    }

    private static void CreateMapScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var controller = new GameObject("MapSceneController");
        controller.AddComponent<MapSceneController>();

        var runManager = new GameObject("RunManager");
        runManager.AddComponent<RunManager>();

        EditorSceneManager.SaveScene(scene, MapScenePath);
    }

    private static void CreateBattleScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        GameObject battleManager = new GameObject("BattleManager");
        battleManager.AddComponent<BattleManager>();
        battleManager.AddComponent<BattleInputPanel>();
        battleManager.AddComponent<PlayerInputHandler>();
        battleManager.AddComponent<BattleInputController>();

        GameObject boardViewGo = new GameObject("BoardView");
        boardViewGo.AddComponent<BoardView>();

        EditorSceneManager.SaveScene(scene, BattleScenePath);
    }

    private static void SetBuildSettings()
    {
        var scenes = new[]
        {
            new EditorBuildSettingsScene(MapScenePath, true),
            new EditorBuildSettingsScene(BattleScenePath, true)
        };
        EditorBuildSettings.scenes = scenes;
    }

    private static void EnsureScenesFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");
    }
}
#endif
