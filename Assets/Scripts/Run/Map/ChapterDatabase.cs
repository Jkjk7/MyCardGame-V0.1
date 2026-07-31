using System;
using UnityEngine;

[Serializable]
public class ChapterDefinitionData
{
    public string chapterId;
    public int mainlineLength;
    public int minForkCount;
    public int maxForkCount;
    public int minBattles;
    public int maxBattles;
    public int minRewardNodes;
    public int maxRewardNodes;
    public int maxConsecutiveSameType;
    public string bossMapId;
    public int startingHp = 100;
    public int startingGold;
    public float campfireHealRatio = 0.3f;
    public int removeCardCost = 50;
}

public static class ChapterDatabase
{
    private static readonly System.Collections.Generic.Dictionary<string, ChapterDefinition> cache = new();

    public static ChapterDefinition Get(string chapterId = ChapterPaths.Id)
    {
        if (!ChapterPaths.IsSupported(chapterId))
            throw new Exception($"[ChapterDatabase] 暂不支持的章节: {chapterId}");

        if (cache.TryGetValue(chapterId, out ChapterDefinition cached))
            return cached;

        TextAsset asset = Resources.Load<TextAsset>(ChapterPaths.ChapterConfig);
        if (asset == null)
            throw new Exception($"[ChapterDatabase] 找不到章节数据: Resources/{ChapterPaths.ChapterConfig}.json");

        ChapterDefinitionData data = JsonUtility.FromJson<ChapterDefinitionData>(asset.text);
        if (data == null || string.IsNullOrWhiteSpace(data.chapterId))
            throw new Exception("[ChapterDatabase] chapter.json 无效");

        var definition = new ChapterDefinition
        {
            chapterId = data.chapterId,
            mainlineLength = data.mainlineLength,
            minForkCount = data.minForkCount,
            maxForkCount = data.maxForkCount,
            minBattles = data.minBattles,
            maxBattles = data.maxBattles,
            minRewardNodes = data.minRewardNodes,
            maxRewardNodes = data.maxRewardNodes,
            maxConsecutiveSameType = data.maxConsecutiveSameType,
            bossMapId = data.bossMapId,
            startingHp = data.startingHp,
            startingGold = data.startingGold,
            campfireHealRatio = data.campfireHealRatio,
            removeCardCost = data.removeCardCost
        };

        cache[chapterId] = definition;
        return definition;
    }
}
