using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MapNodeView : MonoBehaviour
{
    public MapNode boundNode;
    public Button button;
    public TextMeshProUGUI label;
    public Image background;
    private int nodeId;

    public void Bind(MapNode node)
    {
        boundNode = node;
        nodeId = node.id;
        label.text = MapNodeDisplay.GetLabel(node.type);
        RefreshVisual();
    }

    public void RefreshVisual()
    {
        if (boundNode == null || background == null)
            return;

        if (boundNode.isCleared)
            background.color = MapNodeDisplay.ClearedColor;
        else if (boundNode.isAvailable)
            background.color = MapNodeDisplay.GetAvailableColor(boundNode.type);
        else if (boundNode.isLocked)
            background.color = MapNodeDisplay.LockedColor;
        else
            background.color = MapNodeDisplay.UnavailableColor;

        bool clickable = boundNode.isAvailable && !boundNode.isLocked;
        button.interactable = clickable;
        background.raycastTarget = clickable;
    }

    public void OnClicked()
    {
        if (boundNode == null || !boundNode.isAvailable || boundNode.isLocked)
            return;

        RunManager.Instance?.SelectMapNode(nodeId);
    }
}

public class MapView : MonoBehaviour
{
    private const float NodeSize = 96f;
    private const float NodeHalf = NodeSize * 0.5f;
    private const float MapPadding = 48f;
    private const float HudReserve = 140f;

    private RectTransform mapRoot;
    private RectTransform mapCanvasRect;
    private TextMeshProUGUI hudText;
    private RelicPanelController relicPanel;
    private readonly List<MapNodeView> nodeViews = new List<MapNodeView>();
    private readonly List<Image> edgeLines = new List<Image>();
    private MapGraph currentGraph;

