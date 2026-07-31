using System.Collections.Generic;

public static class SummonerAbilityRegistry
{
    private static readonly Dictionary<string, SummonerAbility> db = new();

    static SummonerAbilityRegistry() => RegisterAll();

    public static SummonerAbility Get(string id)
    {
        if (!db.TryGetValue(id, out SummonerAbility ability))
            throw new System.Exception($"[SummonerAbilityRegistry] 找不到技能 ID: {id}");
        return ability;
    }

    private static void Register(SummonerAbility ability)
    {
        if (db.ContainsKey(ability.abilityId))
            throw new System.Exception($"[SummonerAbilityRegistry] 重复注册 ID: {ability.abilityId}");
        db[ability.abilityId] = ability;
    }

    private static void RegisterAll()
    {
        Register(new GrowthAbility());
    }
}
