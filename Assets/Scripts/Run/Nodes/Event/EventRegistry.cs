using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class EventEffectData
{
    public string type;
    public int value;
    public string cardId;
}

[Serializable]
public class EventChoiceData
{
    public string text;
    public List<EventEffectData> effects = new List<EventEffectData>();
}

[Serializable]
public class EventDefinitionData
{
    public string id;
    public string title;
    public string body;
    public List<EventChoiceData> choices = new List<EventChoiceData>();
}

[Serializable]
public class EventListWrapper
{
    public List<EventDefinitionData> events = new List<EventDefinitionData>();
}

public class EventDefinition
{
    public string id;
    public string title;
    public string body;
    public List<EventChoiceData> choices = new List<EventChoiceData>();
}

public static class EventRegistry
{
    private static List<EventDefinition> cached;

    public static EventDefinition GetRandom(int seed)
    {
        EnsureLoaded();
        if (cached.Count == 0)
            return CreateFallback();

        var rng = new System.Random(seed);
        return cached[rng.Next(cached.Count)];
    }

    private static void EnsureLoaded()
    {
        if (cached != null)
            return;

        cached = new List<EventDefinition>();
        TextAsset asset = Resources.Load<TextAsset>(ChapterPaths.Events);
        if (asset == null)
        {
            cached.Add(CreateFallback());
            return;
        }

        EventListWrapper wrapper = JsonUtility.FromJson<EventListWrapper>(asset.text);
        if (wrapper?.events == null || wrapper.events.Count == 0)
        {
            cached.Add(CreateFallback());
            return;
        }

        foreach (EventDefinitionData data in wrapper.events)
        {
            cached.Add(new EventDefinition
            {
                id = data.id,
                title = data.title,
                body = data.body,
                choices = data.choices ?? new List<EventChoiceData>()
            });
        }
    }

    private static EventDefinition CreateFallback()
    {
        return new EventDefinition
        {
            id = "fallback_shrine",
            title = "神秘神龛",
            body = "你发现一座古老神龛。",
            choices = new List<EventChoiceData>
            {
                new EventChoiceData
                {
                    text = "祈祷（+15 HP）",
                    effects = new List<EventEffectData> { new EventEffectData { type = "Heal", value = 15 } }
                },
                new EventChoiceData
                {
                    text = "离开",
                    effects = new List<EventEffectData>()
                }
            }
        };
    }
}
