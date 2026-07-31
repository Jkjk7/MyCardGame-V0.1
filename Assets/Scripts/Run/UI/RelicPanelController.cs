using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 战斗/地图共用的遗物查看面板：角落按钮 + 弹窗列表。
/// </summary>
public class RelicPanelController : MonoBehaviour
{
    private RectTransform buttonRoot;
    private TextMeshProUGUI buttonLabel;
    private GameObject popupRoot;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI emptyText;
    private Transform listContent;
    private bool blockBattleInput;

    public bool IsOpen => popupRoot != null && popupRoot.activeSelf;

    public void Build(Transform parent, bool blockBattleInputWhenOpen)
    {
        blockBattleInput = blockBattleInputWhenOpen;

        if (buttonRoot != null)
            Destroy(buttonRoot.gameObject);
        if (popupRoot != null)
            Destroy(popupRoot);

        CreateOpenButton(parent);
        CreatePopup(parent);
        Refresh();
    }

    public void Refresh()
    {
        if (buttonLabel == null)
            return;

        int count = GetOwnedRelicIds().Count;
        buttonLabel.text = $"遗物 {count}";
    }

    public void Open()
    {
        if (popupRoot == null)
            return;

        CardTooltipController.Instance?.ForceHide();
        RebuildList();
        popupRoot.transform.SetAsLastSibling();
        popupRoot.SetActive(true);

        if (blockBattleInput)
            BattleInputController.Instance?.SetInputEnabled(false);
    }

    public void Close()
    {
        if (popupRoot != null)
            popupRoot.SetActive(false);

        if (blockBattleInput)
            BattleInputController.Instance?.SetInputEnabled(true);
    }

    private void Update()
    {
        if (!IsOpen)
            return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    private void CreateOpenButton(Transform parent)
    {
        var go = new GameObject("RelicButton", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        buttonRoot = go.GetComponent<RectTransform>();
        buttonRoot.anchorMin = new Vector2(1f, 1f);
        buttonRoot.anchorMax = new Vector2(1f, 1f);
        buttonRoot.pivot = new Vector2(1f, 1f);
        buttonRoot.anchoredPosition = new Vector2(-16f, -16f);
        buttonRoot.sizeDelta = new Vector2(130f, 42f);

        var image = go.AddComponent<Image>();
        image.color = new Color(0.18f, 0.16f, 0.28f, 0.95f);

        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(Open);

        buttonLabel = UISetup.CreateText(go.transform, "Label", 18, TextAlignmentOptions.Center);
        Stretch(buttonLabel.rectTransform);
        buttonLabel.text = "遗物 0";
        buttonLabel.raycastTarget = false;
    }

    private void CreatePopup(Transform parent)
    {
        popupRoot = new GameObject("RelicPopup", typeof(RectTransform));
        popupRoot.transform.SetParent(parent, false);
        var popupRect = popupRoot.GetComponent<RectTransform>();
        Stretch(popupRect);

        var overlay = new GameObject("Overlay", typeof(RectTransform));
        overlay.transform.SetParent(popupRoot.transform, false);
        Stretch(overlay.GetComponent<RectTransform>());
        var overlayImage = overlay.AddComponent<Image>();
        overlayImage.color = ColorConstants.PopupOverlay;
        var overlayButton = overlay.AddComponent<Button>();
        overlayButton.targetGraphic = overlayImage;
        overlayButton.onClick.AddListener(Close);

        var panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(popupRoot.transform, false);
        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(520f, 420f);
        var panelImage = panel.AddComponent<Image>();
        panelImage.color = ColorConstants.PopupPanelBg;

        titleText = UISetup.CreateText(panel.transform, "Title", 24, TextAlignmentOptions.Center);
        var titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -12f);
        titleRect.sizeDelta = new Vector2(-24f, 40f);
        titleText.text = "已有遗物";

        var closeGo = new GameObject("CloseButton", typeof(RectTransform));
        closeGo.transform.SetParent(panel.transform, false);
        var closeRect = closeGo.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-10f, -10f);
        closeRect.sizeDelta = new Vector2(72f, 32f);
        var closeImage = closeGo.AddComponent<Image>();
        closeImage.color = new Color(0.35f, 0.22f, 0.22f, 1f);
        var closeButton = closeGo.AddComponent<Button>();
        closeButton.targetGraphic = closeImage;
        closeButton.onClick.AddListener(Close);
        var closeLabel = UISetup.CreateText(closeGo.transform, "Label", 16, TextAlignmentOptions.Center);
        Stretch(closeLabel.rectTransform);
        closeLabel.text = "关闭";
        closeLabel.raycastTarget = false;

        var scrollGo = new GameObject("Scroll", typeof(RectTransform));
        scrollGo.transform.SetParent(panel.transform, false);
        var scrollRectTransform = scrollGo.GetComponent<RectTransform>();
        scrollRectTransform.anchorMin = new Vector2(0f, 0f);
        scrollRectTransform.anchorMax = new Vector2(1f, 1f);
        scrollRectTransform.offsetMin = new Vector2(16f, 16f);
        scrollRectTransform.offsetMax = new Vector2(-16f, -60f);

        var viewport = new GameObject("Viewport", typeof(RectTransform));
        viewport.transform.SetParent(scrollGo.transform, false);
        Stretch(viewport.GetComponent<RectTransform>());
        viewport.AddComponent<RectMask2D>();
        var viewportImage = viewport.AddComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);

