using System.Collections.Generic;

public class MapNode
{
    public int id;
    public int layer;
    public MapNodeType type;
    public int lane;
    public bool isOnMainline;
    public readonly List<int> nextNodeIds = new List<int>();
    public readonly List<int> prevNodeIds = new List<int>();
    public bool isCleared;
    public bool isAvailable;
    public bool isLocked;

    public bool IsRewardNode =>
        type == MapNodeType.Campfire || type == MapNodeType.Shop || type == MapNodeType.Event;

    public bool IsCombatNode => type == MapNodeType.Battle || type == MapNodeType.Boss;
}
