using System.Collections.Generic;

public static class CardRegistry
{
    private static readonly Dictionary<string, Card> db = new();
    private static bool loaded;

    static CardRegistry() => EnsureLoaded();

    public static Card Get(string id)
    {
        EnsureLoaded();
        if (!db.TryGetValue(id, out Card card))
            throw new System.Exception($"[CardRegistry] 找不到卡牌 ID: {id}");
        return card;
    }

    public static Card Clone(string id) => Get(id).Clone();

    /// <summary>返回指定阵营的全部卡牌 ID（我方图鉴、敌方召唤池筛选等可用）。</summary>
    public static List<string> GetIdsByFaction(CardFaction faction)
    {
        EnsureLoaded();
        var result = new List<string>();
        foreach (KeyValuePair<string, Card> entry in db)
        {
            if (entry.Value.faction == faction)
                result.Add(entry.Key);
        }

        return result;
    }

    /// <summary>返回指定阵营且指定稀有度的卡牌 ID（稀有度仅对我方卡牌有意义）。</summary>
    public static List<string> GetIdsByRarity(CardRarity rarity, CardFaction faction = CardFaction.Player)
    {
        EnsureLoaded();
        var result = new List<string>();
        foreach (KeyValuePair<string, Card> entry in db)
        {
            if (entry.Value.faction == faction && entry.Value.rarity == rarity)
                result.Add(entry.Key);
        }

        return result;
    }

    private static void EnsureLoaded()
    {
        if (loaded)
            return;

        db.Clear();
        foreach (KeyValuePair<string, Card> entry in CardDatabase.LoadAll())
            db[entry.Key] = entry.Value;
        loaded = true;
    }
}
