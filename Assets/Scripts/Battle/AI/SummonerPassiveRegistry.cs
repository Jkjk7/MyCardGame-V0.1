using System.Collections.Generic;

public static class SummonerPassiveRegistry
{
    private static readonly Dictionary<string, SummonerPassive> db = new();

    static SummonerPassiveRegistry() => RegisterAll();

    public static SummonerPassive Get(string id)
    {
        if (!db.TryGetValue(id, out SummonerPassive passive))
            throw new System.Exception($"[SummonerPassiveRegistry] 找不到被动 ID: {id}");
        return passive;
    }

    private static void Register(SummonerPassive passive)
    {
        if (db.ContainsKey(passive.passiveId))
            throw new System.Exception($"[SummonerPassiveRegistry] 重复注册 ID: {passive.passiveId}");
        db[passive.passiveId] = passive;
    }

    private static void RegisterAll()
    {
        Register(new EvilTreeTerrainPassive());
    }
}
