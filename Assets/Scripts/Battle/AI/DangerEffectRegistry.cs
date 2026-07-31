using System.Collections.Generic;

public static class DangerEffectRegistry
{
    public static string GetEffectDescription(string effectId)
    {
        return effectId switch
        {
            DangerEffectIds.GoblinWarcry =>
                "下回合：场上所有敌方随从获得 +3 攻击力。",
            DangerEffectIds.TreeRootBurst =>
                "下回合：除岩浆格外的所有格子将变为缠绕格，并在敌方前排召唤一只强化树根。",
            _ => string.Empty
        };
    }

    public static List<Vector2Int> GetPreviewTiles(string effectId, Board board)
    {
        var result = new List<Vector2Int>();
        if (board == null || string.IsNullOrEmpty(effectId))
            return result;

        if (effectId == DangerEffectIds.TreeRootBurst)
        {
            foreach (Vector2Int pos in board.GetAllPositions())
            {
                if (board.GetTile(pos).type != TileType.Lava)
                    result.Add(pos);
            }
        }

        return result;
    }
}
