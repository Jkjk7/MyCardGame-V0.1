using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class RelicDefinitionData
{
    public string id;
    public string displayName;
    public int weight = 8;
    public string description;
}

[Serializable]
public class RelicListFile
{
    public RelicDefinitionData[] relics;
}

public class RelicDefinition
{
    public string id;
    public string displayName;
    public int weight = 8;
    public string description;

    public int Price => ShopPriceTable.GetPriceFromWeight(weight);
    public string RarityLabel => ShopPriceTable.GetRelicRarityLabel(weight);
}

public static class RelicRegistry
{
    private static List<RelicDefinition> cached;

    public static RelicDefinition Get(string id)
    {
        EnsureLoaded();
        foreach (RelicDefinition relic in cached)
        {
            if (relic.id == id)
                return relic;
        }

        return null;
    }

    public static List<RelicDefinition> GetAll()
    {
        EnsureLoaded();
        return new List<RelicDefinition>(cached);
    }

    private static void EnsureLoaded()
    {
        if (cached != null)
            return;

        cached = new List<RelicDefinition>();
        TextAsset asset = Resources.Load<TextAsset>(ChapterPaths.Relics);
        if (asset == null)
        {
            LoadFallback();
            return;
        }

        RelicListFile file = JsonUtility.FromJson<RelicListFile>(asset.text);
        if (file?.relics == null || file.relics.Length == 0)
        {
            LoadFallback();
            return;
        }

        foreach (RelicDefinitionData data in file.relics)
        {
            if (string.IsNullOrEmpty(data.id))
                continue;

            cached.Add(new RelicDefinition
            {
                id = data.id,
                displayName = data.displayName,
                weight = data.weight > 0 ? data.weight : 8,
                description = data.description
            });
        }
    }

    private static void LoadFallback()
    {
        cached.Add(new RelicDefinition
        {
            id = "relic_extra_draw",
            displayName = "侦查护符",
            weight = 4,
            description = "每回合开始额外抽 1 张牌。"
        });
    }
}
