using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

public static class BattleUIBuilder
{
    private static Sprite whiteSprite;

    public static void Build(BoardView boardView)
    {
        EnsureEventSystem();
        BattleUIFonts.GetDefault();

        if (boardView.playerBoardRoot != null)
        {
            if (boardView.pilesPanelController == null)
                EnsurePilesOnly(boardView);
            EnsureBattleHud(boardView);
            return;
        }

        Canvas canvas = boardView.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGo = CreateUIObject("BattleCanvas", null);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            boardView.transform.SetParent(canvasGo.transform, false);
        }

        RectTransform boardRect = boardView.GetComponent<RectTransform>();
        if (boardRect == null)
            boardRect = boardView.gameObject.AddComponent<RectTransform>();

        Stretch(boardRect);

        CreateBackground(boardView.transform);
        Transform leftReserve = CreateSideReserve(boardView.transform, "LeftReserve", true);
        Transform rightReserve = CreateSideReserve(boardView.transform, "RightReserve", false);
        boardView.pilesPanelController = PileUIBuilder.Build(boardView.transform, leftReserve, rightReserve);
        Transform center = CreateCenterColumn(boardView.transform);

        RectTransform boardZone = CreateUIObject("BoardZone", center).GetComponent<RectTransform>();

        boardView.bossHPBar = CreateHPBar(center, "BossHPBar", "敌方", ColorConstants.BossHPBarFill);
        boardView.enemyBoardRoot = CreateBoardRoot(boardZone, "EnemyBoardRoot");
        boardView.boardDivider = CreateDivider(boardZone);
        boardView.playerBoardRoot = CreateBoardRoot(boardZone, "PlayerBoardRoot");
        HandView handView = CreateHandArea(center, boardView.transform);
        boardView.handView = handView;
        boardView.playerHPBar = CreateHPBar(center, "PlayerHPBar", "玩家", ColorConstants.PlayerHPBarFill);

        boardView.layout = center.gameObject.AddComponent<BattleUILayout>();
        boardView.layout.centerColumn = center as RectTransform;
        boardView.layout.boardZone = boardZone;
        boardView.layout.handArea = handView.GetComponent<RectTransform>();
        boardView.layout.bossHpBar = boardView.bossHPBar.GetComponent<RectTransform>();
        boardView.layout.playerHpBar = boardView.playerHPBar.GetComponent<RectTransform>();
        boardView.layout.boardDivider = boardView.boardDivider;
        boardView.layout.enemyBoardRoot = boardView.enemyBoardRoot;
        boardView.layout.playerBoardRoot = boardView.playerBoardRoot;

        boardView.tilePrefab = CreateTilePrefab(boardView.transform);
        boardView.unitCardPrefab = CreateUnitCardPrefab(boardView.transform);
        handView.handCardPrefab = CreateHandCardPrefab(boardView.transform);

        float boardWidth = BoardView.GetBoardPixelWidth();
        SetBarWidth(boardView.bossHPBar, boardWidth);
        SetBarWidth(boardView.playerHPBar, boardWidth);
        boardView.layout.Configure(RowsPerSide);
        boardView.pilesPanelController?.RefreshCountsFromManager();

        EnsureBattleHud(boardView);

