using UnityEngine;

public static class MapNodeDisplay
{
    public static string GetLabel(MapNodeType type)
    {
        switch (type)
        {
            case MapNodeType.Battle: return "战斗";
            case MapNodeType.Boss: return "Boss";
            case MapNodeType.Campfire: return "篝火";
            case MapNodeType.Shop: return "商店";
            case MapNodeType.Event: return "事件";
            default: return type.ToString();
        }
    }

    public static Color GetAvailableColor(MapNodeType type)
    {
        switch (type)
        {
            case MapNodeType.Battle: return new Color(0.7f, 0.25f, 0.25f);
            case MapNodeType.Boss: return new Color(0.5f, 0.1f, 0.5f);
            case MapNodeType.Campfire: return new Color(0.85f, 0.45f, 0.15f);
            case MapNodeType.Shop: return new Color(0.2f, 0.55f, 0.85f);
            case MapNodeType.Event: return new Color(0.35f, 0.7f, 0.35f);
            default: return Color.gray;
        }
    }

    public static readonly Color ClearedColor = new Color(0.35f, 0.35f, 0.35f, 0.8f);
    public static readonly Color LockedColor = new Color(0.15f, 0.15f, 0.15f, 0.5f);
    public static readonly Color UnavailableColor = new Color(0.2f, 0.2f, 0.25f, 0.6f);
}
