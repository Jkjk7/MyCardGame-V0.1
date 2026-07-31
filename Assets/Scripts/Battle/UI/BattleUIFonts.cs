using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class BattleUIFonts
{
    private static TMP_FontAsset cached;

    public static TMP_FontAsset GetDefault()
    {
        if (cached != null)
            return cached;

        TMP_FontAsset bundled = Resources.Load<TMP_FontAsset>("BattleUIFont");
        if (bundled != null)
        {
            cached = bundled;
            EnsureFallbacks(cached);
            return cached;
        }

        TMP_FontAsset runtime = CreateRuntimeCjkFont();
        if (runtime != null && runtime != TMP_Settings.defaultFontAsset)
        {
            cached = runtime;
            EnsureFallbacks(cached);
        }

        return cached ?? TMP_Settings.defaultFontAsset;
    }

    public static void Apply(TMP_Text text)
    {
        if (text == null)
            return;

        TMP_FontAsset font = GetDefault();
        if (font == null)
            return;

        if (text.font != font)
            text.font = font;

        text.ForceMeshUpdate(true);
    }

    private static void EnsureFallbacks(TMP_FontAsset primary)
    {
        if (primary == null)
            return;

        TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
        if (fallback == null || fallback == primary)
            return;

        if (primary.fallbackFontAssetTable == null)
            primary.fallbackFontAssetTable = new List<TMP_FontAsset>();

        if (!primary.fallbackFontAssetTable.Contains(fallback))
            primary.fallbackFontAssetTable.Add(fallback);
    }

    private static TMP_FontAsset CreateRuntimeCjkFont()
    {
        Font osFont = LoadSystemCjkFont();
        if (osFont == null)
        {
            Debug.LogWarning("[BattleUIFonts] 未找到系统中文字体，中文将显示为方框。可在菜单 Battle/Generate Battle UI Font 生成字体资源。");
            return TMP_Settings.defaultFontAsset;
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            osFont,
            36,
            4,
            GlyphRenderMode.SDFAA,
            2048,
            2048,
            AtlasPopulationMode.Dynamic);

        if (fontAsset == null)
        {
            Debug.LogWarning("[BattleUIFonts] 运行时创建 TMP 字体失败，回退到默认字体。");
            return TMP_Settings.defaultFontAsset;
        }

        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        fontAsset.name = "BattleUI_RuntimeCJK";
        Debug.Log($"[BattleUIFonts] 已使用系统字体创建运行时 CJK 字体：{osFont.name}");
        return fontAsset;
    }

    private static Font LoadSystemCjkFont()
    {
        foreach (string path in GetCjkFontPaths())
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
                // try next path
            }
        }

        string[] names =
        {
            "Microsoft YaHei UI",
            "Microsoft YaHei",
            "SimHei",
            "PingFang SC",
            "Noto Sans CJK SC",
            "Arial Unicode MS"
        };

        return Font.CreateDynamicFontFromOSFont(names, 36);
    }

    private static string[] GetCjkFontPaths()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        string fontsDir = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Windows), "Fonts");
        return new[]
        {
            Path.Combine(fontsDir, "msyh.ttc"),
            Path.Combine(fontsDir, "msyhbd.ttc"),
            Path.Combine(fontsDir, "simhei.ttf"),
            Path.Combine(fontsDir, "simsun.ttc"),
            Path.Combine(fontsDir, "msyh.ttf")
        };
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
        return new[]
        {
            "/System/Library/Fonts/PingFang.ttc",
            "/System/Library/Fonts/STHeiti Light.ttc",
            "/Library/Fonts/Arial Unicode.ttf"
        };
#else
        return new string[0];
#endif
    }
}