        var contentGo = new GameObject("Content", typeof(RectTransform));
        contentGo.transform.SetParent(viewport.transform, false);
        listContent = contentGo.transform;
        var contentRect = contentGo.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 0f);

        var layout = contentGo.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 8f;
        layout.padding = new RectOffset(4, 4, 4, 4);

        var fitter = contentGo.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = scrollGo.AddComponent<ScrollRect>();
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        emptyText = UISetup.CreateText(panel.transform, "Empty", 18, TextAlignmentOptions.Center);
        var emptyRect = emptyText.rectTransform;
        emptyRect.anchorMin = new Vector2(0f, 0.5f);
        emptyRect.anchorMax = new Vector2(1f, 0.5f);
        emptyRect.pivot = new Vector2(0.5f, 0.5f);
        emptyRect.anchoredPosition = new Vector2(0f, -20f);
        emptyRect.sizeDelta = new Vector2(-40f, 60f);
        emptyText.text = "尚未拥有遗物";
        emptyText.gameObject.SetActive(false);

        popupRoot.SetActive(false);
    }

    private void RebuildList()
    {
        ClearList();

        List<string> relicIds = GetOwnedRelicIds();
        titleText.text = $"已有遗物（{relicIds.Count}）";

        for (int i = 0; i < relicIds.Count; i++)
        {
            RelicDefinition relic = RelicRegistry.Get(relicIds[i]);
            string name = relic != null ? relic.displayName : relicIds[i];
            string desc = relic != null && !string.IsNullOrWhiteSpace(relic.description)
                ? relic.description
                : "（无描述）";
            CreateRow(i, name, desc);
        }

        emptyText.gameObject.SetActive(relicIds.Count == 0);

        ScrollRect scroll = listContent.GetComponentInParent<ScrollRect>();
        if (scroll != null)
            scroll.verticalNormalizedPosition = 1f;
    }

    private void CreateRow(int index, string name, string description)
    {
        var row = new GameObject($"Relic_{index}", typeof(RectTransform));
        row.transform.SetParent(listContent, false);

        var layout = row.AddComponent<LayoutElement>();
        layout.minHeight = 72f;
        layout.preferredHeight = 72f;

        var bg = row.AddComponent<Image>();
        bg.color = index % 2 == 0 ? ColorConstants.PopupEntryEven : ColorConstants.PopupEntryOdd;
        UISetup.DisableRaycast(bg);

        var nameText = UISetup.CreateText(row.transform, "Name", 18, TextAlignmentOptions.TopLeft);
        var nameRect = nameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0.5f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.offsetMin = new Vector2(12f, 0f);
        nameRect.offsetMax = new Vector2(-12f, -8f);
        nameText.text = name;

        var descText = UISetup.CreateText(row.transform, "Desc", 15, TextAlignmentOptions.TopLeft);
        var descRect = descText.rectTransform;
        descRect.anchorMin = new Vector2(0f, 0f);
        descRect.anchorMax = new Vector2(1f, 0.55f);
        descRect.offsetMin = new Vector2(12f, 8f);
        descRect.offsetMax = new Vector2(-12f, 0f);
        descText.text = description;
        descText.color = new Color(0.8f, 0.8f, 0.9f, 1f);
    }

    private void ClearList()
    {
        if (listContent == null)
            return;

        for (int i = listContent.childCount - 1; i >= 0; i--)
            Destroy(listContent.GetChild(i).gameObject);
    }

    private static List<string> GetOwnedRelicIds()
    {
        RunState run = RunManager.Instance?.CurrentRun;
        if (run?.relicIds == null)
            return new List<string>();

        return new List<string>(run.relicIds);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
