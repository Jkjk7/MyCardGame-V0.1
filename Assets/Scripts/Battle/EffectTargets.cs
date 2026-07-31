using System.Collections.Generic;

/// <summary>
/// 法术/效果共用的单位目标解析。治疗、加攻、减益等 buff 类效果统一从这里取目标。
/// </summary>
public enum UnitTargetScope
{
    /// <summary>玩家选中的单个单位（需 needsTargetUnit）。</summary>
    Selected,
    /// <summary>场上所有友方单位。</summary>
    AllAllies,
    /// <summary>以选中单位为中心的四邻友方（含自身）。</summary>
    AdjacentAllies
}

public static class EffectTargets
{
    public static List<Unit> Resolve(BattleContext ctx, UnitTargetScope scope, Unit anchor)
    {
        var targets = new List<Unit>();
        if (ctx?.board == null)
            return targets;

        switch (scope)
        {
            case UnitTargetScope.Selected:
                if (anchor != null && anchor.isPlayerSide == ctx.isPlayerSide)
                    targets.Add(anchor);
                break;

            case UnitTargetScope.AllAllies:
                foreach (Unit unit in ctx.board.GetAllUnits())
                {
                    if (unit.isPlayerSide == ctx.isPlayerSide)
                        targets.Add(unit);
                }
                break;

            case UnitTargetScope.AdjacentAllies:
                if (anchor != null)
                {
                    targets.AddRange(ctx.board.GetAdjacentUnits(
                        anchor.gridPosition,
                        anchor.isPlayerSide,
                        includeSelf: true));
                }
                break;
        }

        return targets;
    }

    /// <summary>触发器/被动等非法术上下文：以某单位为中心取相邻友方。</summary>
    public static List<Unit> GetAdjacentAllies(Board board, Unit anchor, bool includeSelf = false)
    {
        if (board == null || anchor == null)
            return new List<Unit>();

        return board.GetAdjacentUnits(anchor.gridPosition, anchor.isPlayerSide, includeSelf);
    }
}
