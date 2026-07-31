using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RunManager : MonoBehaviour
{
    public const string MapSceneName = "MapScene";
    public const string BattleSceneName = "BattleScene";

    public static RunManager Instance { get; private set; }

    public RunState CurrentRun { get; private set; }
    public BattleSetup PendingBattleSetup { get; private set; }
    public BattleResult PendingBattleResult { get; private set; }
    public bool HasPendingBattle => PendingBattleSetup != null;
    public bool AwaitingBattleReward { get; private set; }

    private int pendingRewardNodeId = -1;
    private int activeBattleNodeId = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != MapSceneName)
            return;

        EnsureMapSceneController();
        MapSceneController.Instance?.RefreshMap();
    }

    public static void EnsureMapSceneController()
    {
        if (Object.FindAnyObjectByType<MapSceneController>() != null)
            return;

        var mapGo = new GameObject("MapSceneController");
        mapGo.AddComponent<MapSceneController>();
    }

    public void EnsureRunExists(string classId = "ranger", int seed = -1)
    {
        if (CurrentRun != null)
            return;

        if (seed < 0)
            seed = System.Environment.TickCount;

        CurrentRun = RunState.CreateNew(classId, seed);
        PendingBattleSetup = null;
        PendingBattleResult = null;
        AwaitingBattleReward = false;
        pendingRewardNodeId = -1;
        activeBattleNodeId = -1;
    }

    public void StartNewRun(string classId = "ranger", int seed = -1)
    {
        if (seed < 0)
            seed = System.Environment.TickCount;

        CurrentRun = RunState.CreateNew(classId, seed);
        PendingBattleSetup = null;
        PendingBattleResult = null;
        AwaitingBattleReward = false;
        pendingRewardNodeId = -1;
        activeBattleNodeId = -1;

        if (SceneManager.GetActiveScene().name != MapSceneName)
            SceneManager.LoadScene(MapSceneName);
    }

    public void EnterBattle(BattleSetup setup)
    {
        PendingBattleSetup = setup;
        activeBattleNodeId = setup?.mapNodeId ?? -1;
        PendingBattleResult = null;
        AwaitingBattleReward = false;
        SceneManager.LoadScene(BattleSceneName);
    }

    public void OnBattleFinished(BattleResult result)
    {
        PendingBattleResult = result;
        BattleRewardUI.Hide();

        if (CurrentRun == null)
            return;

        CurrentRun.SyncHpFromBattle(result.remainingHp);

        if (!result.won)
        {
            CurrentRun.runFailed = true;
            PlayerProfile.RecordRunFinished(false);
            PendingBattleSetup = null;
            activeBattleNodeId = -1;
            SceneManager.LoadScene(MapSceneName);
            return;
        }

        CurrentRun.gold += result.goldEarned;
        if (!string.IsNullOrEmpty(result.cardPickedId))
            CurrentRun.deckIds.Add(result.cardPickedId);

        AwaitingBattleReward = false;
        pendingRewardNodeId = activeBattleNodeId >= 0
            ? activeBattleNodeId
            : PendingBattleSetup?.mapNodeId ?? CurrentRun.currentNodeId;
        PendingBattleSetup = null;
        activeBattleNodeId = -1;

        bool isBossVictory = result.isBossVictory
            || CurrentRun.map.GetNode(pendingRewardNodeId)?.type == MapNodeType.Boss;

        if (isBossVictory)
        {
            CurrentRun.runCompleted = true;
            PlayerProfile.RecordRunFinished(true);
            CompleteMapNode(pendingRewardNodeId);
            SceneManager.LoadScene(MapSceneName);
            return;
        }

        CurrentRun.completedCombatCount++;
        CompleteMapNode(pendingRewardNodeId);
        SceneManager.LoadScene(MapSceneName);
    }

    public void StageBattleReward(int goldEarned, int remainingMinions)
    {
        PendingBattleResult = new BattleResult
        {
            won = true,
            goldEarned = goldEarned,
            remainingMinionsAtWin = remainingMinions,
            remainingHp = CurrentRun?.currentHp ?? 0
        };
        AwaitingBattleReward = true;
    }

    public void FinalizeBattleReward(string cardId, bool skipped)
    {
        if (CurrentRun == null)
            return;

        if (PendingBattleResult == null)
            PendingBattleResult = new BattleResult { won = true, goldEarned = 0 };

        PendingBattleResult.cardPickedId = cardId;
        PendingBattleResult.skippedCardPick = skipped;
        PendingBattleResult.remainingHp = CurrentRun.currentHp;
        PendingBattleResult.won = true;
        OnBattleFinished(PendingBattleResult);
    }

    public void HandleBattleLoss(int remainingHp)
    {
        OnBattleFinished(new BattleResult
        {
            won = false,
            remainingHp = remainingHp
        });
    }

    public void SelectMapNode(int nodeId)
    {
        if (CurrentRun == null || IsRunOver())
            return;

        MapNode node = CurrentRun.map.GetNode(nodeId);
        if (node == null || !node.isAvailable || node.isLocked)
            return;

        CurrentRun.currentNodeId = nodeId;
        node.isAvailable = false;

        if (node.IsCombatNode)
        {
            BattleSetup setup = BattleEncounterRegistry.CreateSetup(node, CurrentRun.Chapter, CurrentRun.seed);
            EnterBattle(setup);
            return;
        }

        RefreshMapScene();
        MapSceneController.Instance?.OpenNodePanel(node);
    }

    public void CompleteMapNode(int nodeId)
    {
        if (CurrentRun == null)
            return;

        CurrentRun.map.CompleteNode(nodeId);
        CurrentRun.currentNodeId = nodeId;
    }

    public void CompleteCurrentNodeAndAdvance()
    {
        if (CurrentRun == null || CurrentRun.currentNodeId < 0)
            return;

        CompleteMapNodeAndRefresh(CurrentRun.currentNodeId);
    }

    public void CompleteMapNodeAndRefresh(int nodeId)
    {
        if (CurrentRun == null || nodeId < 0)
            return;

        CompleteMapNode(nodeId);
        RefreshMapScene();
    }

    private static void RefreshMapScene()
    {
        MapSceneController controller = MapSceneController.Instance;
        if (controller == null)
            controller = Object.FindAnyObjectByType<MapSceneController>();

        controller?.RefreshMap();
    }

    public bool IsRunOver()
    {
        return CurrentRun != null && (CurrentRun.runFailed || CurrentRun.runCompleted);
    }
}
