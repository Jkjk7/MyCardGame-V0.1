using System.Collections.Generic;

public static class MapRegistry
{
    private static readonly Dictionary<string, BattleMapConfig> db = new();
    private static readonly List<string> combatMapIds = new();
    private static readonly Dictionary<string, List<string>> combatMapIdsByDifficulty = new();
    private static string defaultMapId;
    private static bool loaded;

    public static string DefaultMapId
    {
        get
        {
            EnsureLoaded();
            return defaultMapId;
        }
    }

    public static BattleMapConfig Get(string id)
    {
        EnsureLoaded();
        if (!db.TryGetValue(id, out BattleMapConfig config))
            throw new System.Exception($"[MapRegistry] 找不到地图 ID: {id}");
        return config;
    }

    public static string PickRandomCombatMap(System.Random rng)
    {
        EnsureLoaded();
        if (combatMapIds.Count == 0)
            return defaultMapId;

        return combatMapIds[rng.Next(combatMapIds.Count)];
    }

    public static string PickCombatMapForBattleIndex(int battleIndex, System.Random rng)
    {
        EnsureLoaded();

        string difficulty = battleIndex <= 2 ? MapDifficulty.Easy : MapDifficulty.Medium;
        if (!combatMapIdsByDifficulty.TryGetValue(difficulty, out List<string> pool) || pool.Count == 0)
            return PickRandomCombatMap(rng);

        return pool[rng.Next(pool.Count)];
    }

    public static string GetBossDisplayName(string bossMapId)
    {
        return Get(bossMapId).displayName;
    }

    private static void EnsureLoaded()
    {
        if (loaded)
            return;

        db.Clear();
        combatMapIds.Clear();
        combatMapIdsByDifficulty.Clear();
        MapDatabase.Load(out Dictionary<string, BattleMapConfig> maps, out List<string> combatIds, out string fallbackId);

        foreach (KeyValuePair<string, BattleMapConfig> entry in maps)
            db[entry.Key] = entry.Value;

        combatMapIds.AddRange(combatIds);
        foreach (string mapId in combatMapIds)
        {
            BattleMapConfig config = db[mapId];
            if (!combatMapIdsByDifficulty.TryGetValue(config.difficulty, out List<string> pool))
            {
                pool = new List<string>();
                combatMapIdsByDifficulty[config.difficulty] = pool;
            }

            pool.Add(mapId);
        }

        if (combatMapIds.Count == 0)
            combatMapIds.Add(fallbackId);

        defaultMapId = fallbackId;
        loaded = true;
    }
}
