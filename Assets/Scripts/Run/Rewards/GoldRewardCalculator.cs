using System;
using System.Collections.Generic;

public static class GoldRewardCalculator
{
    private const float RewardMultiplier = 2.0f;

    public static int Roll(Board board, GoldRewardConfig config, Random rng)
    {
        if (config == null)
            config = GoldRewardConfig.NormalBattle;

        int remainingMinions = board != null ? board.CountEnemyUnits() : 0;
        var weights = new List<int>();
        var values = new List<int>();

        for (int gold = config.minGold; gold <= config.maxGold; gold++)
        {
            int baseWeight = config.maxGold - gold + 1;
            int effective = Math.Max(0, baseWeight - remainingMinions * config.penaltyPerMinion);
            if (effective <= 0)
                continue;

            values.Add(gold);
            weights.Add(effective);
        }

        if (values.Count == 0)
            return Scale(config.minGold);

        return Scale(WeightedPick(values, weights, rng));
    }

    private static int Scale(int gold) => (int)Math.Round(gold * RewardMultiplier);

    private static int WeightedPick(List<int> values, List<int> weights, Random rng)
    {
        int total = 0;
        foreach (int w in weights)
            total += w;

        int roll = rng.Next(total);
        int acc = 0;
        for (int i = 0; i < values.Count; i++)
        {
            acc += weights[i];
            if (roll < acc)
                return values[i];
        }

        return values[values.Count - 1];
    }
}
