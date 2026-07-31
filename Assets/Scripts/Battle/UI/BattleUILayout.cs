using UnityEngine;

/// <summary>
/// 根据中间栏可用高度动态排布 Boss 血条、棋盘、手牌与玩家血条，避免窗口缩放时重叠。
/// </summary>
public class BattleUILayout : MonoBehaviour
{
    public const float HpBarHeight = 40f;
    public const float HandAreaHeight = 160f;
    public const float BottomPadding = 8f;
    public const float TopPadding = 8f;
    public const float BoardGap = 12f;
    public const float SectionGap = 10f;

    [Header("Regions")]
    public RectTransform centerColumn;
    public RectTransform boardZone;
    public RectTransform handArea;
    public RectTransform bossHpBar;
    public RectTransform playerHpBar;
    public RectTransform boardDivider;
    public Transform enemyBoardRoot;
    public Transform playerBoardRoot;

    private int rowsPerSide = 2;

    public void Configure(int rowsPerSideCount)
    {
        rowsPerSide = Mathf.Max(1, rowsPerSideCount);
        RefreshLayout();
    }

    private void OnRectTransformDimensionsChange() => RefreshLayout();

    private void Start() => RefreshLayout();

    public void RefreshLayout()
    {
        if (centerColumn == null)
            return;

        float boardWidth = BoardView.GetBoardPixelWidth();
        float sideGridHeight = BoardView.GetBoardPixelHeight(rowsPerSide);
        float bottomStackHeight = BottomPadding + HpBarHeight + SectionGap + HandAreaHeight + BottomPadding;
        float topStackHeight = TopPadding + HpBarHeight + TopPadding;

        LayoutBottomStack(boardWidth);
        LayoutTopStack(boardWidth);
        LayoutBoardZone(bottomStackHeight, topStackHeight, boardWidth, sideGridHeight);
    }

    private void LayoutBottomStack(float boardWidth)
    {
        if (playerHpBar != null)
        {
            playerHpBar.anchorMin = new Vector2(0.5f, 0f);
            playerHpBar.anchorMax = new Vector2(0.5f, 0f);
            playerHpBar.pivot = new Vector2(0.5f, 0f);
            playerHpBar.sizeDelta = new Vector2(boardWidth, HpBarHeight);
            playerHpBar.anchoredPosition = new Vector2(0f, BottomPadding);
        }

        if (handArea != null)
        {
            handArea.anchorMin = new Vector2(0.5f, 0f);
            handArea.anchorMax = new Vector2(0.5f, 0f);
            handArea.pivot = new Vector2(0.5f, 0f);
            handArea.sizeDelta = new Vector2(boardWidth + 200f, HandAreaHeight);
            handArea.anchoredPosition = new Vector2(0f, BottomPadding + HpBarHeight + SectionGap);
        }
    }

    private void LayoutTopStack(float boardWidth)
    {
        if (bossHpBar == null)
            return;

        bossHpBar.anchorMin = new Vector2(0.5f, 1f);
        bossHpBar.anchorMax = new Vector2(0.5f, 1f);
        bossHpBar.pivot = new Vector2(0.5f, 1f);
        bossHpBar.sizeDelta = new Vector2(boardWidth, HpBarHeight);
        bossHpBar.anchoredPosition = new Vector2(0f, -TopPadding);
    }

    private void LayoutBoardZone(float bottomReserved, float topReserved, float boardWidth, float sideGridHeight)
    {
        if (boardZone == null)
            return;

        boardZone.anchorMin = Vector2.zero;
        boardZone.anchorMax = Vector2.one;
        boardZone.pivot = new Vector2(0.5f, 0.5f);
        boardZone.offsetMin = new Vector2(0f, bottomReserved);
        boardZone.offsetMax = new Vector2(0f, -topReserved);

        float zoneHeight = boardZone.rect.height;
        if (zoneHeight <= 0f)
            zoneHeight = sideGridHeight * 2f + BoardGap * 2f + 4f;

        float totalBoardHeight = sideGridHeight * 2f + BoardGap * 2f + 2f;
        float scale = zoneHeight >= totalBoardHeight ? 1f : Mathf.Max(0.55f, zoneHeight / totalBoardHeight);

        float scaledSideHeight = sideGridHeight * scale;
        float enemyY = BoardGap + scaledSideHeight * 0.5f;
        float playerY = -(BoardGap + scaledSideHeight * 0.5f);

        if (boardDivider != null)
        {
            boardDivider.SetParent(boardZone, false);
            boardDivider.anchorMin = new Vector2(0.5f, 0.5f);
            boardDivider.anchorMax = new Vector2(0.5f, 0.5f);
            boardDivider.pivot = new Vector2(0.5f, 0.5f);
            boardDivider.sizeDelta = new Vector2(boardWidth + 24f, 2f);
            boardDivider.anchoredPosition = Vector2.zero;
            boardDivider.localScale = Vector3.one;
        }

        LayoutBoardRoot(enemyBoardRoot, enemyY, boardWidth, scaledSideHeight, scale);
        LayoutBoardRoot(playerBoardRoot, playerY, boardWidth, scaledSideHeight, scale);
    }

    private static void LayoutBoardRoot(Transform root, float y, float width, float height, float scale)
    {
        if (root == null)
            return;

        if (root is not RectTransform rect)
            return;

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.localScale = Vector3.one * scale;
    }
}
