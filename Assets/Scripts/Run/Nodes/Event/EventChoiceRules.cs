public static class EventChoiceRules
{
    public static bool CanChoose(EventChoiceData choice, RunState run)
    {
        if (choice == null || run == null)
            return false;

        if (choice.effects == null || choice.effects.Count == 0)
            return true;

        int goldCost = 0;
        foreach (EventEffectData effect in choice.effects)
        {
            if (effect == null)
                continue;

            switch (effect.type)
            {
                case "LoseGold":
                    goldCost += effect.value;
                    break;
                case "RemoveCard":
                    if (run.deckIds.Count == 0)
                        return false;
                    break;
            }
        }

        return run.gold >= goldCost;
    }

    public static string GetButtonLabel(EventChoiceData choice, RunState run)
    {
        if (choice == null)
            return string.Empty;

        if (CanChoose(choice, run))
            return choice.text;

        int goldCost = GetGoldCost(choice);
        if (goldCost > 0 && run.gold < goldCost)
            return $"{choice.text}（金币不足，需 {goldCost}）";

        return $"{choice.text}（条件不足）";
    }

    private static int GetGoldCost(EventChoiceData choice)
    {
        int goldCost = 0;
        if (choice?.effects == null)
            return goldCost;

        foreach (EventEffectData effect in choice.effects)
        {
            if (effect != null && effect.type == "LoseGold")
                goldCost += effect.value;
        }

        return goldCost;
    }
}
