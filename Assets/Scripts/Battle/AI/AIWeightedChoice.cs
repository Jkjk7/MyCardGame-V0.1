using System;
using System.Collections.Generic;

public static class AIWeightedChoice
{
    public static T Choose<T>(IList<T> items, Func<T, float> scoreSelector, Random rng)
    {
        if (items == null || items.Count == 0)
            return default;

        if (items.Count == 1)
            return items[0];

        float totalScore = 0f;
        var scores = new float[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            scores[i] = Math.Max(scoreSelector(items[i]), 0f);
            totalScore += scores[i];
        }

        if (totalScore <= 0f)
            return items[rng.Next(items.Count)];

        float roll = (float)(rng.NextDouble() * totalScore);
        float cumulative = 0f;
        for (int i = 0; i < items.Count; i++)
        {
            cumulative += scores[i];
            if (roll <= cumulative)
                return items[i];
        }

        return items[items.Count - 1];
    }

    public static EnemyAction ChooseAction(IList<EnemyAction> actions, Random rng)
    {
        return Choose(actions, action => action.score, rng);
    }
}
