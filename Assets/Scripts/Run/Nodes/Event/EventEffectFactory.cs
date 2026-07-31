using UnityEngine;

public static class EventEffectFactory
{
    public static void Apply(EventEffectData effect, RunState run)
    {
        if (effect == null || run == null)
            return;

        switch (effect.type)
        {
            case "Heal":
                run.currentHp = Mathf.Min(run.maxHp, run.currentHp + effect.value);
                break;
            case "Damage":
                run.currentHp = Mathf.Max(0, run.currentHp - effect.value);
                break;
            case "GainGold":
                run.gold += effect.value;
                break;
            case "LoseGold":
                if (run.gold < effect.value)
                    return;
                run.gold -= effect.value;
                break;
            case "AddCard":
                if (!string.IsNullOrEmpty(effect.cardId))
                    run.deckIds.Add(effect.cardId);
                break;
            case "RemoveCard":
                if (run.deckIds.Count > 0)
                    run.deckIds.RemoveAt(run.deckIds.Count - 1);
                break;
        }
    }
}
