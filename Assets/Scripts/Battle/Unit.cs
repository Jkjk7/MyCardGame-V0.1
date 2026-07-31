using System.Collections.Generic;
using UnityEngine;

public class Unit
{
    public Card card;
    public int currentHealth;
    public int currentAttack;
    public Vector2Int gridPosition;
    public bool isPlayerSide;
    public bool hasAttackedThisTurn;
    /// <summary>敌方随从召唤当回合为 true，本回合跳过行动；下一敌方回合开始时清除。</summary>
    public bool justSummoned;
    /// <summary>复活倒计时回合数，创建时从 card.baseReviveCounter 复制；战斗中可被 buff 修改，死亡入墓时该值会被墓地单独记录。</summary>
    public int reviveCounter;
    /// <summary>战斗中的攻击力加成（Boss 技能等），UpdateUnitAttackStat 会叠加到基础攻击上。</summary>
    public int attackBonus;
    public List<UnitPassive> passives = new List<UnitPassive>();

    public Unit(Card card, Vector2Int gridPosition, bool isPlayerSide)
    {
        this.card = card;
        this.currentHealth = card.health;
        this.currentAttack = CardDisplay.GetAttack(card);
        this.gridPosition = gridPosition;
        this.isPlayerSide = isPlayerSide;
        this.hasAttackedThisTurn = false;
        this.justSummoned = false;
        this.reviveCounter = card.baseReviveCounter;

        if (card.triggers != null)
        {
            foreach (TriggerDefinition trigger in card.triggers)
                passives.Add(new GenericTriggerPassive(this, trigger));
        }
    }

    public void OnEnterField()
    {
        foreach (UnitPassive passive in passives)
            passive.OnEnterField();
    }

    public void OnLeaveField()
    {
        foreach (UnitPassive passive in passives)
            passive.OnLeaveField();
    }
}
