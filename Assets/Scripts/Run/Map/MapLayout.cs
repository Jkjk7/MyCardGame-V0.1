using UnityEngine;

public static class MapLayout
{
    public const float LayerSpacing = 120f;
    public const float ForkSpacing = 140f;

    public static Vector2 GetNodePosition(MapNode node, MapGraph graph)
    {
        float y = -node.layer * LayerSpacing;
        if (node.lane == 0 && node.nextNodeIds.Count <= 1 && node.prevNodeIds.Count <= 1)
            return new Vector2(0f, y);

        if (node.lane == 0)
            return new Vector2(-ForkSpacing * 0.5f, y);

        return new Vector2(ForkSpacing * 0.5f, y);
    }
}
