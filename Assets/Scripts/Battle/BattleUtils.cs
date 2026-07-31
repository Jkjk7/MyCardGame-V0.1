using System.Collections.Generic;
using UnityEngine;

public static class BattleUtils
{
    public static string FormatPos(Vector2Int pos) => $"({pos.x},{pos.y})";

    public static string FormatPosList(List<Vector2Int> positions)
    {
        if (positions.Count == 0)
            return "无";

        var parts = new List<string>();
        foreach (Vector2Int pos in positions)
            parts.Add(FormatPos(pos));
        return string.Join(", ", parts);
    }

    public static string FormatHand(List<Card> hand)
    {
        if (hand.Count == 0)
            return "手牌: 空";

        var parts = new List<string>();
        for (int i = 0; i < hand.Count; i++)
            parts.Add($"[{i}]{hand[i].name}({hand[i].cost}费)");
        return "手牌: " + string.Join(" ", parts);
    }

    public static Card CloneCard(Card source) => source.Clone();

    /// <summary>
    /// 从场上/墓地随从生成一张重置为原始状态的卡牌（用于进入弃牌堆等容器）。
    /// </summary>
    public static Card CreateFreshCardFromUnit(Unit unit)
    {
        return CloneCard(unit.card);
    }

    /// <summary>
    /// 将随从重置为原始状态（新建实例，不保留场上战斗数据）。
    /// </summary>
    public static Unit CreateFreshUnit(Unit unit, Vector2Int gridPosition, bool isPlayerSide)
    {
        return new Unit(CloneCard(unit.card), gridPosition, isPlayerSide);
    }

    public static Vector2Int PickRandom(List<Vector2Int> options, System.Random rng)
    {
        return options[rng.Next(options.Count)];
    }

    public static void Shuffle<T>(List<T> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    public static bool TryParseInt(string text, out int value) => int.TryParse(text, out value);
}
