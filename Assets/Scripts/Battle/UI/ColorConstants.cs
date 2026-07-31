using UnityEngine;

public static class ColorConstants
{
    public static readonly Color BoardBackground = Hex("#1A1A2E");
    public static readonly Color TileNormal = Hex("#2A2A3E");
    public static readonly Color TileBorder = Hex("#4A4A6A");
    public static readonly Color TileHighlight = Hex("#5A5A8A");
    public static readonly Color TileSelected = Hex("#8A8AEA");
    public static readonly Color TileLava = Hex("#8B2500");
    public static readonly Color TileEntangle = Hex("#1A4A1A");
    public static readonly Color HandCardUnit = Hex("#3A3A5A");
    public static readonly Color HandCardSpell = Hex("#2A3A4A");
    public static readonly Color HandCardSelected = Hex("#4A4A7A");
    public static readonly Color UnitCardPlayer = Hex("#3A3A5A");
    public static readonly Color UnitCardEnemy = Hex("#5A2A2A");
    public static readonly Color CardBorderNormal = Hex("#7A7ABA");
    public static readonly Color CardBorderSelected = Hex("#FFD700");
    public static readonly Color CardBorderEnemy = Hex("#BA4A4A");
    public static readonly Color TextPrimary = Hex("#E8E8FF");
    public static readonly Color HPDamaged = Hex("#FFD0D0");
    public static readonly Color CostGold = Hex("#CCB84A");
    public static readonly Color Divider = Hex("#14142A");
    public static readonly Color BossHPBarFill = Hex("#CC3333");
    public static readonly Color PlayerHPBarFill = Hex("#33AA55");
    public static readonly Color HPBarBackground = Hex("#2A2A3E");
    public static readonly Color AttackBadge = Hex("#CCB84A");
    public static readonly Color HealthBadge = Hex("#3A0A0A");
    public static readonly Color PileButtonBg = Hex("#252535");
    public static readonly Color PileButtonHover = Hex("#353550");
    public static readonly Color GraveyardAccent = Hex("#4A6A4A");
    public static readonly Color DiscardAccent = Hex("#6A4A2A");
    public static readonly Color DrawPileAccent = Hex("#2A4A6A");
    public static readonly Color ShuffleButtonColor = Hex("#5A3A7A");
    public static readonly Color PopupOverlay = new Color(0f, 0f, 0f, 0.75f);
    public static readonly Color PopupPanelBg = Hex("#1E1E30");
    public static readonly Color PopupEntryEven = Hex("#2A2A3E");
    public static readonly Color PopupEntryOdd = Hex("#242436");
    public static readonly Color ActionPointsExtra = Hex("#7ACCB8");
    public static readonly Color DangerWarningBg = new Color(0.545f, 0f, 0f, 0.53f);

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}
