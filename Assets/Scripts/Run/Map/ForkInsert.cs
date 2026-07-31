using System;
using System.Collections.Generic;

public static class ForkInsert
{
    private static readonly MapNodeType[] RewardTypes =
    {
        MapNodeType.Campfire,
        MapNodeType.Shop,
        MapNodeType.Event
    };

    public static void Apply(
        MapGraph graph,
        List<MapNode> mainlineNodes,
        int mergeIndex,
        int forkDepth,
        Random rng,
        ref int nextId)
    {
        if (mergeIndex < 0 || mergeIndex >= mainlineNodes.Count - 1)
            return;

        MapNode prev = mainlineNodes[mergeIndex];
        MapNode merge = mainlineNodes[mergeIndex + 1];

        prev.nextNodeIds.Remove(merge.id);
        merge.prevNodeIds.Remove(prev.id);

        MapNodeType? mergeExclude = merge.IsRewardNode ? merge.type : (MapNodeType?)null;
        MapNodeType typeA = PickRewardType(rng, mergeExclude);
        MapNodeType typeB = PickRewardType(rng, typeA, mergeExclude);

        var forkA = CreateNode(ref nextId, typeA, 0, false);
        var forkB = CreateNode(ref nextId, typeB, 1, false);
        graph.nodes.Add(forkA);
        graph.nodes.Add(forkB);
        graph.AddEdge(prev, forkA);
        graph.AddEdge(prev, forkB);

        if (forkDepth <= 1)
        {
            graph.AddEdge(forkA, merge);
            graph.AddEdge(forkB, merge);
            return;
        }

        MapNodeType typeA2 = PickRewardType(rng, typeA);
        MapNodeType typeB2 = PickRewardType(rng, typeB);
        var forkA2 = CreateNode(ref nextId, typeA2, 0, false);
        var forkB2 = CreateNode(ref nextId, typeB2, 1, false);
        graph.nodes.Add(forkA2);
        graph.nodes.Add(forkB2);
        graph.AddEdge(forkA, forkA2);
        graph.AddEdge(forkB, forkB2);
        graph.AddEdge(forkA2, merge);
        graph.AddEdge(forkB2, merge);
    }

    private static MapNode CreateNode(ref int nextId, MapNodeType type, int lane, bool onMainline)
    {
        return new MapNode
        {
            id = nextId++,
            type = type,
            lane = lane,
            isOnMainline = onMainline
        };
    }

    private static MapNodeType PickRewardType(Random rng, params MapNodeType?[] excludes)
    {
        MapNodeType chosen = RewardTypes[rng.Next(RewardTypes.Length)];
        int guard = 0;
        while (ShouldExclude(chosen, excludes) && guard++ < 12)
            chosen = RewardTypes[rng.Next(RewardTypes.Length)];
        return chosen;
    }

    private static bool ShouldExclude(MapNodeType chosen, MapNodeType?[] excludes)
    {
        if (excludes == null)
            return false;

        foreach (MapNodeType? exclude in excludes)
        {
            if (exclude.HasValue && chosen == exclude.Value)
                return true;
        }

        return false;
    }
}
