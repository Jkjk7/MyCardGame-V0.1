using System.Collections.Generic;

/// <summary>
/// 墓地中的条目：卡牌已重置为原始状态，复活计时沿用死亡时刻的值。
/// </summary>
public class GraveyardEntry
{
    public Card card;
    public int reviveCounter;
}

public class Graveyard
{
    public int capacity;
    public List<GraveyardEntry> entries = new List<GraveyardEntry>();

    public Graveyard(int capacity)
    {
        this.capacity = capacity;
    }

    public bool IsFull() => entries.Count >= capacity;

    /// <summary>
    /// 尝试将一个死亡的随从放入墓地。
    /// 卡牌立即重置为原始状态；复活倒计时沿用死亡时刻的 reviveCounter（含 buff 修改）。
    /// 已满时返回 false（调用方据此判断该随从被消耗）。
    /// </summary>
    public bool TryAdd(Unit deadUnit)
    {
        if (IsFull())
            return false;

        entries.Add(new GraveyardEntry
        {
            card = BattleUtils.CreateFreshCardFromUnit(deadUnit),
            reviveCounter = deadUnit.reviveCounter
        });
        return true;
    }

    /// <summary>
    /// 每回合调用一次：所有条目的复活计时递减，归零的移出并返回其卡牌（已是原始状态）。
    /// 调用方负责把返回的 Card 放入弃牌堆。
    /// </summary>
    public List<Card> TickAndCollectRevived()
    {
        var revivedCards = new List<Card>();

        for (int i = entries.Count - 1; i >= 0; i--)
        {
            GraveyardEntry entry = entries[i];
            entry.reviveCounter--;

            if (entry.reviveCounter <= 0)
            {
                entries.RemoveAt(i);
                revivedCards.Add(entry.card);
            }
        }

        return revivedCards;
    }
}
