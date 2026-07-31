using System.Collections.Generic;
using System.Linq;

public class MapGraph
{
    public readonly List<MapNode> nodes = new List<MapNode>();
    public int startNodeId = -1;
    public int bossNodeId = -1;

    public MapNode GetNode(int id)
    {
        foreach (MapNode node in nodes)
        {
            if (node.id == id)
                return node;
        }

        return null;
    }

    public void AddEdge(MapNode from, MapNode to)
    {
        if (!from.nextNodeIds.Contains(to.id))
            from.nextNodeIds.Add(to.id);
        if (!to.prevNodeIds.Contains(from.id))
            to.prevNodeIds.Add(from.id);
    }

    public void InitializeNavigation(int currentNodeId)
    {
        foreach (MapNode node in nodes)
        {
            node.isCleared = false;
            node.isAvailable = false;
            node.isLocked = false;
        }

        if (currentNodeId < 0)
        {
            MapNode start = GetNode(startNodeId);
            if (start != null)
                start.isAvailable = true;
            return;
        }

        MapNode current = GetNode(currentNodeId);
        if (current == null)
            return;

        current.isCleared = true;
        current.isAvailable = false;

        foreach (int nextId in current.nextNodeIds)
        {
            MapNode next = GetNode(nextId);
            if (next != null && !next.isLocked)
                next.isAvailable = true;
        }
    }

    public void CompleteNode(int nodeId)
    {
        MapNode node = GetNode(nodeId);
        if (node == null)
            return;

        node.isCleared = true;
        node.isAvailable = false;

        foreach (int prevId in node.prevNodeIds)
        {
            MapNode parent = GetNode(prevId);
            if (parent == null || parent.nextNodeIds.Count != 2)
                continue;

            foreach (int siblingId in parent.nextNodeIds)
            {
                if (siblingId == nodeId)
                    continue;

                LockBranchFrom(siblingId);
            }
        }

        UnlockSuccessors(node);
    }

    private static bool IsConvergenceNode(MapNode node) => node.prevNodeIds.Count > 1;

    private void UnlockSuccessors(MapNode node)
    {
        foreach (int nextId in node.nextNodeIds)
            TryUnlockSuccessor(GetNode(nextId));
    }

    private void TryUnlockSuccessor(MapNode next)
    {
        if (next == null)
            return;

        if (IsConvergenceNode(next))
            next.isLocked = false;

        if (next.isLocked)
            return;

        if (next.isCleared)
        {
            UnlockSuccessors(next);
            return;
        }

        next.isAvailable = true;
    }

    private void LockBranchFrom(int nodeId)
    {
        MapNode node = GetNode(nodeId);
        if (node == null || node.isCleared)
            return;

        if (IsConvergenceNode(node))
            return;

        node.isLocked = true;
        node.isAvailable = false;
        foreach (int nextId in node.nextNodeIds)
            LockBranchFrom(nextId);
    }

    public bool Validate(out string error)
    {
        foreach (MapNode node in nodes)
        {
            if (node.nextNodeIds.Count > 2)
            {
                error = $"Node {node.id} has {node.nextNodeIds.Count} successors.";
                return false;
            }
        }

        if (startNodeId < 0 || GetNode(startNodeId) == null)
        {
            error = "Missing start node.";
            return false;
        }

        if (bossNodeId < 0 || GetNode(bossNodeId) == null)
        {
            error = "Missing boss node.";
            return false;
        }

        MapNode start = GetNode(startNodeId);
        if (start.type != MapNodeType.Battle)
        {
            error = "Start node must be Battle.";
            return false;
        }

        error = null;
        return true;
    }

    public int CountBattles()
    {
        return nodes.Count(n => n.IsCombatNode && n.type != MapNodeType.Boss);
    }
}
