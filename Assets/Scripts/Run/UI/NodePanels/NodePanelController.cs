using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class NodePanelController : MonoBehaviour, INodePanelView
{
    public static NodePanelController Instance { get; private set; }

    private const float FooterHeight = 108f;

    private GameObject root;
    private TextMeshProUGUI bodyText;
    private Transform buttonContainer;
    private Transform footerContainer;
    private MapNode currentNode;

    public MapNode CurrentNode => currentNode;

    private void Awake()
    {
        Instance = this;
        BuildUi();
        root.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void ShowCampfire(MapNode node, RunState run)
    {
        EnsureUi();
        SetCurrentNode(node);
        CampfireNodeHandler.Open(this, node, run);
    }

    public void ShowShop(MapNode node, RunState run)
    {
        EnsureUi();
        SetCurrentNode(node);
        ShopNodeHandler.Open(this, node, run);
    }

    public void ShowEvent(MapNode node, RunState run)
    {
        EnsureUi();
        SetCurrentNode(node);
        EventNodeHandler.Open(this, node, run);
    }

    public void SetCurrentNode(MapNode node) => currentNode = node;

    public void SetBody(string text)
    {
        EnsureUi();
        bodyText.text = text;
    }

    public void Show()
    {
        EnsureUi();
        root.SetActive(true);
    }

    public void CompleteAndClose()
    {
        if (root != null)
            root.SetActive(false);

        int nodeId = currentNode != null
            ? currentNode.id
            : RunManager.Instance?.CurrentRun?.currentNodeId ?? -1;
        RunManager.Instance?.CompleteMapNodeAndRefresh(nodeId);
    }

    public void ClearButtons()
    {
        EnsureUi();
        ClearChildren(buttonContainer);
    }

    public void ClearFooterButtons()
    {
        EnsureUi();
        ClearChildren(footerContainer);
    }

    public void AddButton(string label, UnityEngine.Events.UnityAction action, bool interactable = true) =>
        CreateButton(buttonContainer, label, action, interactable);

    public void AddFooterButton(string label, UnityEngine.Events.UnityAction action, bool interactable = true) =>
        CreateButton(footerContainer, label, action, interactable);

    private static void ClearChildren(Transform container)
    {
        if (container == null)
            return;

        for (int i = container.childCount - 1; i >= 0; i--)
        {
            Transform child = container.GetChild(i);
            if (child != null)
                Destroy(child.gameObject);
        }
    }

    private void CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction action, bool interactable)
    {
        EnsureUi();

        var go = new GameObject(label + "Button");
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.color = interactable
            ? new Color(0.25f, 0.45f, 0.7f, 1f)
            : new Color(0.2f, 0.2f, 0.24f, 1f);
        var layout = go.AddComponent<LayoutElement>();
        layout.minHeight = 44f;

        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.interactable = interactable;
        if (interactable)
            button.onClick.AddListener(action);

        var text = UISetup.CreateText(go.transform, "Text", 20, TextAlignmentOptions.Center);
        text.text = label;
        text.color = interactable ? Color.white : new Color(0.72f, 0.72f, 0.72f, 1f);
        var textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }

    private void EnsureUi()
    {
        if (root != null && buttonContainer != null && footerContainer != null && bodyText != null)
            return;

        if (root != null)
            Destroy(root);

        root = null;
        bodyText = null;
        buttonContainer = null;
        footerContainer = null;
        BuildUi();
    }

    private void BuildUi()
    {
        UISetup.EnsureEventSystem();
        BattleUIFonts.GetDefault();

        root = new GameObject("NodePanelRoot");
        root.transform.SetParent(transform, false);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;
        root.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        root.AddComponent<GraphicRaycaster>();

        var bg = new GameObject("BG");
        bg.transform.SetParent(root.transform, false);
        var bgImage = bg.AddComponent<Image>();
        bgImage.color = new Color(0f, 0f, 0f, 0.7f);
        var bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        UISetup.DisableRaycast(bgImage);

        var panel = new GameObject("Panel");
        panel.transform.SetParent(root.transform, false);
        var panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.14f, 0.14f, 0.18f, 0.96f);
        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(640f, 520f);
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);

        bodyText = UISetup.CreateText(panel.transform, "Body", 22, TextAlignmentOptions.TopLeft);
        var bodyRect = bodyText.rectTransform;
        bodyRect.anchorMin = new Vector2(0f, 1f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.pivot = new Vector2(0.5f, 1f);
        bodyRect.anchoredPosition = new Vector2(0f, -20f);
        bodyRect.sizeDelta = new Vector2(-40f, 120f);

        var footerGo = new GameObject("Footer", typeof(RectTransform));
        footerGo.transform.SetParent(panel.transform, false);
        footerContainer = footerGo.transform;
        var footerRect = footerGo.GetComponent<RectTransform>();
        footerRect.anchorMin = new Vector2(0f, 0f);
        footerRect.anchorMax = new Vector2(1f, 0f);
        footerRect.pivot = new Vector2(0.5f, 0f);
        footerRect.anchoredPosition = new Vector2(0f, 16f);
        footerRect.sizeDelta = new Vector2(-40f, FooterHeight);
        var footerLayout = footerGo.AddComponent<VerticalLayoutGroup>();
        footerLayout.spacing = 8f;
        footerLayout.childControlHeight = true;
        footerLayout.childForceExpandHeight = false;

        var scrollRoot = new GameObject("ScrollRoot", typeof(RectTransform));
        scrollRoot.transform.SetParent(panel.transform, false);
        var scrollRectTransform = scrollRoot.GetComponent<RectTransform>();
        scrollRectTransform.anchorMin = new Vector2(0f, 0f);
        scrollRectTransform.anchorMax = new Vector2(1f, 1f);
        scrollRectTransform.offsetMin = new Vector2(20f, FooterHeight + 24f);
        scrollRectTransform.offsetMax = new Vector2(-20f, -150f);

        var viewport = new GameObject("Viewport", typeof(RectTransform));
        viewport.transform.SetParent(scrollRoot.transform, false);
        var viewportRect = viewport.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;
        var mask = viewport.AddComponent<RectMask2D>();

        var contentGo = new GameObject("Content", typeof(RectTransform));
        contentGo.transform.SetParent(viewport.transform, false);
        buttonContainer = contentGo.transform;
        var contentRect = contentGo.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 0f);

        var contentLayout = contentGo.AddComponent<VerticalLayoutGroup>();
        contentLayout.spacing = 8f;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandHeight = false;
        contentLayout.childControlWidth = true;
        contentLayout.childForceExpandWidth = true;
        var fitter = contentGo.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = scrollRoot.AddComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
    }
}
