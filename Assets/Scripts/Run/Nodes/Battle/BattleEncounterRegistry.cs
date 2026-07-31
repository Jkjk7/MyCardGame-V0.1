public static class BattleEncounterRegistry
{
    public static BattleSetup CreateSetup(MapNode node, ChapterDefinition chapter, int seed)
    {
        if (node.type == MapNodeType.Boss)
        {
            return new BattleSetup
            {
                mapId = chapter.bossMapId,
                isBoss = true,
                mapNodeId = node.id,
                goldConfig = GoldRewardConfig.BossBattle
            };
        }

        var rng = new System.Random(seed + node.id * 17);
        int upcomingBattleIndex = RunManager.Instance.CurrentRun.completedCombatCount + 1;
        return new BattleSetup
        {
            mapId = MapRegistry.PickCombatMapForBattleIndex(upcomingBattleIndex, rng),
            isBoss = false,
            mapNodeId = node.id,
            goldConfig = GoldRewardConfig.NormalBattle
        };
    }
}
