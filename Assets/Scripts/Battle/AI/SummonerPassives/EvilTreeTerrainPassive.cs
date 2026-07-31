using UnityEngine;

/// <summary>
/// 邪恶大树专属：开局布置岩浆；半血时全场缠绕并缩减棋盘列数。
/// </summary>
public class EvilTreeTerrainPassive : SummonerPassive
{
    private const int Phase2ColumnCount = 3;

    public EvilTreeTerrainPassive()
    {
        passiveId = "evil_tree_terrain";
    }

    public override bool HasHalfHpTrigger => true;

    public override void OnBattleStart(Board board, BattleContext ctx)
    {
        int playerBackRow = board.GetPlayerBackRow();
        int enemyBackRow = board.GetEnemyBackRow();
        int playerLavaCol = Mathf.Clamp(board.columnCount - 1, 0, board.columnCount - 1);
        int enemyLavaCol = Mathf.Clamp(board.columnCount - 2, 0, board.columnCount - 1);

        board.SetTile(new Vector2Int(playerLavaCol, playerBackRow), TileType.Lava);
        board.SetTile(new Vector2Int(enemyLavaCol, enemyBackRow), TileType.Lava);
    }

    public override void OnHalfHp(Board board, BattleContext ctx)
    {
        Debug.Log("===== 邪恶大树进入第二阶段！=====");

        int entangledCount = 0;
        int lavaPreserved = 0;
        foreach (Vector2Int pos in board.GetAllPositions())
        {
            TileState tile = board.GetTile(pos);
            if (tile.type == TileType.Lava)
            {
                lavaPreserved++;
                continue;
            }

            tile.ApplyEntangle();
            if (tile.type == TileType.Entangle)
                entangledCount++;
        }

        board.ShrinkColumns(Phase2ColumnCount);
        Debug.Log($"[邪恶大树被动] {entangledCount} 格被缠绕（保留 {lavaPreserved} 格岩浆），棋盘缩减至 {board.rowCount}x{Phase2ColumnCount}");
        ctx.battleManager.SyncBoardViewAll();
        ctx.battleManager.InitBoardView();
        ctx.battleManager.TryAccelerateDangerPhaseForActiveSummoner();
    }
}
