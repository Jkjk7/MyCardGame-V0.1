using UnityEngine;

public class GrowthAbility : SummonerAbility
{
    public int attackBonus = 5;
    /// <summary>场上敌方随从数量达到此值（含）才会考虑释放。</summary>
    public int minMinionCount = 3;

    public GrowthAbility()
    {
        abilityId = "boss_growth";
        displayName = "生长";
    }

    public override bool CanExecute(Board board, BattleContext ctx)
    {
        return board.CountUnits(playerSide: false) >= minMinionCount;
    }

    public override void Execute(Board board, BattleContext ctx)
    {
        int buffed = 0;
        foreach (Unit unit in board.GetAllUnits())
        {
            if (unit.isPlayerSide)
                continue;

            unit.attackBonus += attackBonus;
            ctx.battleManager.UpdateUnitAttackStat(unit);
            buffed++;
        }

        Debug.Log($"[Boss技能] {displayName}：{buffed} 个敌方随从各 +{attackBonus} 攻击力");
    }

    public override float GetActionWeight(Board board, BattleContext ctx)
    {
        if (!CanExecute(board, ctx))
            return 0f;

        int count = board.CountUnits(playerSide: false);
        return 1.2f + (count - minMinionCount) * 0.35f;
    }
}
