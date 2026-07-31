using System;
using System.Collections.Generic;
using UnityEngine;

public static class CardDatabase
{
    // 我方与敌方卡牌分文件管理：新增卡牌时放入对应文件即可自动归入对应阵营。
    private const string PlayerCardsPath = "Cards/player_cards";
    private const string EnemyCardsPath = "Cards/enemy_cards";

    public static Dictionary<string, Card> LoadAll()
    {
        var db = new Dictionary<string, Card>();
        LoadFile(PlayerCardsPath, CardFaction.Player, db);
        LoadFile(EnemyCardsPath, CardFaction.Enemy, db);

        if (db.Count == 0)
            throw new Exception("[CardDatabase] 未加载到任何卡牌，请检查 Resources/Cards 下的数据文件");

        ResolveSummonReferences(db);
        return db;
    }

    private static void LoadFile(string resourcePath, CardFaction faction, Dictionary<string, Card> db)
    {
        TextAsset jsonAsset = Resources.Load<TextAsset>(resourcePath);
        if (jsonAsset == null)
            throw new Exception($"[CardDatabase] 找不到卡牌数据: Resources/{resourcePath}.json");

        CardDatabaseFile file = JsonUtility.FromJson<CardDatabaseFile>(jsonAsset.text);
        if (file?.cards == null || file.cards.Length == 0)
            throw new Exception($"[CardDatabase] {resourcePath}.json 为空");

        foreach (CardDefinitionData definition in file.cards)
        {
            Card card = BuildCard(definition, faction);
            if (db.ContainsKey(card.cardId))
                throw new Exception($"[CardDatabase] 重复卡牌 ID: {card.cardId}");
            db[card.cardId] = card;
        }
    }

    private static Card BuildCard(CardDefinitionData data, CardFaction faction)
    {
        if (string.IsNullOrWhiteSpace(data.id))
            throw new Exception("[CardDatabase] 卡牌缺少 id");

        CardType cardType = ParseCardType(data.type);
        AttackType attackType = ParseAttackType(data.attackType);
        AIPersonality aiPersonality = ParseAIPersonality(data.aiPersonality);

        var card = new Card(
            data.name,
            data.cost,
            cardType,
            data.attack,
            data.health,
            attackType,
            data.frontAttack,
            data.backAttack,
            data.isDerivedToken,
            data.baseReviveCounter,
            aiPersonality)
        {
            cardId = data.id,
            faction = faction,
            rarity = ParseRarity(data.rarity),
            description = data.description ?? string.Empty
        };

        if (data.effects != null)
        {
            foreach (EffectDefinitionData effectData in data.effects)
                card.effects.Add(EffectFactory.Create(effectData));
        }

        if (data.triggers != null)
        {
            foreach (TriggerDefinitionData triggerData in data.triggers)
                card.triggers.Add(BuildTrigger(triggerData));
        }

        return card;
    }

    private static TriggerDefinition BuildTrigger(TriggerDefinitionData data)
    {
        if (string.IsNullOrWhiteSpace(data.eventName))
            throw new Exception("[CardDatabase] 触发器缺少 eventName");

        var trigger = new TriggerDefinition
        {
            gameEvent = ParseGameEvent(data.eventName)
        };

        if (data.conditions != null)
        {
            foreach (ConditionDefinitionData condition in data.conditions)
            {
                trigger.conditions.Add(new TriggerConditionDefinition
                {
                    type = condition.type
                });
            }
        }

        if (data.actions != null)
        {
            foreach (ActionDefinitionData action in data.actions)
            {
                trigger.actions.Add(new TriggerActionDefinition
                {
                    type = action.type,
                    amount = action.amount
                });
            }
        }

        return trigger;
    }

    private static void ResolveSummonReferences(Dictionary<string, Card> db)
    {
        foreach (Card card in db.Values)
        {
            foreach (SpellEffect effect in card.effects)
            {
                if (effect is SummonEffect summon && summon.unitToSummon != null)
                {
                    string unitId = summon.unitToSummon.cardId;
                    if (!db.TryGetValue(unitId, out Card resolved))
                        throw new Exception($"[CardDatabase] Summon 引用了未知卡牌: {unitId}");
                    summon.unitToSummon = resolved;
                }
            }
        }
    }

    private static CardType ParseCardType(string type)
    {
        return type switch
        {
            "Unit" => CardType.Unit,
            "Spell" => CardType.Spell,
            _ => throw new Exception($"[CardDatabase] 未知卡牌类型: {type}")
        };
    }

    private static AttackType ParseAttackType(string type)
    {
        return type switch
        {
            "Melee" => AttackType.Melee,
            "Ranged" => AttackType.Ranged,
            "Both" => AttackType.Both,
            _ => AttackType.Melee
        };
    }

    private static CardRarity ParseRarity(string rarity)
    {
        if (string.IsNullOrWhiteSpace(rarity))
            return CardRarity.Common;

        return rarity switch
        {
            "Common" => CardRarity.Common,
            "Rare" => CardRarity.Rare,
            "Epic" => CardRarity.Epic,
            "Legendary" => CardRarity.Legendary,
            _ => throw new Exception($"[CardDatabase] 未知稀有度: {rarity}")
        };
    }

    private static AIPersonality ParseAIPersonality(string type)
    {
        return type switch
        {
            "Aggressive" => AIPersonality.Aggressive(),
            "Clearer" => AIPersonality.Clearer(),
            "Balanced" => AIPersonality.Balanced(),
            _ => null
        };
    }

    private static GameEvent ParseGameEvent(string eventName)
    {
        if (Enum.TryParse(eventName, out GameEvent gameEvent))
            return gameEvent;

        throw new Exception($"[CardDatabase] 未知触发事件: {eventName}");
    }
}
