public static class ShopPriceTable
{
    /// <summary>按卡牌稀有度定价（与 player_cards.json 的 rarity 同步）。</summary>
    public static int GetPriceFromRarity(CardRarity rarity)
    {
        return rarity switch
        {
            CardRarity.Common => 50,
            CardRarity.Rare => 80,
            CardRarity.Epic => 120,
            CardRarity.Legendary => 180,
            _ => 50
        };
    }

    /// <summary>胜利选卡 / 商店上架权重：稀有度越高越难抽到。</summary>
    public static int GetDrawWeightFromRarity(CardRarity rarity)
    {
        return rarity switch
        {
            CardRarity.Common => 10,
            CardRarity.Rare => 5,
            CardRarity.Epic => 2,
            CardRarity.Legendary => 1,
            _ => 10
        };
    }

    public static string GetCardRarityLabel(CardRarity rarity, bool isUnit)
    {
        string rarityName = rarity switch
        {
            CardRarity.Common => "普通",
            CardRarity.Rare => "稀有",
            CardRarity.Epic => "史诗",
            CardRarity.Legendary => "传说",
            _ => "普通"
        };

        return isUnit ? $"{rarityName}随从" : $"{rarityName}法术";
    }

    /// <summary>遗物仍用 weight 定价：weight 越低越贵。</summary>
    private const int RelicPriceBase = 380;

    public static int GetPriceFromWeight(int weight)
    {
        weight = UnityEngine.Mathf.Max(1, weight);
        return UnityEngine.Mathf.RoundToInt(RelicPriceBase / (float)weight);
    }

    public static string GetRelicRarityLabel(int weight) =>
        weight <= 6 ? "稀有遗物" : "普通遗物";
}
