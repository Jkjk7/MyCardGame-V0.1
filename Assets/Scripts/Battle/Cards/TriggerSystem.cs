using System;
using System.Collections.Generic;
using UnityEngine;

public class UnitMovedEventData
{
    public Unit unit;
    public Vector2Int from;
    public Vector2Int to;
}

public class TriggerContext
{
    public Unit owner;
    public Board board;
    public BattleManager battleManager;
    public object eventData;

    public TriggerContext(Unit owner, object eventData)
    {
        this.owner = owner;
        this.eventData = eventData;
        battleManager = BattleManager.Instance;
        board = battleManager.board;
    }
}

public interface ITriggerCondition
{
    bool Check(TriggerContext ctx);
}

public interface ITriggerAction
{
    void Execute(TriggerContext ctx);
}

public static class TriggerConditionFactory
{
    public static ITriggerCondition Create(TriggerConditionDefinition definition)
    {
        if (definition == null || string.IsNullOrWhiteSpace(definition.type))
            return new AlwaysCondition();

        return definition.type switch
        {
            "OwnerMoved" => new OwnerMovedCondition(),
            _ => throw new Exception($"[TriggerConditionFactory] 未知条件类型: {definition.type}")
        };
    }
}

public static class TriggerActionFactory
{
    public static ITriggerAction Create(TriggerActionDefinition definition)
    {
        if (definition == null || string.IsNullOrWhiteSpace(definition.type))
            throw new Exception("[TriggerActionFactory] 动作缺少 type");

        return definition.type switch
        {
            "HealAdjacentAllies" => new HealAdjacentAlliesAction(definition.amount),
            "GainSelfAttack" => new GainSelfAttackAction(definition.amount),
            "TryAttack" => new TryAttackAction(),
            _ => throw new Exception($"[TriggerActionFactory] 未知动作类型: {definition.type}")
        };
    }
}

public class AlwaysCondition : ITriggerCondition
{
    public bool Check(TriggerContext ctx) => true;
}

public class OwnerMovedCondition : ITriggerCondition
{
    public bool Check(TriggerContext ctx)
    {
        if (ctx.eventData is UnitMovedEventData moved)
            return moved.unit == ctx.owner;
        return ctx.eventData == ctx.owner;
    }
}

public class HealAdjacentAlliesAction : ITriggerAction
{
    private readonly int amount;

    public HealAdjacentAlliesAction(int amount) => this.amount = amount;

    public void Execute(TriggerContext ctx)
    {
        List<Unit> targets = EffectTargets.GetAdjacentAllies(ctx.board, ctx.owner, includeSelf: false);
        HealHelper.HealUnits(targets, amount, ctx.battleManager);
    }
}

public class GainSelfAttackAction : ITriggerAction
{
    private readonly int amount;

    public GainSelfAttackAction(int amount) => this.amount = amount;

    public void Execute(TriggerContext ctx)
    {
        ctx.owner.attackBonus += amount;
        ctx.battleManager.UpdateUnitAttackStat(ctx.owner);
        ctx.battleManager.SyncBoardViewTile(ctx.owner.gridPosition);
    }
}

public class TryAttackAction : ITriggerAction
{
    public void Execute(TriggerContext ctx)
    {
        Unit owner = ctx.owner;
        if (!ctx.battleManager.CanUnitAttackFromPosition(owner))
            return;

        ctx.battleManager.ExecuteUnitAttackExternal(owner, ignoreAttackLimit: true);
    }
}

public class GenericTriggerPassive : UnitPassive
{
    private readonly TriggerDefinition definition;
    private readonly List<ITriggerCondition> conditions = new List<ITriggerCondition>();
    private readonly List<ITriggerAction> actions = new List<ITriggerAction>();
    private Action<object> handler;

    public GenericTriggerPassive(Unit owner, TriggerDefinition definition) : base(owner)
    {
        this.definition = definition;
        foreach (TriggerConditionDefinition conditionDef in definition.conditions)
            conditions.Add(TriggerConditionFactory.Create(conditionDef));
        foreach (TriggerActionDefinition actionDef in definition.actions)
            actions.Add(TriggerActionFactory.Create(actionDef));
    }

    public override void OnEnterField()
    {
        handler = data =>
        {
            var ctx = new TriggerContext(owner, data);
            foreach (ITriggerCondition condition in conditions)
            {
                if (!condition.Check(ctx))
                    return;
            }

            foreach (ITriggerAction action in actions)
                action.Execute(ctx);
        };

        EventBus.Subscribe(definition.gameEvent, handler);
    }

    public override void OnLeaveField()
    {
        if (handler == null)
            return;

        EventBus.Unsubscribe(definition.gameEvent, handler);
        handler = null;
    }
}