    public void BuildIfNeeded()
    {
        if (mapRoot != null)
        {
            if (mapCanvasRect == null && mapRoot.parent is RectTransform parentRect)
                mapCanvasRect = parentRect;

            if (relicPanel == null && mapCanvasRect != null)
            {
                relicPanel = mapCanvasRect.GetComponent<RelicPanelController>();
                if (relicPanel == null)
                    relicPanel = mapCanvasRect.gameObject.AddComponent<RelicPanelController>();
                relicPanel.Build(mapCanvasRect, blockBattleInputWhenOpen: false);
            }

            return;
        }

        UISetup.EnsureEventSystem();
        BattleUIFonts.GetDefault();

        var canvasGo = new GameObject("MapCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        mapCanvasRect = canvasGo.GetComponent<RectTransform>();

        var bg = new GameObject("MapBackground", typeof(RectTransform));
        bg.transform.SetParent(canvasGo.transform, false);
        bg.transform.SetAsFirstSibling();
        var bgImage = bg.AddComponent<Image>();
        bgImage.color = new Color(0.06f, 0.08f, 0.12f, 1f);
        UISetup.DisableRaycast(bgImage);
        Stretch(bgImage.rectTransform);

        hudText = UISetup.CreateText(canvasGo.transform, "HUD", 22, TextAlignmentOptions.TopLeft);
        var hudRect = hudText.rectTransform;
        hudRect.anchorMin = new Vector2(0f, 1f);
        hudRect.anchorMax = new Vector2(0f, 1f);
        hudRect.pivot = new Vector2(0f, 1f);
        hudRect.anchoredPosition = new Vector2(20f, -20f);
        hudRect.sizeDelta = new Vector2(500f, 120f);

        relicPanel = canvasGo.AddComponent<RelicPanelController>();
        relicPanel.Build(canvasGo.transform, blockBattleInputWhenOpen: false);

        var rootGo = new GameObject("MapRoot");
        rootGo.transform.SetParent(canvasGo.transform, false);
        mapRoot = rootGo.AddComponent<RectTransform>();
        mapRoot.anchorMin = mapRoot.anchorMax = new Vector2(0.5f, 0.5f);
        mapRoot.pivot = new Vector2(0.5f, 0.5f);
        mapRoot.sizeDelta = new Vector2(1200f, 1200f);
    }

    public void Render(RunState run)
    {
        BuildIfNeeded();
        currentGraph = run.map;
        ClearDynamic();

        GetLayerBounds(out int minLayer, out int maxLayer);

        hudText.text = $"HP {run.currentHp}/{run.maxHp}   金币 {run.gold}   卡组 {run.deckIds.Count} 张\n" +
                       $"Seed {run.seed}   胜场 {PlayerProfile.TotalWins}/{PlayerProfile.TotalRuns}";

        relicPanel?.Refresh();

        DrawEdges(minLayer, maxLayer);

        foreach (MapNode node in currentGraph.nodes)
        {
            if (node.layer < minLayer || node.layer > maxLayer)
                continue;

            CreateNodeView(node);
        }

        FitMapToVisibleNodes(minLayer, maxLayer);
        StartCoroutine(DeferredFitMap(minLayer, maxLayer));
    }

    private IEnumerator DeferredFitMap(int minLayer, int maxLayer)
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        FitMapToVisibleNodes(minLayer, maxLayer);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private Vector2 GetNodeUIPosition(MapNode node) =>
        MapLayout.GetNodePosition(node, currentGraph);

    private void FitMapToVisibleNodes(int minLayer, int maxLayer)
    {
        if (mapRoot == null)
            return;

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minY = float.MaxValue;
        float maxY = float.MinValue;
        bool hasNode = false;

        foreach (MapNode node in currentGraph.nodes)
        {
            if (node.layer < minLayer || node.layer > maxLayer)
                continue;

            Vector2 pos = GetNodeUIPosition(node);
            hasNode = true;
            minX = Mathf.Min(minX, pos.x - NodeHalf);
            maxX = Mathf.Max(maxX, pos.x + NodeHalf);
            minY = Mathf.Min(minY, pos.y - NodeHalf);
            maxY = Mathf.Max(maxY, pos.y + NodeHalf);
        }

        if (!hasNode)
        {
            mapRoot.localScale = Vector3.one;
            mapRoot.anchoredPosition = Vector2.zero;
            return;
        }

        float contentWidth = maxX - minX + MapPadding * 2f;
        float contentHeight = maxY - minY + MapPadding * 2f;
        float centerX = (minX + maxX) * 0.5f;
        float centerY = (minY + maxY) * 0.5f;

        float availWidth = mapCanvasRect != null ? mapCanvasRect.rect.width : 0f;
        float availHeight = mapCanvasRect != null ? mapCanvasRect.rect.height : 0f;
        if (availWidth < 100f)
            availWidth = Screen.width;
        if (availHeight < 100f)
            availHeight = Screen.height;
        availHeight -= HudReserve;

        float scaleX = availWidth / Mathf.Max(1f, contentWidth);
        float scaleY = availHeight / Mathf.Max(1f, contentHeight);
        float scale = Mathf.Clamp(Mathf.Min(scaleX, scaleY), 0.2f, 1.25f);

        mapRoot.localScale = new Vector3(scale, scale, 1f);
        mapRoot.anchoredPosition = new Vector2(-centerX * scale, -centerY * scale);
    }

    private void GetLayerBounds(out int minLayer, out int maxLayer)
    {
        minLayer = int.MaxValue;
        maxLayer = int.MinValue;

        foreach (MapNode node in currentGraph.nodes)
        {
            if (node.layer < minLayer)
                minLayer = node.layer;
            if (node.layer > maxLayer)
                maxLayer = node.layer;
        }

        if (minLayer == int.MaxValue)
        {
            minLayer = 0;
            maxLayer = 0;
        }
    }

    private void ClearDynamic()
    {
        foreach (MapNodeView view in nodeViews)
        {
            if (view != null)
                Destroy(view.gameObject);
        }

        nodeViews.Clear();

        foreach (Image line in edgeLines)
        {
            if (line != null)
                Destroy(line.gameObject);
        }

        edgeLines.Clear();
    }

    private void CreateNodeView(MapNode node)
    {
        var go = new GameObject($"Node_{node.id}");
        go.transform.SetParent(mapRoot, false);
        var rect = go.AddComponent<RectTransform>();
        Vector2 pos = GetNodeUIPosition(node);
        rect.sizeDelta = new Vector2(NodeSize, NodeSize);
        rect.anchoredPosition = pos;

        var bg = go.AddComponent<Image>();
        bg.color = MapNodeDisplay.UnavailableColor;
        bg.raycastTarget = true;

        var view = go.AddComponent<MapNodeView>();
        view.background = bg;
        view.button = go.AddComponent<Button>();
        view.button.targetGraphic = bg;

        view.label = UISetup.CreateText(go.transform, "Label", 20, TextAlignmentOptions.Center);
        var textRect = view.label.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        view.Bind(node);
        view.button.onClick.AddListener(view.OnClicked);
        nodeViews.Add(view);
    }

    private void DrawEdges(int minLayer, int maxLayer)
    {
        foreach (MapNode node in currentGraph.nodes)
        {
            if (node.layer < minLayer || node.layer > maxLayer)
                continue;

            Vector2 from = GetNodeUIPosition(node);
            foreach (int nextId in node.nextNodeIds)
            {
                MapNode next = currentGraph.GetNode(nextId);
                if (next == null || next.layer < minLayer || next.layer > maxLayer)
                    continue;

                Vector2 to = GetNodeUIPosition(next);
                CreateLine(from, to);
            }
        }
    }

    private void CreateLine(Vector2 from, Vector2 to)
    {
        var go = new GameObject("Edge");
        go.transform.SetParent(mapRoot, false);
        go.transform.SetAsFirstSibling();
        var rect = go.AddComponent<RectTransform>();
        var image = go.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.35f);
        UISetup.DisableRaycast(image);

        Vector2 dir = to - from;
        float length = dir.magnitude;
        rect.sizeDelta = new Vector2(length, 3f);
        rect.anchoredPosition = from + dir * 0.5f;
        rect.localRotation = Quaternion.FromToRotation(Vector3.right, dir);
        edgeLines.Add(image);
    }
}
