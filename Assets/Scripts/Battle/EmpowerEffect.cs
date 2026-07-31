using UnityEngine;

public class EmpowerEffect : SpellEffect
{
    public int amount = 5;

    public override bool Validate(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos)
    {
        return selectedUnit != null;
    }

    public override void Execute(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos)
    {
        if (selectedUnit == null)
            return;

        selectedUnit.attackBonus += amount;
        ctx.battleManager.UpdateUnitAttackStat(selectedUnit);

        string spellName = ctx.playingCard != null ? ctx.playingCard.name : "强化";
        Debug.Log($"[打出法术] {spellName} → {selectedUnit.card.name} 获得 +{amount} 攻击力（当前 {selectedUnit.currentAttack} 攻）");
        BattleLog.Info($"[强化] {selectedUnit.card.name} +{amount} 攻击");
        ctx.battleManager.SyncBoardViewTile(selectedUnit.gridPosition);
    }

    public override SpellEffect Clone()
    {
        var clone = new EmpowerEffect { amount = amount };
        CopyTargetFlagsTo(clone);
        return clone;
    }
}
