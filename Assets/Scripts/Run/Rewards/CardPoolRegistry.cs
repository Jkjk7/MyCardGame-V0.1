using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class CardPoolEntryData
{
    public string id;
}

[Serializable]
public class CardPoolFileData
{
    public CardPoolEntryData[] cards;
}

/// <summary>
/// 章节卡池：列表只决定「本章可出哪些牌」。
/// 稀有度 / 价格 / 选卡权重一律以 Card.rarity（player_cards.json）为准。
/// </summary>
public static class CardPoolRegistry
{
    private static List<string> orderedIds;
    private static bool loaded;

    public static CardRarity GetRarity(string cardId)
    {
        try
        {
            return CardRegistry.Get(cardId).rarity;
        }
        catch
        {
            return CardRarity.Common;
        }
    }

    public static int GetPrice(string cardId) =>
        ShopPriceTable.GetPriceFromRarity(GetRarity(cardId));

    public static string GetRarityLabel(string cardId)
    {
        CardRarity rarity = GetRarity(cardId);
        bool isUnit = IsUnitCard(cardId);
        return ShopPriceTable.GetCardRarityLabel(rarity, isUnit);
    }

    /// <summary>奖励/商店抽取用权重：稀有度越高权重越低。</summary>
    public static int GetDrawWeight(string cardId) =>
        ShopPriceTable.GetDrawWeightFromRarity(GetRarity(cardId));

    public static List<string> GetAllIds()
    {
        EnsureLoaded();
        return new List<string>(orderedIds);
    }

    public static List<string> DrawWeighted(int count, int seed, List<string> exclude = null)
    {
        EnsureLoaded();
        var rng = new System.Random(seed);
        var result = new List<string>();
        var entries = new List<(string id, int weight)>();

        foreach (string id in orderedIds)
        {
            if (exclude != null && exclude.Contains(id))
                continue;

            entries.Add((id, GetDrawWeight(id)));
        }

        while (result.Count < count && entries.Count > 0)
        {
            string picked = WeightedPick(entries, rng);
            if (picked == null)
                break;

            result.Add(picked);
            entries.RemoveAll(entry => entry.id == picked);
        }

        return result;
    }

    private static string WeightedPick(List<(string id, int weight)> pool, System.Random rng)
    {
        int total = 0;
        foreach ((string _, int weight) in pool)
            total += Mathf.Max(1, weight);

        if (total <= 0)
            return null;

        int roll = rng.Next(total);
        int acc = 0;
        foreach ((string id, int weight) in pool)
        {
            acc += Mathf.Max(1, weight);
            if (roll < acc)
                return id;
        }

        return pool[pool.Count - 1].id;
    }

    private static bool IsUnitCard(string cardId)
    {
        try
        {
            Card card = CardRegistry.Clone(cardId);
            return card != null && card.cardType == CardType.Unit;
        }
        catch
        {
            return false;
        }
    }

    private static void EnsureLoaded()
    {
        if (loaded)
            return;

        orderedIds = new List<string>();

        TextAsset asset = Resources.Load<TextAsset>(ChapterPaths.CardPool);
        if (asset != null)
        {
            CardPoolFileData data = JsonUtility.FromJson<CardPoolFileData>(asset.text);
            if (data?.cards != null)
            {
                foreach (CardPoolEntryData entry in data.cards)
                {
                    if (string.IsNullOrEmpty(entry.id))
                        continue;

                    if (!orderedIds.Contains(entry.id))
                        orderedIds.Add(entry.id);
                }
            }
        }

        if (orderedIds.Count == 0)
            LoadFallbackFromPlayerCards();

        loaded = true;
    }

    private static void LoadFallbackFromPlayerCards()
    {
        foreach (string id in CardRegistry.GetIdsByFaction(CardFaction.Player))
        {
            try
            {
                Card card = CardRegistry.Get(id);
                if (card.isDerivedToken)
                    continue;
                orderedIds.Add(id);
            }
            catch
            {
                // skip
            }
        }
    }
}
