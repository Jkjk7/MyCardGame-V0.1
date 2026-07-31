using UnityEngine;

public abstract class SpellEffect
{
    public bool needsTargetUnit;
    public bool needsTargetPosition;
    public bool targetEnemyUnit;
    /// <summary>为 true 时目标可为任意一方随从（无视 targetEnemyUnit）。</summary>
    public bool targetAnyUnit;

    public abstract void Execute(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos);

    public virtual bool Validate(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos) => true;

    public abstract SpellEffect Clone();

    protected void CopyTargetFlagsTo(SpellEffect clone)
    {
        clone.needsTargetUnit = needsTargetUnit;
        clone.needsTargetPosition = needsTargetPosition;
        clone.targetEnemyUnit = targetEnemyUnit;
        clone.targetAnyUnit = targetAnyUnit;
    }
}
