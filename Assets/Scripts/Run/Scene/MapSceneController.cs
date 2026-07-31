using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class MapSceneController : MonoBehaviour
{
    public static MapSceneController Instance { get; private set; }

    private MapView mapView;
    private TextMeshProUGUI statusText;
    private NodePanelController nodePanel;

    private void Awake()
    {
        Instance = this;
        BuildUi();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnEnable()
    {
        Instance = this;
        StartCoroutine(DeferredRefresh());
    }

    private void Start()
    {
        if (RunManager.Instance == null)
            return;

        if (RunManager.Instance.CurrentRun == null)
            RunManager.Instance.EnsureRunExists();

        RefreshMap();
    }

    private void BuildUi()
    {
        UISetup.EnsureEventSystem();
        BattleUIFonts.GetDefault();

        mapView = gameObject.AddComponent<MapView>();

        var canvasGo = new GameObject("StatusCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasGo.AddComponent<GraphicRaycaster>();

        statusText = UISetup.CreateText(canvasGo.transform, "Status", 26, TextAlignmentOptions.Bottom);
        var rect = statusText.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 20f);
        rect.sizeDelta = new Vector2(800f, 80f);

        nodePanel = GetComponent<NodePanelController>();
        if (nodePanel == null)
            nodePanel = gameObject.AddComponent<NodePanelController>();

        var restartGo = new GameObject("RestartButton");
        restartGo.transform.SetParent(canvasGo.transform, false);
        var restartImage = restartGo.AddComponent<Image>();
        restartImage.color = new Color(0.3f, 0.3f, 0.35f);
        var restartRect = restartGo.GetComponent<RectTransform>();
        restartRect.anchorMin = restartRect.anchorMax = new Vector2(1f, 1f);
        restartRect.pivot = new Vector2(1f, 1f);
        restartRect.anchoredPosition = new Vector2(-20f, -20f);
        restartRect.sizeDelta = new Vector2(140f, 44f);
        var restartButton = restartGo.AddComponent<Button>();
        restartButton.targetGraphic = restartImage;
        restartButton.onClick.AddListener(() => RunManager.Instance.StartNewRun());

        var restartText = UISetup.CreateText(restartGo.transform, "Text", 20, TextAlignmentOptions.Center);
        restartText.text = "新 Run";
        var rt = restartText.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private IEnumerator DeferredRefresh()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        RefreshMap();
    }

    public void RefreshMap()
    {
        if (mapView == null)
            mapView = GetComponent<MapView>();

        RunState run = RunManager.Instance?.CurrentRun;
        if (run == null)
            return;

        if (run.map == null)
            return;

        if (run.runCompleted)
        {
            mapView.Render(run);
            string bossName = MapRegistry.GetBossDisplayName(run.Chapter.bossMapId);
            statusText.text = $"通关！击败 {bossName}。金币 {run.gold}，卡组 {run.deckIds.Count} 张，胜场 {PlayerProfile.TotalWins}/{PlayerProfile.TotalRuns}。点击「新 Run」再挑战。";
            return;
        }

        mapView.Render(run);
        UpdateStatus(run);
    }

    private void UpdateStatus(RunState run)
    {
        if (run.runFailed)
            statusText.text = "Run 失败。点击「新 Run」重新开始。";
        else
            statusText.text = "选择可用节点前进。";
    }

    public void OpenNodePanel(MapNode node)
    {
        RunState run = RunManager.Instance.CurrentRun;
        if (run == null || node == null)
            return;

        if (nodePanel == null)
            nodePanel = GetComponent<NodePanelController>();
        if (nodePanel == null)
            return;

        switch (node.type)
        {
            case MapNodeType.Campfire:
                nodePanel.ShowCampfire(node, run);
                break;
            case MapNodeType.Shop:
                nodePanel.ShowShop(node, run);
                break;
            case MapNodeType.Event:
                nodePanel.ShowEvent(node, run);
                break;
        }
    }
}
