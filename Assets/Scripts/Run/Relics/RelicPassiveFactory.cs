using System.Collections.Generic;

public static class RelicPassiveFactory
{
    public static List<PassiveEffect> CreatePassives(List<string> relicIds)
    {
        var passives = new List<PassiveEffect>();
        if (relicIds == null)
            return passives;

        foreach (string relicId in relicIds)
        {
            PassiveEffect passive = CreatePassive(relicId);
            if (passive != null)
                passives.Add(passive);
        }

        return passives;
    }

    private static PassiveEffect CreatePassive(string relicId)
    {
        switch (relicId)
        {
            case "relic_extra_draw":
                return new RelicExtraDrawPassive();
            case "relic_ranger_move":
            {
                var passive = new RangerMovePassive(extra: 1);
                passive.passiveName = "轻步靴";
                return passive;
            }
            default:
                return new RelicStubPassive(relicId);
        }
    }
}

public class RelicStubPassive : PassiveEffect
{
    private readonly string relicId;

    public RelicStubPassive(string relicId) => this.relicId = relicId;

    public override void Register() =>
        UnityEngine.Debug.Log($"[Relic] 激活遗物: {relicId}");
}
