using System.Collections.Generic;

/// <summary>
/// 本场战斗统计，供胜利结算界面展示；结构可扩展。
/// </summary>
public class BattleVictorySummary
{
    public string title = "胜利";
    public string subtitle;
    public int goldEarned;
    public int rounds;
    public int remainingHp;
    public int maxHp;
    public int totalDamageDealt;
    public int bossDamageDealt;
    public int enemyUnitsKilled;
    public List<Card> handCards = new List<Card>();
    public List<VictoryStatLine> statLines = new List<VictoryStatLine>();
    public string continueButtonLabel = "继续";
    public string nextChapterHint;
}

public class VictoryStatLine
{
    public string label;
    public string value;

    public VictoryStatLine(string label, string value)
    {
        this.label = label;
        this.value = value;
    }
}

public partial class BattleManager
{
    private int battleTotalDamageDealt;
    private int battleBossDamageDealt;
    private int battleEnemyUnitsKilled;

    private void ResetBattleStats()
    {
        battleTotalDamageDealt = 0;
        battleBossDamageDealt = 0;
        battleEnemyUnitsKilled = 0;
    }

    internal void RecordPlayerDamage(int amount, bool toBoss)
    {
        if (amount <= 0)
            return;

        battleTotalDamageDealt += amount;
        if (toBoss)
            battleBossDamageDealt += amount;
    }

    internal void RecordEnemyUnitKill()
    {
        battleEnemyUnitsKilled++;
    }

    internal BattleVictorySummary BuildVictorySummary(int goldEarned, bool isBoss)
    {
        var summary = new BattleVictorySummary
        {
            title = isBoss ? "Boss 击败！" : "战斗胜利",
            subtitle = activeMap != null ? activeMap.displayName : string.Empty,
            goldEarned = goldEarned,
            rounds = currentRound,
            remainingHp = playerHp,
            maxHp = playerMaxHp,
            totalDamageDealt = battleTotalDamageDealt,
            bossDamageDealt = battleBossDamageDealt,
            enemyUnitsKilled = battleEnemyUnitsKilled,
            handCards = new List<Card>(hand),
            continueButtonLabel = isBoss ? "进入下一章" : "继续",
            nextChapterHint = isBoss ? "下一章内容即将开放" : null
        };

        summary.statLines.Add(new VictoryStatLine("造成伤害", $"{battleTotalDamageDealt}"));
        summary.statLines.Add(new VictoryStatLine("对 Boss 伤害", $"{battleBossDamageDealt}"));
        summary.statLines.Add(new VictoryStatLine("击杀敌方随从", $"{battleEnemyUnitsKilled}"));
        summary.statLines.Add(new VictoryStatLine("战斗回合", $"{currentRound}"));
        return summary;
    }
}
