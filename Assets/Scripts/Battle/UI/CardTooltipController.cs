using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 战斗中卡牌悬停详情：延迟出现，放大预览 + 数值 + 描述，带淡入缩放。
/// </summary>
public class CardTooltipController : MonoBehaviour
{
    public const float HoverDelay = 0.38f;
    public const float AnimDuration = 0.16f;
    private const float PanelWidth = 236f;
    private const float PanelHeight = 340f;
    private const float ScreenPadding = 16f;

    public static CardTooltipController Instance { get; private set; }

    private RectTransform canvasRect;
    private RectTransform panelRoot;
    private CanvasGroup canvasGroup;
    private Image panelBg;
    private Image panelBorder;
    private Image accentBar;
    private TMP_Text costText;
    private TMP_Text nameText;
    private TMP_Text typeText;
    private TMP_Text attackTypeText;
    private TMP_Text statsText;
    private TMP_Text bodyText;

    private Coroutine delayRoutine;
    private Coroutine animRoutine;
    private object activeSource;
    private bool isVisible;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Build(Transform canvasParent)
    {
        canvasRect = canvasParent as RectTransform;
        if (canvasRect == null)
            canvasRect = canvasParent.GetComponentInParent<Canvas>()?.GetComponent<RectTransform>();

        if (panelRoot != null)
            Destroy(panelRoot.gameObject);

        var rootGo = new GameObject("CardTooltip", typeof(RectTransform));
        rootGo.transform.SetParent(canvasParent, false);
        panelRoot = rootGo.GetComponent<RectTransform>();
        panelRoot.anchorMin = panelRoot.anchorMax = new Vector2(0.5f, 0.5f);
        panelRoot.pivot = new Vector2(0.5f, 0.5f);
        panelRoot.sizeDelta = new Vector2(PanelWidth, PanelHeight);

        canvasGroup = rootGo.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        panelBg = rootGo.AddComponent<Image>();
        panelBg.color = new Color(0.09f, 0.1f, 0.14f, 0.97f);
        panelBg.raycastTarget = false;

        var borderGo = new GameObject("Border", typeof(RectTransform));
        borderGo.transform.SetParent(rootGo.transform, false);
        var borderRect = borderGo.GetComponent<RectTransform>();
        Stretch(borderRect);
        borderRect.offsetMin = new Vector2(2f, 2f);
        borderRect.offsetMax = new Vector2(-2f, -2f);
        panelBorder = borderGo.AddComponent<Image>();
        panelBorder.color = new Color(0.78f, 0.7f, 0.42f, 0.55f);
        panelBorder.raycastTarget = false;
        // Use filled center with transparent look via child content covering
        var innerMask = new GameObject("InnerFill", typeof(RectTransform));
        innerMask.transform.SetParent(borderGo.transform, false);
        var innerRect = innerMask.GetComponent<RectTransform>();
        Stretch(innerRect);
        innerRect.offsetMin = new Vector2(2f, 2f);
        innerRect.offsetMax = new Vector2(-2f, -2f);
        var innerImg = innerMask.AddComponent<Image>();
        innerImg.color = new Color(0.11f, 0.12f, 0.17f, 1f);
        innerImg.raycastTarget = false;

        accentBar = CreateBar(rootGo.transform, "Accent", new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(0f, 6f),
            new Color(0.86f, 0.72f, 0.32f, 0.9f));

        costText = CreateLabel(rootGo.transform, "Cost", 22, TextAlignmentOptions.Center);
        Place(costText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(14f, -18f), new Vector2(36f, 36f));
        var costBg = new GameObject("CostBg", typeof(RectTransform));
        costBg.transform.SetParent(rootGo.transform, false);
        costBg.transform.SetSiblingIndex(costText.transform.GetSiblingIndex());
        var costBgRect = costBg.GetComponent<RectTransform>();
        Place(costBgRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(14f, -18f), new Vector2(36f, 36f));
        var costImg = costBg.AddComponent<Image>();
        costImg.color = ColorConstants.CostGold;
        costImg.raycastTarget = false;
        costText.transform.SetAsLastSibling();

        nameText = CreateLabel(rootGo.transform, "Name", 24, TextAlignmentOptions.Center);
        Place(nameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -58f), new Vector2(-28f, 40f));

