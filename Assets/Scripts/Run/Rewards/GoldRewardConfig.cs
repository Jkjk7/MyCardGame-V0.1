public class GoldRewardConfig
{
    // Tuned with ShopPriceTable rarity prices (Common 50 / Rare 80 / Epic 120).
    // After *2.0 multiplier: one win covers a Common; two wins cover Rare/Epic.
    public int minGold = 25;
    public int maxGold = 55;
    public int penaltyPerMinion = 2;

    public static GoldRewardConfig NormalBattle => new GoldRewardConfig();
    public static GoldRewardConfig BossBattle => new GoldRewardConfig
    {
        minGold = 50,
        maxGold = 90,
        penaltyPerMinion = 3
    };
}
