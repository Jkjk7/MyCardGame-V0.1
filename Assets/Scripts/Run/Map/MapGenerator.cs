using System;
using System.Collections.Generic;

public static class MapGenerator
{
    private static readonly MapNodeType[] RewardTypes =
    {
        MapNodeType.Campfire,
        MapNodeType.Shop,
        MapNodeType.Event
    };

    public static MapGraph Generate(ChapterDefinition config, int seed)
    {
        for (int attempt = 0; attempt < 32; attempt++)
        {
            var rng = new Random(seed + attempt);
            MapGraph graph = TryGenerate(config, rng);
            if (graph != null)
                return graph;
        }

        return TryGenerate(config, new Random(seed));
    }

    private static MapGraph TryGenerate(ChapterDefinition config, Random rng)
    {
        List<MapNodeType> mainlineTypes = BuildMainlineTypes(config, rng);
        if (mainlineTypes == null)
            return null;

        var graph = new MapGraph();
        var mainlineNodes = new List<MapNode>();
        int nextId = 0;

        for (int i = 0; i < mainlineTypes.Count; i++)
        {
            var node = new MapNode
            {
                id = nextId++,
                layer = i,
                type = mainlineTypes[i],
                lane = 0,
                isOnMainline = true
            };
            mainlineNodes.Add(node);
            graph.nodes.Add(node);
        }

        graph.startNodeId = mainlineNodes[0].id;
        graph.bossNodeId = mainlineNodes[mainlineNodes.Count - 1].id;

        for (int i = 0; i < mainlineNodes.Count - 1; i++)
            graph.AddEdge(mainlineNodes[i], mainlineNodes[i + 1]);

        int forkCount = rng.Next(config.minForkCount, config.maxForkCount + 1);
        var usedIndices = new HashSet<int>();
        for (int f = 0; f < forkCount; f++)
        {
            int attempts = 0;
            while (attempts < 20)
            {
                int index = rng.Next(1, mainlineNodes.Count - 2);
                if (usedIndices.Add(index))
                {
                    int forkDepth = rng.Next(1, 3);
                    ForkInsert.Apply(graph, mainlineNodes, index, forkDepth, rng, ref nextId);
                    break;
                }

                attempts++;
            }
        }

        AssignLayers(graph);
        if (!graph.Validate(out _))
            return null;

        if (HasAdjacentSameRewardType(graph))
            return null;

        MapNode start = graph.GetNode(graph.startNodeId);
        if (start == null || start.type != MapNodeType.Battle)
            return null;

        MapNode boss = graph.GetNode(graph.bossNodeId);
        if (boss == null)
            return null;

        bool hasMainlineCampfireBeforeBoss = false;
        foreach (int prevId in boss.prevNodeIds)
        {
            MapNode prev = graph.GetNode(prevId);
            if (prev != null && prev.isOnMainline && prev.type == MapNodeType.Campfire)
            {
                hasMainlineCampfireBeforeBoss = true;
                break;
            }
        }

        if (!hasMainlineCampfireBeforeBoss)
            return null;

        return graph;
    }

    private static List<MapNodeType> BuildMainlineTypes(ChapterDefinition config, Random rng)
    {
        int length = config.mainlineLength;
        if (length < 4)
            length = 4;

        var types = new List<MapNodeType>(length);
        types.Add(MapNodeType.Battle);

        int battleCount = 1;
        int rewardCount = 0;
        MapNodeType? lastType = MapNodeType.Battle;
        int consecutive = 1;

        for (int i = 1; i < length - 1; i++)
        {
            bool needBattle = battleCount < config.minBattles - 1;
            bool needReward = rewardCount < config.minRewardNodes;
            bool atBattleCap = battleCount >= config.maxBattles - 1;
            bool atRewardCap = rewardCount >= config.maxRewardNodes;

            MapNodeType chosen;
            if (needBattle && (!needReward || rng.NextDouble() < 0.55))
                chosen = MapNodeType.Battle;
            else if (needReward && !atRewardCap)
                chosen = PickRewardType(rng);
            else if (atBattleCap)
                chosen = PickRewardType(rng);
            else if (atRewardCap)
                chosen = MapNodeType.Battle;
            else
                chosen = rng.NextDouble() < 0.5 ? MapNodeType.Battle : PickRewardType(rng);

            if (lastType == chosen)
            {
                consecutive++;
                if (consecutive > config.maxConsecutiveSameType)
                {
                    chosen = chosen == MapNodeType.Battle
                        ? PickRewardType(rng, lastType)
                        : MapNodeType.Battle;
                    consecutive = 1;
                }
            }
            else
            {
                consecutive = 1;
            }

            if (chosen == MapNodeType.Battle)
                battleCount++;
            else
                rewardCount++;

            types.Add(chosen);
            lastType = chosen;
        }

        // Boss 前一层强制篝火（休息后进 Boss）
        ForceCampfireBeforeBoss(types, ref battleCount, ref rewardCount);

        types.Add(MapNodeType.Boss);

        if (battleCount < config.minBattles - 1 || rewardCount < config.minRewardNodes)
            return null;

        return types;
    }

    /// <summary>
    /// 将主线倒数第二格（Boss 正前方）设为篝火，并避免与前一格同为篝火。
    /// </summary>
    private static void ForceCampfireBeforeBoss(
        List<MapNodeType> types,
        ref int battleCount,
        ref int rewardCount)
    {
        int preBossIdx = types.Count - 1;
        if (preBossIdx < 1)
            return;

        MapNodeType old = types[preBossIdx];
        if (old != MapNodeType.Campfire)
        {
            if (old == MapNodeType.Battle)
                battleCount--;
            else
                rewardCount--;

            types[preBossIdx] = MapNodeType.Campfire;
            rewardCount++;
        }

        int beforeCamp = preBossIdx - 1;
        if (beforeCamp >= 1 && types[beforeCamp] == MapNodeType.Campfire)
            types[beforeCamp] = MapNodeType.Shop;
    }

    private static MapNodeType PickRewardType(Random rng, MapNodeType? exclude = null)
    {
        MapNodeType chosen = RewardTypes[rng.Next(RewardTypes.Length)];
        int guard = 0;
        while (exclude.HasValue && chosen == exclude.Value && guard++ < 8)
            chosen = RewardTypes[rng.Next(RewardTypes.Length)];
        return chosen;
    }

    private static bool HasAdjacentSameRewardType(MapGraph graph)
    {
        foreach (MapNode node in graph.nodes)
        {
            if (!node.IsRewardNode)
                continue;

            foreach (int nextId in node.nextNodeIds)
            {
                MapNode next = graph.GetNode(nextId);
                if (next != null && next.IsRewardNode && next.type == node.type)
                    return true;
            }
        }

        return false;
    }

    private static void AssignLayers(MapGraph graph)
    {
        MapNode start = graph.GetNode(graph.startNodeId);
        if (start == null)
            return;

        var queue = new Queue<MapNode>();
        var visited = new HashSet<int>();
        start.layer = 0;
        queue.Enqueue(start);
        visited.Add(start.id);

        while (queue.Count > 0)
        {
            MapNode node = queue.Dequeue();
            foreach (int nextId in node.nextNodeIds)
            {
                MapNode next = graph.GetNode(nextId);
                if (next == null || visited.Contains(next.id))
                    continue;

                next.layer = node.layer + 1;
                visited.Add(next.id);
                queue.Enqueue(next);
            }
        }
    }
}
