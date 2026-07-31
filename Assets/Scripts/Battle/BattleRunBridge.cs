using System.Collections;
using UnityEngine;

public partial class BattleManager
{
    private BattleSetup currentBattleSetup;
    private bool waitingForRewardUi;
    private int pendingGoldEarned;
    private int pendingRemainingMinions;

    private void Start()
    {
        EventBus.Clear();

        if (RunManager.Instance != null && RunManager.Instance.HasPendingBattle)
        {
            StartBattle(RunManager.Instance.PendingBattleSetup);
            return;
        }

        var selectedClass = PlayerClass.Ranger();
        playerState = PlayerState.CreateNew(selectedClass);
        playerState.tempPassives.Add(new DebugTurnStartPassive());
        playerState.RegisterAllPassives();
        StartCoroutine(RunBattleCoroutine(playerState));
    }

    /// <summary>
    /// 每场战斗用 run.seed + 节点 id 重播种，避免固定种子导致手牌/AI 永远相同。
    /// </summary>
    private void ReseedBattleRng(BattleSetup setup)
    {
        int seed;
        if (setup != null && RunManager.Instance?.CurrentRun != null)
            seed = unchecked(RunManager.Instance.CurrentRun.seed + setup.mapNodeId * 7919);
        else
            seed = System.Environment.TickCount;

        rng = new System.Random(seed);
        Debug.Log($"[Battle] RNG seed = {seed}");
    }

    public void StartBattle(BattleSetup setup)
    {
        if (setup == null)
            return;

        currentBattleSetup = setup;
        playerState = RunManager.Instance.CurrentRun.ToPlayerState();
        playerState.RegisterAllPassives();
        StartCoroutine(RunBattleCoroutine(playerState, setup));
    }

    private IEnumerator RunBattleCoroutine(PlayerState state, BattleSetup setup = null)
    {
        board = new Board();
        triggeredHalfHpPassives.Clear();
        playerHp = state.currentHp;
        playerMaxHp = state.maxHp;
        battleEnded = false;
        waitingForRewardUi = false;
        fatigueCounter = 0;
        graveyard = new Graveyard(GraveyardCapacity);
        discardPile = new DiscardPile();

        string mapId = setup?.mapId ?? MapRegistry.DefaultMapId;
        activeMap = MapRegistry.Get(mapId);
        bossMaxHp = activeMap.summonerHp > 0 ? activeMap.summonerHp : StartingBossHp;
        bossHp = bossMaxHp;
        board.rowCount = activeMap.TotalRows;
        board.columnCount = activeMap.boardCols;

        ReseedBattleRng(setup);
        InitHandAndDrawPile(state.currentDeckIds);
        InitSummonerAI();
        RunSummonerBattleStartPassives();
        InitBoardView();
        EnsureBattleInputController();

        BattleLog.Info("===== 战斗开始 =====");
        BattleLog.Info($"地图: {activeMap.displayName} | HP {playerHp} | Boss {bossHp}");
        Debug.Log("===== 战斗开始 =====");
        Debug.Log($"地图: {activeMap.displayName} | 职业: {state.playerClass.className} | 玩家生命值: {playerHp} | Boss 生命值: {bossHp}");

        for (currentRound = 1; currentRound <= MaxRounds && !battleEnded; currentRound++)
        {
            BattleLog.Info($"===== 第 {currentRound} 回合 =====");
            Debug.Log($"\n===== 第 {currentRound} 回合 =====");
            yield return RunPlayerPhaseCoroutine();
            if (CheckBattleEnd())
                yield break;

            yield return RunEnemyPhaseAICoroutine();
            if (CheckBattleEnd())
                yield break;
        }

        if (!battleEnded)
        {
            BattleLog.Info("战斗达到30回合上限，结束");
            Debug.Log("\n战斗达到30回合上限，结束");
        }
    }

    private bool CheckBattleEnd()
    {
        if (bossHp <= 0)
        {
            BattleLog.Info("===== 胜利 =====");
            Debug.Log("\n===== 胜利 =====");
            battleEnded = true;
            HandleBattleVictory();
            return true;
        }

        if (playerHp <= 0)
        {
            BattleLog.Info("===== 失败 =====");
            Debug.Log("\n===== 失败 =====");
            battleEnded = true;
            HandleBattleDefeat();
            return true;
        }

        return false;
    }

    private void HandleBattleVictory()
    {
        if (RunManager.Instance == null || currentBattleSetup == null)
            return;

        RunManager.Instance.CurrentRun.SyncHpFromBattle(playerHp);
        pendingRemainingMinions = board.CountEnemyUnits();
        pendingGoldEarned = GoldRewardCalculator.Roll(
            board,
            currentBattleSetup.goldConfig,
            new System.Random(RunManager.Instance.CurrentRun.seed + currentRound * 31));

        if (currentBattleSetup.isBoss)
        {
            RunManager.Instance.OnBattleFinished(new BattleResult
            {
                won = true,
                isBossVictory = true,
                remainingHp = playerHp,
                goldEarned = pendingGoldEarned,
                remainingMinionsAtWin = pendingRemainingMinions,
                skippedCardPick = true
            });
            return;
        }

        waitingForRewardUi = true;
        RunManager.Instance.StageBattleReward(pendingGoldEarned, pendingRemainingMinions);
        BattleInputController.Instance?.SetInputEnabled(false);
        BattleRewardUI.Show(
            pendingGoldEarned,
            pendingRemainingMinions,
            RunManager.Instance.CurrentRun.seed + currentRound,
            OnBattleRewardPicked);
    }

    private static void OnBattleRewardPicked(string cardId, bool skipped)
    {
        if (RunManager.Instance == null)
            return;

        RunManager.Instance.FinalizeBattleReward(cardId, skipped);
    }

    private void HandleBattleDefeat()
    {
        if (RunManager.Instance == null || currentBattleSetup == null)
            return;

        RunManager.Instance.HandleBattleLoss(playerHp);
    }
}