        leftReserve.SetSiblingIndex(1);
        rightReserve.SetAsLastSibling();
    }

    private static void EnsurePilesOnly(BoardView boardView)
    {
        Transform left = boardView.transform.Find("LeftReserve");
        Transform right = boardView.transform.Find("RightReserve");

        if (left == null)
            left = CreateSideReserve(boardView.transform, "LeftReserve", true);
        if (right == null)
            right = CreateSideReserve(boardView.transform, "RightReserve", false);

        boardView.pilesPanelController = PileUIBuilder.Build(boardView.transform, left, right);
        left.SetSiblingIndex(1);
        right.SetAsLastSibling();
        boardView.pilesPanelController.RefreshCountsFromManager();
        EnsureBattleHud(boardView);
    }

    private const int RowsPerSide = 2;

    private static void EnsureEventSystem() => UISetup.EnsureEventSystem();

    private static void CreateBackground(Transform parent)
    {
        Image bg = CreateImage("Background", parent, ColorConstants.BoardBackground);
        Stretch(bg.rectTransform);
        bg.transform.SetAsFirstSibling();
    }

    private static Transform CreateSideReserve(Transform parent, string name, bool isLeft)
    {
        const float width = 120f;
        RectTransform rect = CreateUIObject(name, parent).GetComponent<RectTransform>();

        if (isLeft)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(width, 0f);
        }
        else
        {
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(width, 0f);
        }

        rect.anchoredPosition = Vector2.zero;
        return rect;
    }

    private static Transform CreateCenterColumn(Transform parent)
    {
        RectTransform rect = CreateUIObject("CenterColumn", parent).GetComponent<RectTransform>();
        Stretch(rect);
        rect.offsetMin = new Vector2(140f, 16f);
        rect.offsetMax = new Vector2(-140f, -16f);
        return rect;
    }

    private static HPBarView CreateHPBar(Transform parent, string name, string displayName, Color fillColor)
    {
        RectTransform root = CreateUIObject(name, parent).GetComponent<RectTransform>();
        root.sizeDelta = new Vector2(BoardView.GetBoardPixelWidth(), BattleUILayout.HpBarHeight);

        Image bg = CreateImage("BarBackground", root, ColorConstants.HPBarBackground);
        Stretch(bg.rectTransform);

        Image fill = CreateImage("BarFill", root, fillColor);
        RectTransform fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;

        TMP_Text nameText = CreateText("NameText", root, 18, TextAlignmentOptions.MidlineLeft);
        RectTransform nameRect = nameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0.5f);
        nameRect.anchorMax = new Vector2(0f, 0.5f);
        nameRect.pivot = new Vector2(0f, 0.5f);
        nameRect.anchoredPosition = new Vector2(8f, 0f);
        nameRect.sizeDelta = new Vector2(160f, 30f);
        nameText.text = displayName;

        TMP_Text hpText = CreateText("HPText", root, 18, TextAlignmentOptions.Center);
        Stretch(hpText.rectTransform);

        HPBarView view = root.gameObject.AddComponent<HPBarView>();
        view.barBackground = bg;
        view.barFill = fill;
        view.hpText = hpText;
        view.nameText = nameText;
        view.Configure(displayName, fillColor);
        return view;
    }

    private static Transform CreateBoardRoot(Transform parent, string name)
    {
        RectTransform rect = CreateUIObject(name, parent).GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(BoardView.GetBoardPixelWidth(), BoardView.GetBoardPixelHeight(RowsPerSide));
        return rect;
    }

    private static RectTransform CreateDivider(Transform parent)
    {
        Image divider = CreateImage("BoardDivider", parent, ColorConstants.Divider);
        return divider.rectTransform;
    }

    private static HandView CreateHandArea(Transform parent, Transform prefabRoot)
    {
        RectTransform area = CreateUIObject("HandArea", parent).GetComponent<RectTransform>();
        area.sizeDelta = new Vector2(BoardView.GetBoardPixelWidth() + 200f, BattleUILayout.HandAreaHeight);

        RectTransform handRoot = CreateUIObject("HandRoot", area).GetComponent<RectTransform>();
        handRoot.anchorMin = new Vector2(0f, 0.2f);
        handRoot.anchorMax = new Vector2(1f, 1f);
        handRoot.offsetMin = Vector2.zero;
        handRoot.offsetMax = new Vector2(-170f, 0f);

        RectTransform buttonColumn = CreateUIObject("ButtonColumn", area).GetComponent<RectTransform>();
        buttonColumn.anchorMin = new Vector2(1f, 0f);
        buttonColumn.anchorMax = new Vector2(1f, 1f);
        buttonColumn.pivot = new Vector2(1f, 0.5f);
        buttonColumn.sizeDelta = new Vector2(150f, 0f);
        buttonColumn.anchoredPosition = Vector2.zero;

        Button endTurnButton = CreateActionButton(buttonColumn, "EndTurnButton", "结束回合", new Vector2(-8f, 24f));
        Button cancelButton = CreateActionButton(buttonColumn, "CancelButton", "取消选择", new Vector2(-8f, -24f));

        HandView handView = area.gameObject.AddComponent<HandView>();
        handView.handRoot = handRoot;
        handView.endTurnButton = endTurnButton;
        handView.cancelButton = cancelButton;
        return handView;
    }

    private static Button CreateActionButton(Transform parent, string name, string label, Vector2 anchoredPosition)
    {
        RectTransform rect = CreateUIObject(name, parent).GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(140f, 40f);
        rect.anchoredPosition = anchoredPosition;

        Image bg = rect.gameObject.AddComponent<Image>();
        bg.sprite = GetWhiteSprite();
        bg.color = ColorConstants.TileHighlight;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;

        TMP_Text text = CreateText("Label", rect, 16, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        text.text = label;
        text.raycastTarget = false;

        return button;
    }

    private static GameObject CreateHandCardPrefab(Transform hiddenRoot)
    {
        const float cardWidth = 90f;
        const float cardHeight = 130f;

        RectTransform root = CreateUIObject("HandCardPrefab", hiddenRoot).GetComponent<RectTransform>();
        root.sizeDelta = new Vector2(cardWidth, cardHeight);
        root.gameObject.SetActive(false);

        Image cardBackground = CreateImage("CardBackground", root, ColorConstants.HandCardUnit);
        Stretch(cardBackground.rectTransform);

        Image cardBorder = CreateImage("CardBorder", root, ColorConstants.CardBorderNormal);
        Stretch(cardBorder.rectTransform);

        RectTransform costBadge = CreateUIObject("CostBadge", root).GetComponent<RectTransform>();
        costBadge.anchorMin = new Vector2(0f, 1f);
        costBadge.anchorMax = new Vector2(0f, 1f);
        costBadge.pivot = new Vector2(0f, 1f);
        costBadge.anchoredPosition = new Vector2(6f, -6f);
        costBadge.sizeDelta = new Vector2(24f, 24f);
        Image costBg = costBadge.gameObject.AddComponent<Image>();
        costBg.sprite = GetWhiteSprite();
        costBg.color = ColorConstants.CostGold;
        TMP_Text costText = CreateText("CostText", costBadge, 14, TextAlignmentOptions.Center);
        Stretch(costText.rectTransform);

        TMP_Text nameText = CreateText("NameText", root, 14, TextAlignmentOptions.Center);
        RectTransform nameRect = nameText.rectTransform;
        nameRect.anchorMin = new Vector2(0.08f, 0.58f);
        nameRect.anchorMax = new Vector2(0.92f, 0.88f);
        nameRect.offsetMin = Vector2.zero;
        nameRect.offsetMax = Vector2.zero;

        TMP_Text typeLabel = CreateText("TypeLabel", root, 12, TextAlignmentOptions.Center);
        RectTransform typeRect = typeLabel.rectTransform;
        typeRect.anchorMin = new Vector2(0.08f, 0.48f);
        typeRect.anchorMax = new Vector2(0.92f, 0.58f);
        typeRect.offsetMin = Vector2.zero;
        typeRect.offsetMax = Vector2.zero;

        Image divider = CreateImage("DividerLine", root, ColorConstants.Divider);
        RectTransform dividerRect = divider.rectTransform;
        dividerRect.anchorMin = new Vector2(0.1f, 0.44f);
        dividerRect.anchorMax = new Vector2(0.9f, 0.46f);
        dividerRect.offsetMin = Vector2.zero;
        dividerRect.offsetMax = Vector2.zero;

        GameObject statsGroup = CreateUIObject("StatsGroup", root);
        RectTransform statsRect = statsGroup.GetComponent<RectTransform>();
        Stretch(statsRect);

        TMP_Text attackText = CreateText("AttackText", statsGroup.transform, 13, TextAlignmentOptions.BottomLeft);
        RectTransform attackRect = attackText.rectTransform;
        attackRect.anchorMin = new Vector2(0.1f, 0.08f);
        attackRect.anchorMax = new Vector2(0.5f, 0.28f);
        attackRect.offsetMin = Vector2.zero;
        attackRect.offsetMax = Vector2.zero;

        TMP_Text healthText = CreateText("HealthText", statsGroup.transform, 13, TextAlignmentOptions.BottomRight);
        RectTransform healthRect = healthText.rectTransform;
        healthRect.anchorMin = new Vector2(0.5f, 0.08f);
        healthRect.anchorMax = new Vector2(0.9f, 0.28f);
        healthRect.offsetMin = Vector2.zero;
        healthRect.offsetMax = Vector2.zero;

        TMP_Text effectText = CreateText("EffectText", root, 11, TextAlignmentOptions.Top);
        RectTransform effectRect = effectText.rectTransform;
        effectRect.anchorMin = new Vector2(0.08f, 0.08f);
        effectRect.anchorMax = new Vector2(0.92f, 0.42f);
        effectRect.offsetMin = Vector2.zero;
        effectRect.offsetMax = Vector2.zero;
        effectText.gameObject.SetActive(false);

        cardBackground.raycastTarget = true;

        HandCardView view = root.gameObject.AddComponent<HandCardView>();
        view.cardBackground = cardBackground;
        view.cardBorder = cardBorder;
        view.costText = costText;
        view.nameText = nameText;
        view.typeLabel = typeLabel;
        view.statsGroup = statsGroup;
        view.attackText = attackText;
        view.healthText = healthText;
        view.effectText = effectText;
        return root.gameObject;
    }

    private static GameObject CreateTilePrefab(Transform hiddenRoot)
    {
        RectTransform root = CreateUIObject("TilePrefab", hiddenRoot).GetComponent<RectTransform>();
        root.sizeDelta = new Vector2(BoardView.TileWidth, BoardView.TileHeight);
        root.gameObject.SetActive(false);

        Image background = CreateImage("Background", root, ColorConstants.TileNormal);
        RectTransform bgRect = background.rectTransform;
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = new Vector2(3f, 3f);
        bgRect.offsetMax = new Vector2(-3f, -3f);

        Image border = CreateImage("Border", root, ColorConstants.TileBorder);
        RectTransform borderRect = border.rectTransform;
        borderRect.anchorMin = Vector2.zero;
        borderRect.anchorMax = Vector2.one;
        borderRect.offsetMin = Vector2.zero;
        borderRect.offsetMax = Vector2.zero;
        border.type = Image.Type.Sliced;

        TMP_Text terrainLabel = CreateText("TerrainLabel", root, 16, TextAlignmentOptions.Top);
        RectTransform labelRect = terrainLabel.rectTransform;
        labelRect.anchorMin = new Vector2(0.5f, 1f);
        labelRect.anchorMax = new Vector2(0.5f, 1f);
        labelRect.pivot = new Vector2(0.5f, 1f);
        labelRect.anchoredPosition = new Vector2(0f, -4f);
        labelRect.sizeDelta = new Vector2(100f, 24f);
        terrainLabel.gameObject.SetActive(false);

        RectTransform unitSlot = CreateUIObject("UnitSlot", root).GetComponent<RectTransform>();
        Stretch(unitSlot);
        unitSlot.gameObject.SetActive(false);

        TileView view = root.gameObject.AddComponent<TileView>();
        view.background = background;
        view.border = border;
        view.terrainLabel = terrainLabel;
        view.unitSlot = unitSlot.gameObject;

        background.raycastTarget = true;
        border.raycastTarget = true;

        TileClickHandler clickHandler = root.gameObject.AddComponent<TileClickHandler>();
        clickHandler.gridPos = Vector2Int.zero;
        clickHandler.isPlayerSide = true;
        return root.gameObject;
    }

    private static GameObject CreateUnitCardPrefab(Transform hiddenRoot)
    {
        RectTransform root = CreateUIObject("UnitCardPrefab", hiddenRoot).GetComponent<RectTransform>();
        Stretch(root);
        root.gameObject.SetActive(false);

        Image cardBackground = CreateImage("CardBackground", root, ColorConstants.UnitCardPlayer);
        RectTransform bgRect = cardBackground.rectTransform;
        bgRect.anchorMin = new Vector2(0.05f, 0.05f);
        bgRect.anchorMax = new Vector2(0.95f, 0.95f);
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        Image cardBorder = CreateImage("CardBorder", root, ColorConstants.CardBorderNormal);
        Stretch(cardBorder.rectTransform);

        TMP_Text nameText = CreateText("NameText", root, 16, TextAlignmentOptions.Center);
        RectTransform nameRect = nameText.rectTransform;
        nameRect.anchorMin = new Vector2(0.1f, 0.35f);
        nameRect.anchorMax = new Vector2(0.9f, 0.75f);
        nameRect.offsetMin = Vector2.zero;
        nameRect.offsetMax = Vector2.zero;

        (Image attackBg, TMP_Text attackText) = CreateBadge(root, "AttackBadge", new Vector2(0f, 0f), ColorConstants.AttackBadge);
        (Image healthBg, TMP_Text healthText) = CreateBadge(root, "HealthBadge", new Vector2(1f, 0f), ColorConstants.HealthBadge);

        UnitCardView view = root.gameObject.AddComponent<UnitCardView>();
        view.cardBackground = cardBackground;
        view.cardBorder = cardBorder;
        view.healthBadge = healthBg;
        view.nameText = nameText;
        view.attackText = attackText;
        view.healthText = healthText;
        return root.gameObject;
    }

    private static (Image, TMP_Text) CreateBadge(Transform parent, string name, Vector2 anchorX, Color bgColor)
    {
        RectTransform badge = CreateUIObject(name, parent).GetComponent<RectTransform>();
        badge.anchorMin = new Vector2(anchorX.x, 0f);
        badge.anchorMax = new Vector2(anchorX.x, 0f);
        badge.pivot = new Vector2(anchorX.x, 0f);
        badge.anchoredPosition = new Vector2(anchorX.x < 0.5f ? 8f : -8f, 8f);
        badge.sizeDelta = new Vector2(30f, 30f);

        Image bg = badge.gameObject.AddComponent<Image>();
        bg.sprite = GetWhiteSprite();
        bg.color = bgColor;
        bg.type = Image.Type.Simple;

        TMP_Text text = CreateText("Text", badge, 14, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        return (bg, text);
    }

    private static void SetBarWidth(HPBarView bar, float width)
    {
        if (bar == null)
            return;

        RectTransform rect = bar.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        if (parent != null)
            go.transform.SetParent(parent, false);
        return go;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject go = CreateUIObject(name, parent);
        Image image = go.AddComponent<Image>();
        image.sprite = GetWhiteSprite();
        image.color = color;
        image.type = Image.Type.Simple;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, int fontSize, TextAlignmentOptions alignment)
    {
        GameObject go = CreateUIObject(name, parent);
        TMP_Text text = go.AddComponent<TextMeshProUGUI>();
        BattleUIFonts.Apply(text);
        text.fontSize = fontSize;
        text.color = ColorConstants.TextPrimary;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Sprite GetWhiteSprite()
    {
        if (whiteSprite != null)
            return whiteSprite;

        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        whiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        return whiteSprite;
    }

    internal static Sprite GetSharedWhiteSprite() => GetWhiteSprite();

    private static void EnsureBattleHud(BoardView boardView)
    {
        if (boardView.battleLogPanel == null)
        {
            var logPanel = boardView.gameObject.AddComponent<BattleLogPanel>();
            logPanel.Build(boardView.transform);
            boardView.battleLogPanel = logPanel;
        }

        if (boardView.actionPointsView == null)
            boardView.actionPointsView = boardView.GetComponent<BattleActionPointsView>();

        if (boardView.actionPointsView == null)
            boardView.actionPointsView = boardView.gameObject.AddComponent<BattleActionPointsView>();

        if (!boardView.actionPointsView.IsReady)
            boardView.actionPointsView.Build(boardView.transform);

        if (boardView.relicPanel == null)
            boardView.relicPanel = boardView.GetComponent<RelicPanelController>();

        if (boardView.relicPanel == null)
            boardView.relicPanel = boardView.gameObject.AddComponent<RelicPanelController>();

        boardView.relicPanel.Build(boardView.transform, blockBattleInputWhenOpen: true);
        boardView.relicPanel.Refresh();
        boardView.EnsureDangerWarningUI();

        if (boardView.GetComponent<CardTooltipController>() == null)
            boardView.gameObject.AddComponent<CardTooltipController>();

        CardTooltipController tooltip = boardView.GetComponent<CardTooltipController>();
        Canvas canvas = boardView.GetComponentInParent<Canvas>();
        tooltip.Build(canvas != null ? canvas.transform : boardView.transform);
    }
}
