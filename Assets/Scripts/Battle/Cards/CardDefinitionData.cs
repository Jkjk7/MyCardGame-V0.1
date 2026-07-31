using System;
using System.Collections.Generic;

[Serializable]
public class CardDatabaseFile
{
    public CardDefinitionData[] cards;
}

[Serializable]
public class CardDefinitionData
{
    public string id;
    public string name;
    public int cost;
    public string type;
    public int attack;
    public int health;
    public string attackType = "Melee";
    public int frontAttack;
    public int backAttack;
    public bool isDerivedToken;
    public int baseReviveCounter;
    public string aiPersonality;
    /// <summary>我方卡牌稀有度：Common/Rare/Epic/Legendary，留空默认 Common。仅我方卡牌需要填写。</summary>
    public string rarity;
    public string description;
    public EffectDefinitionData[] effects;
    public TriggerDefinitionData[] triggers;
}

[Serializable]
public class EffectDefinitionData
{
    public string type;
    public string unitId;
    public int count;
    public bool randomPosition;
    public int drawCount;
    public int amount;
    public string targetScope;
}

[Serializable]
public class TriggerDefinitionData
{
    public string eventName;
    public ConditionDefinitionData[] conditions;
    public ActionDefinitionData[] actions;
}

[Serializable]
public class ConditionDefinitionData
{
    public string type;
}

[Serializable]
public class ActionDefinitionData
{
    public string type;
    public int amount;
}

[Serializable]
public class TriggerDefinition
{
    public GameEvent gameEvent;
    public List<TriggerConditionDefinition> conditions = new List<TriggerConditionDefinition>();
    public List<TriggerActionDefinition> actions = new List<TriggerActionDefinition>();

    public TriggerDefinition Clone()
    {
        var clone = new TriggerDefinition { gameEvent = gameEvent };
        foreach (TriggerConditionDefinition condition in conditions)
            clone.conditions.Add(condition.Clone());
        foreach (TriggerActionDefinition action in actions)
            clone.actions.Add(action.Clone());
        return clone;
    }
}

[Serializable]
public class TriggerConditionDefinition
{
    public string type;

    public TriggerConditionDefinition Clone() => new TriggerConditionDefinition { type = type };
}

[Serializable]
public class TriggerActionDefinition
{
    public string type;
    public int amount;

    public TriggerActionDefinition Clone() => new TriggerActionDefinition { type = type, amount = amount };
}
