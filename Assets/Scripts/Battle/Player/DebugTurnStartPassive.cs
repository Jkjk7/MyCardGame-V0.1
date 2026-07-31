using UnityEngine;

/// <summary>
/// 调试用临时被动：验证 tempPassives 注册与 OnTurnStart 触发。
/// </summary>
public class DebugTurnStartPassive : PassiveEffect
{
    public DebugTurnStartPassive()
    {
        passiveName = "调试被动";
    }

    public override void Register()
    {
        EventBus.Subscribe(GameEvent.OnTurnStart, _ =>
            Debug.Log("[调试被动] OnTurnStart 触发"));
    }
}
