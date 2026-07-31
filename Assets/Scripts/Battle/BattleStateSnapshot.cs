using System.Collections.Generic;

public readonly struct BattleStateSnapshot
{
    public IReadOnlyList<GraveyardEntry> GraveyardEntries { get; }
    public int GraveyardCapacity { get; }
    public IReadOnlyList<Card> DiscardCards { get; }
    public IReadOnlyList<Card> DrawPileCards { get; }

    public BattleStateSnapshot(
        IReadOnlyList<GraveyardEntry> graveyardEntries,
        int graveyardCapacity,
        IReadOnlyList<Card> discardCards,
        IReadOnlyList<Card> drawPileCards)
    {
        GraveyardEntries = graveyardEntries;
        GraveyardCapacity = graveyardCapacity;
        DiscardCards = discardCards;
        DrawPileCards = drawPileCards;
    }
}
