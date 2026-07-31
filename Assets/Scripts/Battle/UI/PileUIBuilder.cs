using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class PileUIBuilder
{
    private const float ButtonWidth = 80f;
    private const float ButtonHeight = 90f;
    private const float ButtonSpacing = 12f;

    public static PilesPanelController Build(Transform boardRoot, Transform leftReserve, Transform rightReserve)
    {
        GameObject controllerGo = CreateUIObject("PilesPanelController", boardRoot);
        PilesPanelController controller = controllerGo.AddComponent<PilesPanelController>();

        controller.graveyardButton = CreatePileButton(leftReserve, "GraveyardButton", 0);
        controller.discardButton = CreatePileButton(leftReserve, "DiscardButton", 1);
        controller.shuffleButton = CreatePileButton(leftReserve, "ShuffleButton", 2);
        controller.drawPileButton = CreatePileButton(rightReserve, "DrawPileButton", 0, singleOnRight: true);

        controller.graveyardButton.Init(PileType.Graveyard);
        controller.discardButton.Init(PileType.Discard);
        controller.shuffleButton.Init(PileType.Shuffle);
        controller.drawPileButton.Init(PileType.DrawPile);

        GameObject popupCardEntryPrefab = CreatePopupCardEntryPrefab(boardRoot);
        BuildPopup(controller, boardRoot, popupCardEntryPrefab);

        return controller;
    }

    private static PileButtonView CreatePileButton(Transform parent, string name, int index, bool singleOnRight = false)
    {
        RectTransform rect = CreateUIObject(name, parent).GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.gameObject.SetActive(true);

        if (singleOnRight)
        {
            rect.anchoredPosition = Vector2.zero;
        }
        else
        {
            float totalHeight = ButtonHeight * 3f + ButtonSpacing * 2f;
            float topY = totalHeight * 0.5f - ButtonHeight * 0.5f;
            rect.anchoredPosition = new Vector2(0f, topY - index * (ButtonHeight + ButtonSpacing));
        }

        Image background = rect.gameObject.AddComponent<Image>();
        background.sprite = BattleUIBuilder.GetSharedWhiteSprite();
        background.color = ColorConstants.PileButtonBg;
        background.raycastTarget = true;

        TMP_Text iconText = CreateText("IconText", rect, 22, TextAlignmentOptions.Center);
        RectTransform iconRect = iconText.rectTransform;
        iconRect.anchorMin = new Vector2(0.1f, 0.55f);
        iconRect.anchorMax = new Vector2(0.9f, 0.9f);
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;

        TMP_Text pileNameText = CreateText("PileNameText", rect, 13, TextAlignmentOptions.Center);
        RectTransform nameRect = pileNameText.rectTransform;
        nameRect.anchorMin = new Vector2(0.05f, 0.32f);
        nameRect.anchorMax = new Vector2(0.95f, 0.55f);
        nameRect.offsetMin = Vector2.zero;
        nameRect.offsetMax = Vector2.zero;

        TMP_Text countText = CreateText("CountText", rect, 14, TextAlignmentOptions.Center);
        RectTransform countRect = countText.rectTransform;
        countRect.anchorMin = new Vector2(0.05f, 0.05f);
        countRect.anchorMax = new Vector2(0.95f, 0.28f);
        countRect.offsetMin = Vector2.zero;
        countRect.offsetMax = Vector2.zero;

        PileButtonView view = rect.gameObject.AddComponent<PileButtonView>();
        view.background = background;
        view.iconText = iconText;
        view.pileNameText = pileNameText;
        view.countText = countText;
        return view;
    }

    private static void BuildPopup(PilesPanelController controller, Transform parent, GameObject entryPrefab)
    {
        Canvas canvas = parent.GetComponentInParent<Canvas>();
        Transform popupParent = canvas != null ? canvas.transform : parent;

        GameObject popupRoot = CreateUIObject("PilePopup", popupParent);
        popupRoot.SetActive(false);
        RectTransform popupRect = popupRoot.GetComponent<RectTransform>();
        Stretch(popupRect);

        Image overlayImage = CreateImage("Overlay", popupRoot.transform, ColorConstants.PopupOverlay);
        Stretch(overlayImage.rectTransform);
        overlayImage.raycastTarget = true;
        Button overlayButton = overlayImage.gameObject.AddComponent<Button>();
        overlayButton.transition = Selectable.Transition.None;

        RectTransform panel = CreateUIObject("PopupPanel", popupRoot.transform).GetComponent<RectTransform>();
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(320f, 480f);

        Image panelBg = panel.gameObject.AddComponent<Image>();
        panelBg.sprite = BattleUIBuilder.GetSharedWhiteSprite();
        panelBg.color = ColorConstants.PopupPanelBg;

        TMP_Text titleText = CreateText("TitleText", panel, 20, TextAlignmentOptions.MidlineLeft);
        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.offsetMin = new Vector2(16f, -44f);
        titleRect.offsetMax = new Vector2(-48f, -12f);

        Button closeButton = CreateCloseButton(panel);

        TMP_Text emptyText = CreateText("EmptyText", panel, 16, TextAlignmentOptions.Center);
        Stretch(emptyText.rectTransform);
        emptyText.text = "空";
        emptyText.gameObject.SetActive(false);

        (ScrollRect scrollRect, RectTransform content) = CreateScrollView(panel);
        emptyText.transform.SetAsLastSibling();

        controller.pilePopup = popupRoot;
        controller.popupTitle = titleText;
        controller.cardListContent = content;
        controller.popupCardEntryPrefab = entryPrefab;
        controller.emptyText = emptyText;
        controller.closeButton = closeButton;
        controller.overlayButton = overlayButton;
        controller.WirePopupButtons();

        popupRoot.transform.SetAsLastSibling();
    }

    private static Button CreateCloseButton(RectTransform panel)
    {
        RectTransform closeRect = CreateUIObject("CloseButton", panel).GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-8f, -8f);
        closeRect.sizeDelta = new Vector2(32f, 32f);

        Image bg = closeRect.gameObject.AddComponent<Image>();
        bg.sprite = BattleUIBuilder.GetSharedWhiteSprite();
        bg.color = ColorConstants.TileHighlight;
        bg.raycastTarget = true;

        Button button = closeRect.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;

        TMP_Text label = CreateText("Label", closeRect, 20, TextAlignmentOptions.Center);
        Stretch(label.rectTransform);
        label.text = "X";
        label.raycastTarget = false;
        return button;
    }

    private static (ScrollRect, RectTransform) CreateScrollView(RectTransform panel)
    {
        RectTransform scrollRoot = CreateUIObject("ScrollView", panel).GetComponent<RectTransform>();
        scrollRoot.anchorMin = new Vector2(0f, 0f);
        scrollRoot.anchorMax = new Vector2(1f, 1f);
        scrollRoot.offsetMin = new Vector2(12f, 12f);
        scrollRoot.offsetMax = new Vector2(-12f, -52f);

        ScrollRect scrollRect = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;

        RectTransform viewport = CreateUIObject("Viewport", scrollRoot).GetComponent<RectTransform>();
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        Image viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.01f);

        RectTransform content = CreateUIObject("CardListContent", viewport).GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 0f;

        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.viewport = viewport;
        scrollRect.content = content;
        return (scrollRect, content);
    }

    private static GameObject CreatePopupCardEntryPrefab(Transform hiddenRoot)
    {
        RectTransform root = CreateUIObject("PopupCardEntryPrefab", hiddenRoot).GetComponent<RectTransform>();
        root.sizeDelta = new Vector2(280f, 60f);
        root.gameObject.SetActive(false);

        Image rowBackground = CreateImage("RowBackground", root, ColorConstants.PopupEntryEven);
        Stretch(rowBackground.rectTransform);

        TMP_Text cardNameText = CreateText("CardNameText", root, 15, TextAlignmentOptions.MidlineLeft);
        RectTransform nameRect = cardNameText.rectTransform;
        nameRect.anchorMin = new Vector2(0.05f, 0.55f);
        nameRect.anchorMax = new Vector2(0.95f, 0.95f);
        nameRect.offsetMin = Vector2.zero;
        nameRect.offsetMax = Vector2.zero;

        TMP_Text cardTypeText = CreateText("CardTypeText", root, 12, TextAlignmentOptions.MidlineLeft);
        RectTransform typeRect = cardTypeText.rectTransform;
        typeRect.anchorMin = new Vector2(0.05f, 0.28f);
        typeRect.anchorMax = new Vector2(0.35f, 0.52f);
        typeRect.offsetMin = Vector2.zero;
        typeRect.offsetMax = Vector2.zero;

        TMP_Text statsText = CreateText("StatsText", root, 13, TextAlignmentOptions.MidlineRight);
        RectTransform statsRect = statsText.rectTransform;
        statsRect.anchorMin = new Vector2(0.35f, 0.28f);
        statsRect.anchorMax = new Vector2(0.95f, 0.52f);
        statsRect.offsetMin = Vector2.zero;
        statsRect.offsetMax = Vector2.zero;

        TMP_Text reviveText = CreateText("ReviveText", root, 11, TextAlignmentOptions.MidlineLeft);
        RectTransform reviveRect = reviveText.rectTransform;
        reviveRect.anchorMin = new Vector2(0.05f, 0.05f);
        reviveRect.anchorMax = new Vector2(0.95f, 0.25f);
        reviveRect.offsetMin = Vector2.zero;
        reviveRect.offsetMax = Vector2.zero;
        reviveText.gameObject.SetActive(false);

        LayoutElement layout = root.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = 60f;
        layout.preferredHeight = 60f;

        PopupCardEntryView view = root.gameObject.AddComponent<PopupCardEntryView>();
        view.rowBackground = rowBackground;
        view.cardNameText = cardNameText;
        view.cardTypeText = cardTypeText;
        view.statsText = statsText;
        view.reviveText = reviveText;
        return root.gameObject;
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
        image.sprite = BattleUIBuilder.GetSharedWhiteSprite();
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
}
