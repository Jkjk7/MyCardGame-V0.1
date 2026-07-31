using System;
using System.Collections.Generic;

[Serializable]
public class Card
{
    public string cardId;
    public string name;
    public int cost;
    public CardType cardType;
    public int attack;
    public int health;
    public AttackType attackType = AttackType.Melee;
    /// <summary>仅 AttackType.Both 时使用；Melee/Ranged 忽略。</summary>
    public int frontAttack;
    /// <summary>仅 AttackType.Both 时使用；Melee/Ranged 忽略。</summary>
    public int backAttack;
    /// <summary>是否为衍生物（死亡后直接消失，不进墓地/弃牌堆）。</summary>
    public bool isDerivedToken;
    /// <summary>该随从默认的复活所需回合数，创建 Unit 时复制给 Unit.reviveCounter。</summary>
    public int baseReviveCounter;
    public AIPersonality aiPersonality;
    /// <summary>卡牌归属阵营（我方/敌方），由所属数据文件自动标记。</summary>
    public CardFaction faction = CardFaction.Player;
    /// <summary>卡牌稀有度，仅我方卡牌有意义；公开字段，运行时可修改（如强化、升级）。</summary>
    public CardRarity rarity = CardRarity.Common;
    /// <summary>手牌/牌堆等非场上环境显示的卡牌描述。</summary>
    public string description;
    public List<SpellEffect> effects = new List<SpellEffect>();
    public List<TriggerDefinition> triggers = new List<TriggerDefinition>();

    public Card(
        string name,
        int cost,
        CardType cardType,
        int attack = 0,
        int health = 0,
        AttackType attackType = AttackType.Melee,
        int frontAttack = 0,
        int backAttack = 0,
        bool isDerivedToken = false,
        int baseReviveCounter = 0,
        AIPersonality aiPersonality = null)
    {
        this.name = name;
        this.cost = cost;
        this.cardType = cardType;
        this.attack = attack;
        this.health = health;
        this.attackType = attackType;
        this.frontAttack = frontAttack;
        this.backAttack = backAttack;
        this.isDerivedToken = isDerivedToken;
        this.baseReviveCounter = baseReviveCounter;
        this.aiPersonality = aiPersonality;
    }

    public bool NeedsTargetUnit()
    {
        if (effects == null)
            return false;

        foreach (SpellEffect effect in effects)
        {
            if (effect.needsTargetUnit)
                return true;
        }

        return false;
    }

    public bool NeedsAllyTargetUnit()
    {
        if (effects == null)
            return false;

        foreach (SpellEffect effect in effects)
        {
            if (effect.needsTargetUnit && !effect.targetEnemyUnit && !effect.targetAnyUnit)
                return true;
        }

        return false;
    }

    public bool NeedsEnemyTargetUnit()
    {
        if (effects == null)
            return false;

        foreach (SpellEffect effect in effects)
        {
            if (effect.needsTargetUnit && effect.targetEnemyUnit && !effect.targetAnyUnit)
                return true;
        }

        return false;
    }

    public bool NeedsAnyTargetUnit()
    {
        if (effects == null)
            return false;

        foreach (SpellEffect effect in effects)
        {
            if (effect.needsTargetUnit && effect.targetAnyUnit)
                return true;
        }

        return false;
    }

    public bool NeedsTargetPosition()
    {
        if (effects == null)
            return false;

        foreach (SpellEffect effect in effects)
        {
            if (effect.needsTargetPosition)
                return true;
        }

        return false;
    }

    public Card Clone()
    {
        var clone = (Card)MemberwiseClone();
        clone.effects = new List<SpellEffect>();
        if (effects != null)
        {
            foreach (SpellEffect effect in effects)
                clone.effects.Add(effect.Clone());
        }

        clone.triggers = new List<TriggerDefinition>();
        if (triggers != null)
        {
            foreach (TriggerDefinition trigger in triggers)
                clone.triggers.Add(trigger.Clone());
        }

        return clone;
    }
}

public enum CardType
{
    Unit,
    Spell
}

public enum CardFaction
{
    Player,
    Enemy
}

/// <summary>我方卡牌稀有度，按从低到高排列，可用于奖励、商店、图鉴等展示与筛选。</summary>
public enum CardRarity
{
    Common,
    Rare,
    Epic,
    Legendary
}

public enum AttackType
{
    Melee,
    Ranged,
    Both
}
