using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BoardView : MonoBehaviour
{
    public const float TileWidth = 110f;
    public const float TileHeight = 140f;
    public const float TileSpacing = 8f;

    [Header("Prefabs")]
    public GameObject tilePrefab;
    public GameObject unitCardPrefab;

    [Header("Roots")]
    public Transform playerBoardRoot;
    public Transform enemyBoardRoot;

    [Header("HP Bars")]
    public HPBarView playerHPBar;
    public HPBarView bossHPBar;

    [Header("Board")]
    public RectTransform boardDivider;

    [Header("Hand")]
    public HandView handView;

    [Header("Piles")]
    public PilesPanelController pilesPanelController;

    [Header("Layout")]
    public BattleUILayout layout;

    [Header("HUD")]
    public BattleActionPointsView actionPointsView;
    public BattleLogPanel battleLogPanel;
    public RelicPanelController relicPanel;

    private readonly Dictionary<Vector2Int, TileView> playerTiles = new();
    private readonly Dictionary<Vector2Int, TileView> enemyTiles = new();
    private bool initialized;

    private GameObject dangerWarningPanel;
    private TextMeshProUGUI dangerWarningText;
    private Coroutine dangerFlashRoutine;

    private void Awake()
    {
        if (NeedsUIBuild())
            BattleUIBuilder.Build(this);
    }

    private bool NeedsUIBuild() =>
        playerBoardRoot == null || tilePrefab == null || pilesPanelController == null;

    public static float GetBoardPixelWidth(int cols = Board.DefaultCols)
    {
        return cols * TileWidth + (cols - 1) * TileSpacing;
    }

    public static float GetBoardPixelHeight(int rows)
    {
        if (rows <= 0)
            return 0f;

        return rows * TileHeight + (rows - 1) * TileSpacing;
    }

    private int columnCount = Board.DefaultCols;
    private int rowsPerSide = Board.DefaultRowsPerSide;
    private int totalBoardRows = Board.DefaultTotalRows;

    public void InitBoard(int rows, int cols, int totalRows = Board.DefaultTotalRows)
    {
        if (playerBoardRoot == null || enemyBoardRoot == null || tilePrefab == null)
            BattleUIBuilder.Build(this);

        rowsPerSide = rows;
        columnCount = cols;
        totalBoardRows = totalRows;
        ClearTiles();

        BuildSide(enemyBoardRoot, enemyTiles, isPlayerSide: false);
        BuildSide(playerBoardRoot, playerTiles, isPlayerSide: true);
        initialized = true;

        layout?.Configure(rowsPerSide);
    }

    public void RefreshBoard(Board board)
    {
        int sideRows = board.rowCount / 2;
        if (!initialized
            || rowsPerSide != sideRows
            || columnCount != board.columnCount
            || totalBoardRows != board.rowCount)
        {
            InitBoard(sideRows, board.columnCount, board.rowCount);
        }

        RefreshSide(board, isPlayerSide: true);
        RefreshSide(board, isPlayerSide: false);
    }

    public void RefreshTile(Vector2Int pos, bool isPlayerSide, Board board)
    {
        Dictionary<Vector2Int, TileView> tiles = isPlayerSide ? playerTiles : enemyTiles;
        if (!tiles.TryGetValue(pos, out TileView tile))
            return;

        tile.SetTileState(board.GetTile(pos));
        Unit unit = board.GetUnitAt(pos);
        if (unit != null)
            tile.SetUnit(unit, unitCardPrefab);
        else
            tile.ClearUnit();
    }

    public void SetTileHighlight(Vector2Int pos, bool isPlayerSide, TileView.HighlightState state)
    {
        Dictionary<Vector2Int, TileView> tiles = isPlayerSide ? playerTiles : enemyTiles;
        if (tiles.TryGetValue(pos, out TileView tile))
            tile.SetHighlight(state);
    }

    public void ClearAllHighlights()
    {
        foreach (TileView tile in playerTiles.Values)
            tile.SetHighlight(TileView.HighlightState.None);

        foreach (TileView tile in enemyTiles.Values)
            tile.SetHighlight(TileView.HighlightState.None);
    }

    public void UpdatePlayerHP(int current, int max) => playerHPBar?.SetHP(current, max);

    public void UpdateBossHP(int current, int max) => bossHPBar?.SetHP(current, max);

    public void UpdateEnemySummonerName(string displayName)
    {
        if (bossHPBar == null || string.IsNullOrEmpty(displayName))
            return;

        bossHPBar.Configure(displayName, ColorConstants.BossHPBarFill);
    }

    public void EnsureDangerWarningUI()
    {
        if (dangerWarningPanel != null)
            return;

        Transform parent = layout != null && layout.centerColumn != null
            ? layout.centerColumn
            : transform;

        var panelGo = new GameObject("DangerWarningPanel", typeof(RectTransform));
        panelGo.transform.SetParent(parent, false);
        var panelRect = panelGo.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = new Vector2(0f, 28f);
        panelRect.sizeDelta = new Vector2(GetBoardPixelWidth(columnCount) + 40f, 48f);

        var bg = panelGo.AddComponent<Image>();
        bg.color = ColorConstants.DangerWarningBg;
        UISetup.DisableRaycast(bg);

        dangerWarningText = UISetup.CreateText(panelGo.transform, "WarningText", 18, TextAlignmentOptions.Center);
        var textRect = dangerWarningText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10f, 4f);
        textRect.offsetMax = new Vector2(-10f, -4f);
        dangerWarningText.color = Color.white;
        dangerWarningText.textWrappingMode = TextWrappingModes.Normal;

        dangerWarningPanel = panelGo;
        dangerWarningPanel.SetActive(false);
    }

    public void ShowDangerWarning(string message)
    {
        EnsureDangerWarningUI();
        if (dangerWarningPanel == null || dangerWarningText == null)
            return;

        BattleUIFonts.Apply(dangerWarningText);
        dangerWarningText.text = message ?? string.Empty;
        dangerWarningPanel.SetActive(true);
        dangerWarningPanel.transform.SetAsLastSibling();

        if (dangerFlashRoutine != null)
            StopCoroutine(dangerFlashRoutine);
        dangerFlashRoutine = StartCoroutine(FlashDangerWarning());
    }

    public void HideDangerWarning()
    {
        if (dangerFlashRoutine != null)
        {
            StopCoroutine(dangerFlashRoutine);
            dangerFlashRoutine = null;
        }

        if (dangerWarningPanel != null)
            dangerWarningPanel.SetActive(false);
    }

    private IEnumerator FlashDangerWarning()
    {
        Image bg = dangerWarningPanel != null ? dangerWarningPanel.GetComponent<Image>() : null;
        if (bg == null)
            yield break;

        Color baseColor = ColorConstants.DangerWarningBg;
        Color flashColor = new Color(0.75f, 0.05f, 0.05f, 0.72f);

        while (dangerWarningPanel != null && dangerWarningPanel.activeSelf)
        {
            float t = (Mathf.Sin(Time.time * 4f) + 1f) * 0.5f;
            bg.color = Color.Lerp(baseColor, flashColor, t);
            yield return null;
        }
    }

    public IEnumerator AnimateUnitMove(Vector2Int from, Vector2Int to, bool isPlayerSide, float duration)
    {
        Dictionary<Vector2Int, TileView> tiles = isPlayerSide ? playerTiles : enemyTiles;
        Transform animRoot = isPlayerSide ? playerBoardRoot : enemyBoardRoot;
        if (animRoot == null || !tiles.TryGetValue(from, out TileView fromTile) || !tiles.TryGetValue(to, out TileView toTile))
            yield break;

        UnitCardView card = fromTile.DetachUnitCardForAnimation();
        if (card == null)
            yield break;

        RectTransform cardRect = card.transform as RectTransform;
        RectTransform fromRect = fromTile.transform as RectTransform;
        RectTransform toRect = toTile.transform as RectTransform;
        if (cardRect == null || fromRect == null || toRect == null)
        {
            Destroy(card.gameObject);
            yield break;
        }

        cardRect.SetParent(animRoot, worldPositionStays: true);
        Vector3 startWorld = fromRect.position;
        Vector3 endWorld = toRect.position;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            cardRect.position = Vector3.Lerp(startWorld, endWorld, t);
            yield return null;
        }

        cardRect.position = endWorld;
        Destroy(card.gameObject);
    }

    public IEnumerator PlayAttackFlash(Vector2Int pos, bool isPlayerSide, float duration)
    {
        Dictionary<Vector2Int, TileView> tiles = isPlayerSide ? playerTiles : enemyTiles;
        if (!tiles.TryGetValue(pos, out TileView tile))
            yield break;

        SetTileHighlight(pos, isPlayerSide, TileView.HighlightState.Selected);
        yield return new WaitForSeconds(duration);
        SetTileHighlight(pos, isPlayerSide, TileView.HighlightState.None);
    }

    public IEnumerator PlaySummonPop(Vector2Int pos, bool isPlayerSide, float duration)
    {
        Dictionary<Vector2Int, TileView> tiles = isPlayerSide ? playerTiles : enemyTiles;
        if (!tiles.TryGetValue(pos, out TileView tile))
            yield break;

        yield return tile.PlaySummonPop(duration);
    }

    public bool IsEmpty(Vector2Int pos)
    {
        BattleManager manager = BattleManager.Instance;
        if (manager?.board == null)
            return false;

        return manager.board.IsPlayerTerritory(pos) && manager.board.IsEmpty(pos);
    }

    private void BuildSide(Transform root, Dictionary<Vector2Int, TileView> tileMap, bool isPlayerSide)
    {
        if (root == null || tilePrefab == null)
            return;

        int minRow = isPlayerSide ? 0 : totalBoardRows / 2;
        int maxRow = isPlayerSide ? totalBoardRows / 2 - 1 : totalBoardRows - 1;

        float gridWidth = GetBoardPixelWidth(columnCount);
        float gridHeight = GetBoardPixelHeight(rowsPerSide);
        float startX = -gridWidth * 0.5f + TileWidth * 0.5f;
        float startY = gridHeight * 0.5f - TileHeight * 0.5f;

        int visualRow = 0;
        for (int y = maxRow; y >= minRow; y--, visualRow++)
            CreateRow(root, tileMap, y, visualRow, startX, startY, isPlayerSide);
    }

    private void CreateRow(
        Transform root,
        Dictionary<Vector2Int, TileView> tileMap,
        int boardRow,
        int visualRow,
        float startX,
        float startY,
        bool isPlayerSide)
    {
        for (int x = 0; x < columnCount; x++)
        {
            var pos = new Vector2Int(x, boardRow);
            GameObject go = Instantiate(tilePrefab, root);
            go.SetActive(true);
            go.name = $"Tile_{x}_{boardRow}";

            RectTransform rect = go.GetComponent<RectTransform>();
            float px = startX + x * (TileWidth + TileSpacing);
            float py = startY - visualRow * (TileHeight + TileSpacing);
            rect.anchoredPosition = new Vector2(px, py);
            rect.sizeDelta = new Vector2(TileWidth, TileHeight);

            TileView view = go.GetComponent<TileView>();
            view.Configure(unitCardPrefab);

            TileClickHandler clickHandler = go.GetComponent<TileClickHandler>();
            if (clickHandler == null)
                clickHandler = go.AddComponent<TileClickHandler>();
            clickHandler.gridPos = pos;
            clickHandler.isPlayerSide = isPlayerSide;

            tileMap[pos] = view;
        }
    }

    private void RefreshSide(Board board, bool isPlayerSide)
    {
        Dictionary<Vector2Int, TileView> tiles = isPlayerSide ? playerTiles : enemyTiles;
        foreach (KeyValuePair<Vector2Int, TileView> entry in tiles)
            RefreshTile(entry.Key, isPlayerSide, board);
    }

    private void ClearTiles()
    {
        ClearTileMap(playerTiles);
        ClearTileMap(enemyTiles);
        initialized = false;
    }

    private static void ClearTileMap(Dictionary<Vector2Int, TileView> tileMap)
    {
        foreach (TileView tile in tileMap.Values)
        {
            if (tile != null)
                Destroy(tile.gameObject);
        }

        tileMap.Clear();
    }
}
