using System;
using UnityEngine;

/// <summary>
/// Editor / Play 模式下在 Game 视图底部提供指令输入框（替代 Console.ReadLine）。
/// 挂到 BattleManager 同一物体上，或由 BattleManager 自动添加。
/// </summary>
[DisallowMultipleComponent]
public class BattleInputPanel : MonoBehaviour
{
    private BattleManager battleManager;
    private string inputBuffer = string.Empty;
    private string statusLine = string.Empty;
    private bool acceptingInput;
    private GUIStyle panelStyle;
    private GUIStyle labelStyle;
    private GUIStyle fieldStyle;
    private GUIStyle buttonStyle;
    private bool stylesReady;

    public void Initialize(BattleManager manager)
    {
        battleManager = manager;
    }

    public void BeginWaiting(string prompt = "> 等待输入...")
    {
        acceptingInput = true;
        statusLine = prompt;
        inputBuffer = string.Empty;
    }

    public void EndWaiting(string message = "玩家回合结束")
    {
        acceptingInput = false;
        statusLine = message;
        inputBuffer = string.Empty;
    }

    /*
    private void OnGUI()
    {
        if (!stylesReady)
            InitStyles();

        const float panelHeight = 120f;
        var panelRect = new Rect(10f, Screen.height - panelHeight - 10f, Screen.width - 20f, panelHeight);

        GUI.Box(panelRect, GUIContent.none, panelStyle);

        GUILayout.BeginArea(new Rect(panelRect.x + 12f, panelRect.y + 8f, panelRect.width - 24f, panelRect.height - 16f));

        GUILayout.Label("战斗指令输入（Game 视图）", labelStyle);
        GUILayout.Label(statusLine, labelStyle);

        GUI.SetNextControlName("BattleCommandField");
        inputBuffer = GUILayout.TextField(inputBuffer, fieldStyle, GUILayout.Height(28f));

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("执行 (Enter)", buttonStyle, GUILayout.Width(120f), GUILayout.Height(26f)))
            Submit();

        if (GUILayout.Button("帮助 help", buttonStyle, GUILayout.Width(100f), GUILayout.Height(26f)))
            SubmitPreset("help");

        if (GUILayout.Button("棋盘 board", buttonStyle, GUILayout.Width(100f), GUILayout.Height(26f)))
            SubmitPreset("board");

        if (GUILayout.Button("结束回合 er", buttonStyle, GUILayout.Width(110f), GUILayout.Height(26f)))
            SubmitPreset("er");
        GUILayout.EndHorizontal();

        GUILayout.Label("示例: s h 0 | u 0 1 | s b 0 1 | m 1 1 | a | es | er", labelStyle);

        GUILayout.EndArea();

        if (!acceptingInput)
            return;

        var current = Event.current;
        if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Return)
        {
            Submit();
            current.Use();
        }

        if (acceptingInput && GUI.GetNameOfFocusedControl() != "BattleCommandField")
            GUI.FocusControl("BattleCommandField");
    }
    */

    private void Submit()
    {
        if (!acceptingInput || battleManager == null)
            return;

        if (string.IsNullOrWhiteSpace(inputBuffer))
            return;

        string command = inputBuffer.Trim();
        inputBuffer = string.Empty;
        battleManager.SubmitPlayerCommand(command);
    }

    private void SubmitPreset(string command)
    {
        if (!acceptingInput || battleManager == null)
            return;

        inputBuffer = command;
        Submit();
    }

    private void InitStyles()
    {
        panelStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = MakeTexture(2, 2, new Color(0f, 0f, 0f, 0.82f)) }
        };

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            normal = { textColor = Color.white }
        };

        fieldStyle = new GUIStyle(GUI.skin.textField)
        {
            fontSize = 14
        };

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12
        };

        stylesReady = true;
    }

    private static Texture2D MakeTexture(int width, int height, Color color)
    {
        var pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = color;

        var texture = new Texture2D(width, height);
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
}
