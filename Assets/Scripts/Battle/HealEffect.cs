using System.Collections.Generic;
using UnityEngine;

public static class HealHelper
{
    public static int HealUnit(Unit unit, int amount)
    {
        if (unit == null || amount <= 0)
            return 0;

        int before = unit.currentHealth;
        int maxHealth = unit.card.health;
        unit.currentHealth = Mathf.Min(unit.currentHealth + amount, maxHealth);
        return unit.currentHealth - before;
    }

    public static void HealUnits(IEnumerable<Unit> targets, int amount, BattleManager battleManager)
    {
        if (targets == null || amount <= 0 || battleManager == null)
            return;

        bool healedAny = false;
        foreach (Unit unit in targets)
        {
            if (unit == null)
                continue;

            int healed = HealUnit(unit, amount);
            if (healed <= 0)
                continue;

            healedAny = true;
            Debug.Log($"[治疗] {unit.card.name} 恢复 {healed} 点生命（{unit.currentHealth}/{unit.card.health}）");
        }

        if (healedAny)
            battleManager.SyncBoardViewHP();
    }
}

public class HealEffect : SpellEffect
{
    public int amount = 1;
    public UnitTargetScope targetScope = UnitTargetScope.Selected;

    public override bool Validate(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos) =>
        EffectTargets.Resolve(ctx, targetScope, selectedUnit).Count > 0;

    public override void Execute(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos)
    {
        List<Unit> targets = EffectTargets.Resolve(ctx, targetScope, selectedUnit);
        string spellName = ctx.playingCard != null ? ctx.playingCard.name : "法术";
        Debug.Log($"[打出法术] {spellName} → 治疗 {targets.Count} 个目标 {amount} 点生命");
        HealHelper.HealUnits(targets, amount, ctx.battleManager);
    }

    public override SpellEffect Clone()
    {
        var clone = new HealEffect
        {
            amount = amount,
            targetScope = targetScope
        };
        CopyTargetFlagsTo(clone);
        return clone;
    }
}
