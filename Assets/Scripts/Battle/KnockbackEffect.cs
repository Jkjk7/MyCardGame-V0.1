using UnityEngine;

public class KnockbackEffect : SpellEffect
{
    public override bool Validate(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos)
    {
        if (selectedUnit == null || selectedUnit.isPlayerSide == ctx.isPlayerSide)
            return false;

        return ctx.board.CanKnockbackUnit(selectedUnit);
    }

    public override void Execute(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos)
    {
        if (selectedUnit == null)
            return;

        Vector2Int from = selectedUnit.gridPosition;
        if (!ctx.board.TryKnockbackUnit(selectedUnit))
        {
            Debug.Log($"[效果失败] {selectedUnit.card.name} 无法被击退");
            return;
        }

        ctx.battleManager.UpdateUnitAttackStat(selectedUnit);
        string spellName = ctx.playingCard != null ? ctx.playingCard.name : "法术";
        Debug.Log($"[打出法术] {spellName} → {selectedUnit.card.name} 从 {BattleUtils.FormatPos(from)} 被击退至 {BattleUtils.FormatPos(selectedUnit.gridPosition)}");
        ctx.battleManager.NotifyUnitMoved(selectedUnit, from, selectedUnit.gridPosition);
        ctx.battleManager.SyncBoardViewTiles(from, selectedUnit.gridPosition);
    }

    public override SpellEffect Clone()
    {
        var clone = new KnockbackEffect();
        CopyTargetFlagsTo(clone);
        clone.targetEnemyUnit = targetEnemyUnit;
        return clone;
    }
}