        typeText = CreateLabel(rootGo.transform, "Type", 16, TextAlignmentOptions.Center);
        Place(typeText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -96f), new Vector2(-28f, 28f));
        typeText.color = new Color(0.82f, 0.84f, 0.9f, 0.95f);

        attackTypeText = CreateLabel(rootGo.transform, "AttackType", 15, TextAlignmentOptions.Center);
        Place(attackTypeText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -122f), new Vector2(-28f, 24f));
        attackTypeText.color = new Color(0.9f, 0.8f, 0.5f, 0.95f);

        CreateBar(rootGo.transform, "Divider", new Vector2(0.1f, 1f), new Vector2(0.9f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -148f), new Vector2(0f, 2f),
            new Color(1f, 1f, 1f, 0.12f));

        statsText = CreateLabel(rootGo.transform, "Stats", 17, TextAlignmentOptions.Top);
        Place(statsText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -162f), new Vector2(-36f, 70f));
        statsText.color = ColorConstants.TextPrimary;

        bodyText = CreateLabel(rootGo.transform, "Body", 15, TextAlignmentOptions.TopLeft);
        var bodyRect = bodyText.rectTransform;
        bodyRect.anchorMin = new Vector2(0f, 0f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.offsetMin = new Vector2(18f, 18f);
        bodyRect.offsetMax = new Vector2(-18f, -236f);
        bodyText.color = new Color(0.86f, 0.88f, 0.94f, 0.95f);
        bodyText.textWrappingMode = TextWrappingModes.Normal;

        panelRoot.gameObject.SetActive(false);
        isVisible = false;
    }

    public void RequestShow(object source, Card card, RectTransform anchor, Unit liveUnit = null)
    {
        if (panelRoot == null || card == null || source == null)
            return;

        CancelDelay();
        activeSource = source;
        delayRoutine = StartCoroutine(ShowAfterDelay(source, card, liveUnit, anchor));
    }

    public void RequestHide(object source)
    {
        if (source != null && activeSource != null && !ReferenceEquals(activeSource, source))
            return;

        CancelDelay();
        activeSource = null;
        if (animRoutine != null)
            StopCoroutine(animRoutine);
        if (isVisible || (panelRoot != null && panelRoot.gameObject.activeSelf))
            animRoutine = StartCoroutine(AnimateVisibility(false));
    }

    public void ForceHide()
    {
        CancelDelay();
        activeSource = null;
        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }

        if (panelRoot != null)
        {
            canvasGroup.alpha = 0f;
            panelRoot.localScale = Vector3.one * 0.92f;
            panelRoot.gameObject.SetActive(false);
        }

        isVisible = false;
    }

    private IEnumerator ShowAfterDelay(object source, Card card, Unit liveUnit, RectTransform anchor)
    {
        yield return new WaitForSecondsRealtime(HoverDelay);
        if (!ReferenceEquals(activeSource, source))
            yield break;

        ApplyContent(card, liveUnit);
        PositionNear(anchor);
        panelRoot.gameObject.SetActive(true);
        panelRoot.SetAsLastSibling();
        if (animRoutine != null)
            StopCoroutine(animRoutine);
        animRoutine = StartCoroutine(AnimateVisibility(true));
    }

    private void ApplyContent(Card card, Unit liveUnit)
    {
        BattleUIFonts.Apply(costText);
        BattleUIFonts.Apply(nameText);
        BattleUIFonts.Apply(typeText);
        BattleUIFonts.Apply(attackTypeText);
        BattleUIFonts.Apply(statsText);
        BattleUIFonts.Apply(bodyText);

        costText.text = card.cost.ToString();
        nameText.text = card.name;
        typeText.text = CardDisplay.GetTypeLabel(card);

        bool isUnit = card.cardType == CardType.Unit;
        attackTypeText.gameObject.SetActive(isUnit);
        if (isUnit)
            attackTypeText.text = CardDisplay.GetAttackTypeLabel(card.attackType);

        if (liveUnit != null)
        {
            statsText.text = CardDisplay.GetLiveStatsDetail(liveUnit);
            panelBorder.color = liveUnit.isPlayerSide
                ? new Color(0.55f, 0.72f, 0.95f, 0.7f)
                : new Color(0.9f, 0.45f, 0.42f, 0.7f);
            accentBar.color = liveUnit.isPlayerSide
                ? new Color(0.4f, 0.7f, 0.95f, 0.95f)
                : new Color(0.9f, 0.35f, 0.32f, 0.95f);
            panelBg.color = liveUnit.isPlayerSide
                ? new Color(0.1f, 0.13f, 0.2f, 0.98f)
                : new Color(0.16f, 0.09f, 0.1f, 0.98f);
        }
        else
        {
            statsText.text = isUnit ? CardDisplay.GetStatsDetail(card) : $"{card.cost} 费法术";
            bool isSpell = !isUnit;
            panelBorder.color = isSpell
                ? new Color(0.45f, 0.7f, 0.78f, 0.65f)
                : new Color(0.78f, 0.7f, 0.42f, 0.55f);
            accentBar.color = isSpell
                ? new Color(0.45f, 0.78f, 0.86f, 0.95f)
                : new Color(0.86f, 0.72f, 0.32f, 0.9f);
            panelBg.color = isSpell
                ? new Color(0.08f, 0.12f, 0.16f, 0.98f)
                : new Color(0.09f, 0.1f, 0.14f, 0.97f);
        }

        bodyText.text = CardDisplay.GetTooltipBody(card, liveUnit);
    }

    private void PositionNear(RectTransform anchor)
    {
        if (panelRoot == null || canvasRect == null)
            return;

        Vector2 localPoint;
        if (anchor != null)
        {
            Vector3 world = anchor.TransformPoint(anchor.rect.center);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                RectTransformUtility.WorldToScreenPoint(null, world),
                null,
                out localPoint);

            // Prefer above hand cards; for board tiles shift to the side.
            float preferY = localPoint.y + anchor.rect.height * 0.5f + PanelHeight * 0.55f;
            float preferX = localPoint.x;
            if (preferY > canvasRect.rect.height * 0.5f - ScreenPadding - PanelHeight * 0.5f)
            {
                preferY = localPoint.y;
                preferX = localPoint.x + Mathf.Sign(localPoint.x >= 0 ? -1f : 1f) * (PanelWidth * 0.65f + 40f);
            }

            localPoint = new Vector2(preferX, preferY);
        }
        else
        {
            localPoint = Vector2.zero;
        }

        float halfW = canvasRect.rect.width * 0.5f;
        float halfH = canvasRect.rect.height * 0.5f;
        float maxX = halfW - PanelWidth * 0.5f - ScreenPadding;
        float maxY = halfH - PanelHeight * 0.5f - ScreenPadding;
        localPoint.x = Mathf.Clamp(localPoint.x, -maxX, maxX);
        localPoint.y = Mathf.Clamp(localPoint.y, -maxY, maxY);
        panelRoot.anchoredPosition = localPoint;
    }

    private IEnumerator AnimateVisibility(bool show)
    {
        if (panelRoot == null)
            yield break;

        if (show)
            panelRoot.gameObject.SetActive(true);

        float startAlpha = canvasGroup.alpha;
        float endAlpha = show ? 1f : 0f;
        Vector3 startScale = panelRoot.localScale;
        Vector3 endScale = show ? Vector3.one : Vector3.one * 0.92f;
        if (show && startAlpha <= 0.01f)
            panelRoot.localScale = Vector3.one * 0.92f;

        float elapsed = 0f;
        while (elapsed < AnimDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / AnimDuration);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            panelRoot.localScale = Vector3.Lerp(startScale, endScale, t);
            yield return null;
        }

        canvasGroup.alpha = endAlpha;
        panelRoot.localScale = endScale;
        isVisible = show;
        if (!show)
            panelRoot.gameObject.SetActive(false);
    }

    private void CancelDelay()
    {
        if (delayRoutine != null)
        {
            StopCoroutine(delayRoutine);
            delayRoutine = null;
        }
    }

    private static TMP_Text CreateLabel(Transform parent, string name, int size, TextAlignmentOptions align)
    {
        TMP_Text text = UISetup.CreateText(parent, name, size, align);
        text.raycastTarget = false;
        return text;
    }

    private static Image CreateBar(
        Transform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Place(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
