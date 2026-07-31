using System.Collections.Generic;
using System.Text;

public static class CardDisplay
{
    /// <summary>
    /// 非场上展示用攻击力。AttackType.Both 默认取前排（近战）攻击力。
    /// </summary>
    public static int GetAttack(Card card)
    {
        if (card == null || card.cardType != CardType.Unit)
            return 0;

        return card.attackType switch
        {
            AttackType.Both => card.frontAttack,
            _ => card.attack
        };
    }

    public static string GetAttackHealthLine(Card card)
    {
        if (card == null || card.cardType != CardType.Unit)
            return string.Empty;

        return $"攻{GetAttack(card)}  血{card.health}";
    }

    public static bool HasDescription(Card card) =>
        !string.IsNullOrWhiteSpace(card?.description);

    public static string GetDescription(Card card) =>
        card?.description ?? string.Empty;

    public static string GetAttackTypeLabel(AttackType attackType) =>
        attackType switch
        {
            AttackType.Melee => "近战",
            AttackType.Ranged => "远程",
            AttackType.Both => "近战/远程",
            _ => "未知"
        };

    public static string GetTypeLabel(Card card)
    {
        if (card == null)
            return string.Empty;

        return card.cardType == CardType.Unit ? "随从" : "法术";
    }

    public static string GetStatsDetail(Card card)
    {
        if (card == null || card.cardType != CardType.Unit)
            return $"{card?.cost ?? 0} 费";

        if (card.attackType == AttackType.Both)
            return $"前排 {card.frontAttack} 攻 / 后排 {card.backAttack} 攻\n生命 {card.health}";

        return $"攻击 {card.attack} · 生命 {card.health}";
    }

    public static string GetLiveStatsDetail(Unit unit)
    {
        if (unit?.card == null)
            return string.Empty;

        Card card = unit.card;
        var sb = new StringBuilder();
        sb.AppendLine($"当前 {unit.currentAttack} 攻 / {unit.currentHealth} 血");

        if (card.attackType == AttackType.Both)
            sb.AppendLine($"基础：前 {card.frontAttack} / 后 {card.backAttack} · 血 {card.health}");
        else
            sb.AppendLine($"基础：{card.attack} 攻 / {card.health} 血");

        if (unit.attackBonus != 0)
            sb.Append($"强化加成：{(unit.attackBonus > 0 ? "+" : "")}{unit.attackBonus}");

        return sb.ToString().TrimEnd();
    }

    public static string GetEffectSummary(Card card)
    {
        if (card == null)
            return string.Empty;

        if (HasDescription(card))
            return GetDescription(card);

        if (card.effects == null || card.effects.Count == 0)
            return card.cardType == CardType.Unit ? "无特殊效果" : "特殊效果";

        var parts = new List<string>();
        foreach (SpellEffect effect in card.effects)
        {
            parts.Add(effect switch
            {
                MoveEffect => "移动一个我方随从到任意位置",
                SummonEffect summon => $"召唤 {summon.count} 个{(summon.unitToSummon != null ? summon.unitToSummon.name : "随从")}",
                DrawEffect draw => $"抽 {draw.drawCount} 张牌",
                KnockbackEffect => "令一个敌方随从后退一格",
                HealEffect heal => $"治疗 {heal.amount} 点生命",
                EmpowerEffect empower => $"使任意随从获得 +{empower.amount} 攻击力",
                _ => "特殊效果"
            });
        }

        return string.Join("\n", parts);
    }

    public static string GetTooltipBody(Card card, Unit liveUnit = null)
    {
        if (card == null)
            return string.Empty;

        var sb = new StringBuilder();
        string effect = GetEffectSummary(card);
        if (!string.IsNullOrWhiteSpace(effect))
            sb.Append(effect);

        if (card.cardType == CardType.Unit && card.baseReviveCounter > 0)
        {
            if (sb.Length > 0)
                sb.AppendLine().AppendLine();
            sb.Append($"复活倒计时：{card.baseReviveCounter} 回合");
        }

        if (liveUnit != null && liveUnit.justSummoned)
        {
            if (sb.Length > 0)
                sb.AppendLine().AppendLine();
            sb.Append("本回合刚被召唤，暂不行动");
        }

        return sb.ToString().TrimEnd();
    }
}
