using System;
using UnityEngine;

public class RelicExtraDrawPassive : PassiveEffect
{
    private Action<object> handler;

    public RelicExtraDrawPassive()
    {
        passiveName = "侦查护符";
    }

    public override void Register()
    {
        handler = _ =>
        {
            if (BattleManager.Instance == null)
                return;

            BattleLog.Info($"[遗物] {passiveName}：额外抽 1 张牌");
            BattleManager.Instance.DrawCards(1);
        };
        EventBus.Subscribe(GameEvent.OnTurnStart, handler);
    }
}
