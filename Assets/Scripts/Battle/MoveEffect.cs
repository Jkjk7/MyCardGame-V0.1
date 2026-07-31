using UnityEngine;

public class MoveEffect : SpellEffect
{
    public override bool Validate(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos)
    {
        if (selectedUnit == null || !selectedPos.HasValue)
            return false;

        Vector2Int to = selectedPos.Value;
        return ctx.board.IsEmpty(to) && ctx.board.IsPlayerTerritory(to);
    }

    public override void Execute(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos)
    {
        Vector2Int from = selectedUnit.gridPosition;
        Vector2Int to = selectedPos.Value;

        ctx.board.MoveUnit(from, to);
        ctx.battleManager.UpdateUnitAttackStat(selectedUnit);

        string spellName = ctx.playingCard != null ? ctx.playingCard.name : "法术";
        Debug.Log($"[打出法术] {spellName} → {selectedUnit.card.name} 从 {BattleUtils.FormatPos(from)} 移动到 {BattleUtils.FormatPos(to)}（攻击力: {selectedUnit.currentAttack}）");
        ctx.battleManager.NotifyUnitMoved(selectedUnit, from, to);
        ctx.battleManager.SyncBoardViewTiles(from, to);
    }

    public override SpellEffect Clone()
    {
        var clone = new MoveEffect();
        CopyTargetFlagsTo(clone);
        return clone;
    }
}
