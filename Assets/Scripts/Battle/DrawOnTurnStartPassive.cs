using System;
using UnityEngine;

public class DrawOnTurnStartPassive : UnitPassive
{
    private Action<object> handler;

    public DrawOnTurnStartPassive(Unit owner) : base(owner) { }

    public override void OnEnterField()
    {
        handler = _ =>
        {
            BattleManager.Instance.DrawCards(1);
            Debug.Log($"[{owner.card.name}] 回合开始触发：抽1张牌");
        };
        EventBus.Subscribe(GameEvent.OnTurnStart, handler);
    }

    public override void OnLeaveField()
    {
        if (handler == null)
            return;

        EventBus.Unsubscribe(GameEvent.OnTurnStart, handler);
        handler = null;
    }
}
