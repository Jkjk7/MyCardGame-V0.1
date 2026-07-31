#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class BattleUIFontSetup
{
    private const string OutputPath = "Assets/Resources/BattleUIFont.asset";

    [MenuItem("Battle/Generate Battle UI Font")]
    public static void GenerateBattleUIFont()
    {
        Font sourceFont = LoadSourceFont();
        if (sourceFont == null)
        {
            EditorUtility.DisplayDialog(
                "Battle UI Font",
                "未找到系统中文字体（微软雅黑/黑体等）。请手动将支持中文的 SDF 字体放入 Assets/Resources/BattleUIFont.asset。",
                "确定");
            return;
        }

        EnsureResourcesFolder();

        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OutputPath);
        if (existing != null)
            AssetDatabase.DeleteAsset(OutputPath);

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            36,
            4,
            GlyphRenderMode.SDFAA,
            2048,
            2048,
            AtlasPopulationMode.Dynamic);

        if (fontAsset == null)
        {
            EditorUtility.DisplayDialog("Battle UI Font", "创建 TMP 字体资源失败。", "确定");
            return;
        }

        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        fontAsset.name = "BattleUIFont";

        AssetDatabase.CreateAsset(fontAsset, OutputPath);
        if (fontAsset.material != null)
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        if (fontAsset.atlasTexture != null)
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[BattleUIFontSetup] 已生成 {OutputPath}，使用字体：{sourceFont.name}");
        EditorUtility.DisplayDialog("Battle UI Font", $"已生成字体资源：\n{OutputPath}", "确定");
    }

    private static void EnsureResourcesFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
    }

    private static Font LoadSourceFont()
    {
        string windowsFonts = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Windows), "Fonts");
        string[] paths =
        {
            Path.Combine(windowsFonts, "msyh.ttc"),
            Path.Combine(windowsFonts, "msyhbd.ttc"),
            Path.Combine(windowsFonts, "simhei.ttf"),
            Path.Combine(windowsFonts, "simsun.ttc")
        };

        foreach (string path in paths)
        {
            if (!File.Exists(path))
                continue;

            try
            {
                Font font = new Font(path);
                if (font != null)
                    return font;
            }
            catch
            {
                // try next
            }
        }

        return Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei" }, 36);
    }
}
#endif
