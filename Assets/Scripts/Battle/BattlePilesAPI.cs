using System.Collections.Generic;

public partial class BattleManager
{
    public BattleStateSnapshot GetBattleState()
    {
        return new BattleStateSnapshot(
            new List<GraveyardEntry>(graveyard.entries),
            graveyard.capacity,
            new List<Card>(discardPile.cards),
            new List<Card>(drawPile));
    }

    public void ShuffleDiscardIntoDraw()
    {
        ShuffleDiscardIntoDrawPile();
        SyncPilesView();
    }
}
