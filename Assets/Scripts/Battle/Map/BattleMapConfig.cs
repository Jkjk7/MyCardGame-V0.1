public class BattleMapConfig
{
    public string mapId;
    public string displayName;
    public string summonerId;
    public bool isBossMap;
    public string difficulty = MapDifficulty.Medium;

    /// <summary>召唤者（敌方本体）生命值。</summary>
    public int summonerHp = 100;

    /// <summary>每方行数，总行数为 boardRows * 2。</summary>
    public int boardRows = Board.DefaultRowsPerSide;

    public int boardCols = Board.DefaultCols;

    public int TotalRows => boardRows * 2;

    public int RowsPerSide => boardRows;
}
