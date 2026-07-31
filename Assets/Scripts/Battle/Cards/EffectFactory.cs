using System;
using UnityEngine;

public static class EffectFactory
{
    public static SpellEffect Create(EffectDefinitionData data)
    {
        if (data == null || string.IsNullOrWhiteSpace(data.type))
            throw new Exception("[EffectFactory] 效果缺少 type 字段");

        switch (data.type)
        {
            case "Summon":
                return CreateSummon(data);
            case "Move":
                return CreateMove();
            case "Draw":
                return CreateDraw(data);
            case "Knockback":
                return CreateKnockback();
            case "Heal":
                return CreateHeal(data);
            case "Empower":
                return CreateEmpower(data);
            default:
                throw new Exception($"[EffectFactory] 未知效果类型: {data.type}");
        }
    }

    private static SummonEffect CreateSummon(EffectDefinitionData data)
    {
        if (string.IsNullOrWhiteSpace(data.unitId))
            throw new Exception("[EffectFactory] Summon 效果缺少 unitId");

        return new SummonEffect
        {
            unitToSummon = new Card(string.Empty, 0, CardType.Unit) { cardId = data.unitId },
            count = data.count > 0 ? data.count : 1,
            randomPosition = data.randomPosition,
            needsTargetUnit = false,
            needsTargetPosition = !data.randomPosition
        };
    }

    private static MoveEffect CreateMove()
    {
        return new MoveEffect
        {
            needsTargetUnit = true,
            needsTargetPosition = true,
            targetEnemyUnit = false
        };
    }

    private static DrawEffect CreateDraw(EffectDefinitionData data)
    {
        return new DrawEffect
        {
            drawCount = data.drawCount > 0 ? data.drawCount : 1,
            needsTargetUnit = false,
            needsTargetPosition = false
        };
    }

    private static KnockbackEffect CreateKnockback()
    {
        return new KnockbackEffect
        {
            needsTargetUnit = true,
            needsTargetPosition = false,
            targetEnemyUnit = true
        };
    }

    private static HealEffect CreateHeal(EffectDefinitionData data)
    {
        UnitTargetScope scope = ParseTargetScope(data.targetScope);
        return new HealEffect
        {
            amount = data.amount > 0 ? data.amount : 1,
            targetScope = scope,
            needsTargetUnit = scope == UnitTargetScope.Selected || scope == UnitTargetScope.AdjacentAllies,
            needsTargetPosition = false,
            targetEnemyUnit = false
        };
    }

    private static EmpowerEffect CreateEmpower(EffectDefinitionData data)
    {
        return new EmpowerEffect
        {
            amount = data.amount > 0 ? data.amount : 5,
            needsTargetUnit = true,
            needsTargetPosition = false,
            targetAnyUnit = true
        };
    }

    private static UnitTargetScope ParseTargetScope(string scope)
    {
        if (string.IsNullOrWhiteSpace(scope))
            return UnitTargetScope.Selected;

        return scope switch
        {
            "AllAllies" => UnitTargetScope.AllAllies,
            "AdjacentAllies" => UnitTargetScope.AdjacentAllies,
            _ => UnitTargetScope.Selected
        };
    }
}
