#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BattleSceneSetup
{
    private const string ScenePath = "Assets/Scenes/BattleScene.unity";

    [MenuItem("Battle/Create Battle Scene")]
    public static void CreateBattleScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        GameObject battleManager = new GameObject("BattleManager");
        battleManager.AddComponent<BattleManager>();
        battleManager.AddComponent<BattleInputPanel>();
        battleManager.AddComponent<PlayerInputHandler>();
        battleManager.AddComponent<BattleInputController>();

        GameObject boardViewGo = new GameObject("BoardView");
        boardViewGo.AddComponent<BoardView>();

        EnsureScenesFolder();
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();

        Debug.Log($"[BattleSceneSetup] 已创建 {ScenePath}。运行后 BoardView 将自动构建 UI。");
    }

    [MenuItem("Battle/Setup Current Scene For Battle")]
    public static void SetupCurrentScene()
    {
        if (Object.FindAnyObjectByType<BattleManager>() == null)
        {
            GameObject battleManager = new GameObject("BattleManager");
            battleManager.AddComponent<BattleManager>();
            battleManager.AddComponent<BattleInputPanel>();
            battleManager.AddComponent<PlayerInputHandler>();
            battleManager.AddComponent<BattleInputController>();
        }

        if (Object.FindAnyObjectByType<BoardView>() == null)
        {
            GameObject boardViewGo = new GameObject("BoardView");
            boardViewGo.AddComponent<BoardView>();
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[BattleSceneSetup] 当前场景已添加 BattleManager 与 BoardView。");
    }

    private static void EnsureScenesFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");
    }
}
#endif
