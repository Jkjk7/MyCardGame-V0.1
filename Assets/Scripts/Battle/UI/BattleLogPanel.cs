using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 战斗左下角日志面板，仅显示回合与玩家行动，不显示棋盘/手牌等调试输出。
/// </summary>
public static class BattleLog
{
    private static BattleLogPanel panel;

    public static void Bind(BattleLogPanel logPanel) => panel = logPanel;

    public static void Clear() => panel?.ClearLines();

    public static void Info(string message)
    {
        panel?.AppendLine(message);
        Debug.Log(message);
    }
}

public class BattleLogPanel : MonoBehaviour
{
    private const int MaxLines = 14;

    private TextMeshProUGUI logText;
    private readonly List<string> lines = new List<string>();

    public void Build(Transform parent)
    {
        var root = new GameObject("BattleLogPanel", typeof(RectTransform));
        root.transform.SetParent(parent, false);

        var rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(12f, 12f);
        rect.sizeDelta = new Vector2(300f, 170f);

        var bg = root.AddComponent<Image>();
        bg.color = new Color(0.04f, 0.06f, 0.1f, 0.82f);
        UISetup.DisableRaycast(bg);

        logText = UISetup.CreateText(root.transform, "LogText", 13, TextAlignmentOptions.TopLeft);
        var textRect = logText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10f, 8f);
        textRect.offsetMax = new Vector2(-10f, -8f);
        logText.textWrappingMode = TextWrappingModes.Normal;
        logText.overflowMode = TextOverflowModes.Truncate;

        BattleLog.Bind(this);
    }

    public void ClearLines()
    {
        lines.Clear();
        RefreshText();
    }

    public void AppendLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return;

        lines.Add(line.Trim());
        while (lines.Count > MaxLines)
            lines.RemoveAt(0);

        RefreshText();
    }

    private void RefreshText()
    {
        if (logText == null)
            return;

        var sb = new StringBuilder();
        for (int i = 0; i < lines.Count; i++)
        {
            if (i > 0)
                sb.AppendLine();
            sb.Append(lines[i]);
        }

        logText.text = sb.ToString();
    }

    private void OnDestroy() => BattleLog.Bind(null);
}
