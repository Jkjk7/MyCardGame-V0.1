public class BattleResult
{
    public bool won;
    public bool isBossVictory;
    public int remainingHp;
    public int goldEarned;
    public int remainingMinionsAtWin;
    public string cardPickedId;
    public bool skippedCardPick;
}

public class BattleSetup
{
    public string mapId;
    public bool isBoss;
    public int mapNodeId;
    public GoldRewardConfig goldConfig;
}
