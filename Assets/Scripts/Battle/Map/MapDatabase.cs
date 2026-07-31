using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BattleMapListFile
{
    public string defaultMapId;
    public BattleMapEntryData[] maps;
}

[Serializable]
public class BattleMapEntryData
{
    public string mapId;
    public string displayName;
    public string summonerId;
    public int boardRows;
    public int boardCols;
    public bool isBossMap;
    public string difficulty;
    public int summonerHp;
}

public static class MapDatabase
{
    private const string ResourcePath = "Battle/maps";

    public static void Load(
        out Dictionary<string, BattleMapConfig> maps,
        out List<string> combatMapIds,
        out string defaultMapId)
    {
        TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
        if (asset == null)
            throw new Exception($"[MapDatabase] 找不到地图数据: Resources/{ResourcePath}.json");

        BattleMapListFile file = JsonUtility.FromJson<BattleMapListFile>(asset.text);
        if (file?.maps == null || file.maps.Length == 0)
            throw new Exception("[MapDatabase] maps.json 为空");

        maps = new Dictionary<string, BattleMapConfig>();
        combatMapIds = new List<string>();

        foreach (BattleMapEntryData entry in file.maps)
        {
            if (string.IsNullOrWhiteSpace(entry.mapId))
                continue;

            var config = new BattleMapConfig
            {
                mapId = entry.mapId,
                displayName = entry.displayName,
                summonerId = entry.summonerId,
                isBossMap = entry.isBossMap,
                difficulty = string.IsNullOrWhiteSpace(entry.difficulty)
                    ? MapDifficulty.Medium
                    : entry.difficulty,
                boardRows = entry.boardRows > 0 ? entry.boardRows : Board.DefaultRowsPerSide,
                boardCols = entry.boardCols > 0 ? entry.boardCols : Board.DefaultCols,
                summonerHp = entry.summonerHp > 0 ? entry.summonerHp : 100
            };

            if (maps.ContainsKey(config.mapId))
                throw new Exception($"[MapDatabase] 重复地图 ID: {config.mapId}");

            maps[config.mapId] = config;
            if (!config.isBossMap)
                combatMapIds.Add(config.mapId);
        }

        defaultMapId = string.IsNullOrWhiteSpace(file.defaultMapId)
            ? file.maps[0].mapId
            : file.defaultMapId;

        if (!maps.ContainsKey(defaultMapId))
            throw new Exception($"[MapDatabase] defaultMapId 不存在: {defaultMapId}");
    }
}
