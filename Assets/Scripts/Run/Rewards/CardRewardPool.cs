using System.Collections.Generic;

public static class CardRewardPool
{
    public static List<string> DrawChoices(int count, int seed, List<string> exclude = null)
    {
        return CardPoolRegistry.DrawWeighted(count, seed, exclude);
    }

    public static string GetDisplayName(string cardId)
    {
        try
        {
            Card card = CardRegistry.Clone(cardId);
            return card?.name ?? cardId;
        }
        catch
        {
            return cardId;
        }
    }
}
