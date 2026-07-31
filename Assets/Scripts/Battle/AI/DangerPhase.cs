public enum DangerPhaseStatus
{
    Normal,
    Warning,
    Trigger
}

/// <summary>
/// 召唤者危险节点循环配置（预警 → 触发）。
/// </summary>
public class DangerPhase
{
    public int cycleLength = 4;
    public int triggerAtTurn = 4;
    public int warningAtTurn = 3;
    public string warningMessage;
    public string effectDescription;
    public string effectId;

    public DangerPhase Clone()
    {
        return new DangerPhase
        {
            cycleLength = cycleLength,
            triggerAtTurn = triggerAtTurn,
            warningAtTurn = warningAtTurn,
            warningMessage = warningMessage,
            effectDescription = effectDescription,
            effectId = effectId
        };
    }
}
