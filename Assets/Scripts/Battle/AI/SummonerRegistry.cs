using System.Collections.Generic;

public static class SummonerRegistry
{
    private static readonly Dictionary<string, SummonerDefinition> db = new();

    static SummonerRegistry() => RegisterAll();

    public static SummonerDefinition Get(string id)
    {
        if (!db.TryGetValue(id, out SummonerDefinition def))
            throw new System.Exception($"[SummonerRegistry] 找不到召唤者 ID: {id}");
        return def;
    }

    private static void Register(SummonerDefinition def)
    {
        if (db.ContainsKey(def.summonerId))
            throw new System.Exception($"[SummonerRegistry] 重复注册 ID: {def.summonerId}");
        db[def.summonerId] = def;
    }

    private static void RegisterAll()
    {
        Register(CreateEvilTreeSummoner());
        Register(CreateGoblinNestSummoner());
        Register(CreateGoblinBigNestSummoner());
    }

    private static SummonerDefinition CreateEvilTreeSummoner()
    {
        return new SummonerDefinition
        {
            summonerId = "summoner_evil_tree",
            displayName = "邪恶大树",
            maxUnitsOnField = 4,
            warningTurnsAhead = 1,
            repeatPenalty = 0.25f,
            varietyBonus = 1.6f,
            passiveIds = new List<string> { "evil_tree_terrain" },
            dangerPhase = new DangerPhase
            {
                cycleLength = 3,
                warningAtTurn = 2,
                triggerAtTurn = 3,
                warningMessage = "⚠ 大树根系蠢动，下回合将爆发全场缠绕并召唤强援！",
                effectId = DangerEffectIds.TreeRootBurst
            },
            phase2DangerPhase = new DangerPhase
            {
                cycleLength = 2,
                warningAtTurn = 1,
                triggerAtTurn = 2,
                warningMessage = "⚠ 大树狂怒！下回合根系爆发！",
                effectId = DangerEffectIds.TreeRootBurst
            },
            actionPool = new List<SummonerActionDef>
            {
                new SummonerActionDef
                {
                    actionId = "summon_branch",
                    actionType = SummonerActionType.Summon,
                    cardId = "enemy_evil_branch",
                    baseWeight = 1f
                },
                new SummonerActionDef
                {
                    actionId = "summon_root",
                    actionType = SummonerActionType.Summon,
                    cardId = "enemy_evil_root",
                    baseWeight = 1f
                },
                new SummonerActionDef
                {
                    actionId = "cast_growth",
                    actionType = SummonerActionType.Ability,
                    abilityId = "boss_growth",
                    baseWeight = 1.1f
                }
            }
        };
    }

    private static SummonerDefinition CreateGoblinNestSummoner()
    {
        return new SummonerDefinition
        {
            summonerId = "summoner_goblin_nest",
            displayName = "哥布林巢穴",
            maxUnitsOnField = 3,
            warningTurnsAhead = 1,
            repeatPenalty = 0.3f,
            varietyBonus = 1.5f,
            dangerPhase = new DangerPhase
            {
                cycleLength = 4,
                warningAtTurn = 3,
                triggerAtTurn = 4,
                warningMessage = "⚠ 哥布林首领正在怒吼，下回合所有哥布林将获得强化！",
                effectId = DangerEffectIds.GoblinWarcry
            },
            actionPool = new List<SummonerActionDef>
            {
                new SummonerActionDef
                {
                    actionId = "summon_goblin_warrior",
                    actionType = SummonerActionType.Summon,
                    cardId = "enemy_goblin_warrior",
                    summonCount = 1,
                    baseWeight = 1f
                },
                new SummonerActionDef
                {
                    actionId = "summon_goblin_archers",
                    actionType = SummonerActionType.Summon,
                    cardId = "enemy_goblin_archer",
                    summonCount = 2,
                    baseWeight = 1f
                }
            }
        };
    }

    private static SummonerDefinition CreateGoblinBigNestSummoner()
    {
        return new SummonerDefinition
        {
            summonerId = "summoner_goblin_big_nest",
            displayName = "哥布林大巢穴",
            maxUnitsOnField = 4,
            warningTurnsAhead = 1,
            repeatPenalty = 0.3f,
            varietyBonus = 1.5f,
            dangerPhase = new DangerPhase
            {
                cycleLength = 3,
                warningAtTurn = 2,
                triggerAtTurn = 3,
                warningMessage = "⚠ 哥布林首领狂暴，下回合所有哥布林将获得强化！",
                effectId = DangerEffectIds.GoblinWarcry
            },
            actionPool = new List<SummonerActionDef>
            {
                new SummonerActionDef
                {
                    actionId = "summon_goblin_elite_warrior",
                    actionType = SummonerActionType.Summon,
                    cardId = "enemy_goblin_elite_warrior",
                    summonCount = 1,
                    baseWeight = 1f
                },
                new SummonerActionDef
                {
                    actionId = "summon_goblin_archers",
                    actionType = SummonerActionType.Summon,
                    cardId = "enemy_goblin_archer",
                    summonCount = 2,
                    baseWeight = 1f
                }
            }
        };
    }
}
