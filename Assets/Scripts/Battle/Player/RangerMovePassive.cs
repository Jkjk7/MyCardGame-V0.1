public class RangerMovePassive : PassiveEffect
{
    public int extraMovePoints;

    public RangerMovePassive(int extra)
    {
        passiveName = "游侠步伐";
        extraMovePoints = extra;
    }

    public override void Register()
    {
        EventBus.Subscribe(GameEvent.OnTurnStart, _ =>
        {
            if (BattleManager.Instance == null)
                return;

            BattleManager.Instance.AddMovePoints(extraMovePoints);
            BattleLog.Info($"[{passiveName}] 获得 {extraMovePoints} 点额外行动点");
        });
    }
}
