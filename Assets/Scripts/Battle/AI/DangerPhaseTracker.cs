public class DangerPhaseTracker
{
    private DangerPhase phase;
    private int turnCounter;

    public DangerPhaseTracker(DangerPhase phase)
    {
        this.phase = phase;
        turnCounter = 0;
    }

    public void ReplacePhase(DangerPhase newPhase)
    {
        phase = newPhase;
        turnCounter = 0;
    }

    public DangerPhaseStatus Tick()
    {
        if (phase == null || phase.cycleLength <= 0)
            return DangerPhaseStatus.Normal;

        turnCounter++;
        int posInCycle = turnCounter % phase.cycleLength;
        int warningPos = phase.warningAtTurn % phase.cycleLength;
        int triggerPos = phase.triggerAtTurn % phase.cycleLength;

        if (posInCycle == warningPos)
            return DangerPhaseStatus.Warning;

        if (posInCycle == triggerPos)
            return DangerPhaseStatus.Trigger;

        return DangerPhaseStatus.Normal;
    }

    public string GetWarningMessage() => phase?.warningMessage ?? string.Empty;

    public string GetEffectId() => phase?.effectId ?? string.Empty;

    public DangerPhase CurrentPhase => phase;
}
