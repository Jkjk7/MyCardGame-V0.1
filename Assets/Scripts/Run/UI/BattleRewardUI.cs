using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleRewardUI : MonoBehaviour
{
    private static BattleRewardUI instance;

    private GameObject root;
    private TextMeshProUGUI goldText;
    private Transform cardContainer;
    private Action<string, bool> onComplete;
    private int rewardSeed;

    public static void Show(int goldEarned, int remainingMinions, int seed, Action<string, bool> callback)
    {
        EnsureInstance();
        instance.onComplete = callback;
        instance.rewardSeed = seed;
        instance.RebuildUi();
        instance.root.SetActive(true);
        instance.root.transform.SetAsLastSibling();
        instance.goldText.text = $"剩余随从 {remainingMinions} 个\n获得 {goldEarned} 金币";

        try
        {
            instance.BuildCardChoices();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[BattleRewardUI] 构建卡牌选项失败: {ex.Message}");
            instance.ShowEmptyHint("卡牌加载失败，请跳过");
        }
    }

    public static void Hide()
    {
        if (instance != null && instance.root != null)
            instance.root.SetActive(false);
    }

    private static void EnsureInstance()
    {
        if (instance != null)
            return;

        var go = new GameObject("BattleRewardUI");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<BattleRewardUI>();
    }

    private void RebuildUi()
    {
        if (root != null)
            Destroy(root);

        root = null;
        goldText = null;
        cardContainer = null;
        BuildUi();
    }

    private void BuildUi()
    {
        UISetup.EnsureEventSystem();
        BattleUIFonts.GetDefault();

        root = new GameObject("Root", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        var bg = CreatePanel(root.transform, new Color(0f, 0f, 0f, 0.75f));
        Stretch(bg.GetComponent<RectTransform>());

        var panel = CreatePanel(root.transform, new Color(0.12f, 0.12f, 0.16f, 0.95f));
        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(860f, 520f);
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;

        goldText = UISetup.CreateText(panel.transform, "GoldText", 24, TextAlignmentOptions.Center);
        var goldRect = goldText.rectTransform;
        goldRect.anchorMin = new Vector2(0.5f, 1f);
        goldRect.anchorMax = new Vector2(0.5f, 1f);
        goldRect.pivot = new Vector2(0.5f, 1f);
        goldRect.anchoredPosition = new Vector2(0f, -24f);
        goldRect.sizeDelta = new Vector2(760f, 80f);

        var title = UISetup.CreateText(panel.transform, "Title", 28, TextAlignmentOptions.Center);
        title.text = "选择一张卡牌加入卡组";
        var titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -110f);
        titleRect.sizeDelta = new Vector2(760f, 40f);

        var containerGo = new GameObject("CardChoices", typeof(RectTransform));
        containerGo.transform.SetParent(panel.transform, false);
        cardContainer = containerGo.transform;
        var containerRect = containerGo.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.5f, 0.5f);
        containerRect.anchorMax = new Vector2(0.5f, 0.5f);
        containerRect.pivot = new Vector2(0.5f, 0.5f);
        containerRect.sizeDelta = new Vector2(760f, 220f);
        containerRect.anchoredPosition = new Vector2(0f, -10f);

        var layout = containerGo.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 24f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        CreateButton(panel.transform, "跳过", new Vector2(0f, -210f), () => Finish(null, true));
        root.SetActive(false);
    }

    private void ClearCardChoices()
    {
        if (cardContainer == null)
            return;

        for (int i = cardContainer.childCount - 1; i >= 0; i--)
        {
            Transform child = cardContainer.GetChild(i);
            if (child != null)
                Destroy(child.gameObject);
        }
    }

    private void ShowEmptyHint(string message)
    {
        ClearCardChoices();
        var hint = UISetup.CreateText(cardContainer, "EmptyHint", 20, TextAlignmentOptions.Center);
        var rect = hint.rectTransform;
        rect.sizeDelta = new Vector2(640f, 60f);
        hint.text = message;
    }

    private void BuildCardChoices()
    {
        if (cardContainer == null)
            throw new InvalidOperationException("cardContainer 未初始化");

        ClearCardChoices();

        List<string> choices = CardRewardPool.DrawChoices(3, rewardSeed);
        if (choices.Count == 0)
        {
            ShowEmptyHint("卡池为空，请跳过");
            return;
        }

        foreach (string cardId in choices)
        {
            string captured = cardId;
            try
            {
                Card card = CardRegistry.Clone(cardId);
                CreateRewardCard(card, () => Finish(captured, false));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BattleRewardUI] 无法加载卡牌 {cardId}: {ex.Message}");
                CreateRewardCardFallback(cardId, () => Finish(captured, false));
            }
        }
    }

    private void CreateRewardCardFallback(string cardId, Action onPick)
    {
        var card = new Card(CardRewardPool.GetDisplayName(cardId), 0, CardType.Spell);
        CreateRewardCard(card, onPick);
    }

    private void CreateRewardCard(Card card, Action onPick)
    {
        const float cardWidth = 120f;
        const float cardHeight = 170f;

        var go = new GameObject($"RewardCard_{card.name}", typeof(RectTransform));
        go.transform.SetParent(cardContainer, false);
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(cardWidth, cardHeight);

        var layoutElement = go.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = cardWidth;
        layoutElement.preferredHeight = cardHeight;

        var bg = go.AddComponent<Image>();
        bg.color = card.cardType == CardType.Unit ? ColorConstants.HandCardUnit : ColorConstants.HandCardSpell;
        bg.raycastTarget = true;

        var button = go.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(() => onPick());

        var costText = UISetup.CreateText(go.transform, "Cost", 16, TextAlignmentOptions.TopLeft);
        var costRect = costText.rectTransform;
        costRect.anchorMin = new Vector2(0f, 1f);
        costRect.anchorMax = new Vector2(0f, 1f);
        costRect.pivot = new Vector2(0f, 1f);
        costRect.anchoredPosition = new Vector2(8f, -8f);
        costRect.sizeDelta = new Vector2(36f, 24f);
        costText.text = $"{card.cost}费";

        var nameText = UISetup.CreateText(go.transform, "Name", 16, TextAlignmentOptions.Center);
        var nameRect = nameText.rectTransform;
        nameRect.anchorMin = new Vector2(0.08f, 0.62f);
        nameRect.anchorMax = new Vector2(0.92f, 0.9f);
        nameRect.offsetMin = Vector2.zero;
        nameRect.offsetMax = Vector2.zero;
        nameText.text = card.name;

        var typeText = UISetup.CreateText(go.transform, "Type", 13, TextAlignmentOptions.Center);
        var typeRect = typeText.rectTransform;
        typeRect.anchorMin = new Vector2(0.08f, 0.5f);
        typeRect.anchorMax = new Vector2(0.92f, 0.62f);
        typeRect.offsetMin = Vector2.zero;
        typeRect.offsetMax = Vector2.zero;
        typeText.text = CardPoolRegistry.GetRarityLabel(card.cardId);

        if (card.cardType == CardType.Unit)
        {
            var statsText = UISetup.CreateText(go.transform, "Stats", 14, TextAlignmentOptions.Center);
            var statsRect = statsText.rectTransform;
            statsRect.anchorMin = new Vector2(0.08f, 0.3f);
            statsRect.anchorMax = new Vector2(0.92f, 0.48f);
            statsRect.offsetMin = Vector2.zero;
            statsRect.offsetMax = Vector2.zero;
            statsText.text = CardDisplay.GetAttackHealthLine(card);
        }

        if (CardDisplay.HasDescription(card))
        {
            var descText = UISetup.CreateText(go.transform, "Desc", 11, TextAlignmentOptions.Top);
            var descRect = descText.rectTransform;
            descRect.anchorMin = new Vector2(0.08f, 0.06f);
            descRect.anchorMax = new Vector2(0.92f, 0.3f);
            descRect.offsetMin = Vector2.zero;
            descRect.offsetMax = Vector2.zero;
            descText.text = CardDisplay.GetDescription(card);
        }
    }

    private void Finish(string cardId, bool skipped)
    {
        var callback = onComplete;
        onComplete = null;

        if (root != null)
            root.SetActive(false);

        if (callback == null)
            return;

        callback.Invoke(cardId, skipped);
    }

    private static GameObject CreatePanel(Transform parent, Color color)
    {
        var go = new GameObject("Panel", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return go;
    }

    private static Button CreateButton(Transform parent, string label, Vector2 pos, Action onClick)
    {
        var go = new GameObject(label + "Button");
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.color = new Color(0.25f, 0.45f, 0.7f, 1f);
        image.raycastTarget = true;
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(180f, 56f);
        rect.anchoredPosition = pos;

        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => onClick());

        var text = UISetup.CreateText(go.transform, "Text", 20, TextAlignmentOptions.Center);
        text.text = label;
        Stretch(text.rectTransform);
        return button;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
