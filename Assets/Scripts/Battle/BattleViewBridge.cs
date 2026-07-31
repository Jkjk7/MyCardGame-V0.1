using UnityEngine;

public partial class BattleManager
{
    [SerializeField] private BoardView boardView;

    private int playerMaxHp = 100;

    private void EnsureBoardView()
    {
        if (boardView == null)
            boardView = FindAnyObjectByType<BoardView>();

        if (boardView == null)
        {
            GameObject go = new GameObject("BoardView");
            boardView = go.AddComponent<BoardView>();
        }
    }

    internal void InitBoardView()
    {
        EnsureBoardView();
        if (boardView == null)
            return;

        if (boardView.playerBoardRoot == null || boardView.tilePrefab == null || boardView.layout == null || boardView.pilesPanelController == null)
            BattleUIBuilder.Build(boardView);

        int rowsPerSide = board.rowCount / 2;
        boardView.InitBoard(rowsPerSide, board.columnCount, board.rowCount);
        SyncBoardViewAll();
        SyncHandView();
        SyncActionPointsView();
        SyncRelicPanel();
        BattleLog.Clear();
    }

    internal void SyncBoardViewAll()
    {
        EnsureBoardView();
        if (boardView == null || board == null)
            return;

        boardView.RefreshBoard(board);
        SyncBoardViewHP();
        SyncPilesView();
        SyncActionPointsView();
    }

    internal void SyncBoardViewHP()
    {
        EnsureBoardView();
        if (boardView == null)
            return;

        boardView.UpdatePlayerHP(playerHp, playerMaxHp);

        if (activeMap != null)
        {
            SummonerDefinition summoner = SummonerRegistry.Get(activeMap.summonerId);
            boardView.UpdateEnemySummonerName(summoner.displayName);
        }

        boardView.UpdateBossHP(bossHp, bossMaxHp);
    }

    internal void SyncActionPointsView()
    {
        EnsureBoardView();
        BattleActionPointsView view = boardView?.actionPointsView;
        if (view == null)
            return;

        view.SetValues(actionPoints, MaxActionPointsPerTurn);

        bool isRanger = playerState?.playerClass?.className == "Ranger";
        view.SetExtra(isRanger, movePoints);
    }

    internal void SyncRelicPanel()
    {
        EnsureBoardView();
        boardView?.relicPanel?.Refresh();
    }

    internal void SyncBoardViewTile(Vector2Int pos)
    {
        EnsureBoardView();
        if (boardView == null || board == null)
            return;

        bool isPlayerSide = board.IsPlayerTerritory(pos);
        boardView.RefreshTile(pos, isPlayerSide, board);
    }

    internal void SyncBoardViewTiles(params Vector2Int[] positions)
    {
        foreach (Vector2Int pos in positions)
            SyncBoardViewTile(pos);
    }

    internal void SyncHandView()
    {
        EnsureBoardView();
        CardTooltipController.Instance?.ForceHide();
        if (boardView?.handView == null)
            return;

        boardView.handView.RefreshHand(hand);
    }

    internal void SyncPilesView()
    {
        EnsureBoardView();
        boardView?.pilesPanelController?.RefreshCountsFromManager();
    }
}
