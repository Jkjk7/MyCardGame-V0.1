using System;
using UnityEngine;

public partial class BattleManager
{
    public void ExecuteUnitAttackExternal(Unit attacker, Unit target = null, bool ignoreAttackLimit = false)
    {
        ExecuteUnitAttack(attacker, target, ignoreAttackLimit);
    }

    private void ExecuteUnitAttack(Unit attacker, Unit explicitTarget = null, bool ignoreAttackLimit = false)
    {
        if (attacker.isPlayerSide && attacker.hasAttackedThisTurn && !ignoreAttackLimit)
        {
            Debug.Log($"[攻击跳过] {attacker.card.name} 本回合已攻击");
            return;
        }

        UpdateUnitAttackStat(attacker);

        if (!CanUnitAttackFromPosition(attacker))
        {
            Debug.Log($"[攻击跳过] {attacker.card.name} 无法攻击（不在可攻击位置）");
            return;
        }

        if (attacker.isPlayerSide && !ignoreAttackLimit)
            attacker.hasAttackedThisTurn = true;

        int col = attacker.gridPosition.x;
        bool targetIsPlayerSide = !attacker.isPlayerSide;
        int remainingDamage = attacker.currentAttack;
        bool hitAnyUnit = false;

        while (remainingDamage > 0)
        {
            Unit target = board.GetNextUnitInColumn(col, targetIsPlayerSide);
            if (target == null)
                break;

            hitAnyUnit = true;
            if (remainingDamage >= target.currentHealth)
            {
                int absorbed = target.currentHealth;
                remainingDamage -= absorbed;
                Debug.Log($"[攻击] {attacker.card.name}{BattleUtils.FormatPos(attacker.gridPosition)} → {target.card.name}{BattleUtils.FormatPos(target.gridPosition)}，造成 {absorbed} 伤害（消灭）" +
                          (remainingDamage > 0 ? $"，超额 {remainingDamage} 点顺延" : string.Empty));
                if (attacker.isPlayerSide)
                    BattleLog.Info($"[攻击] {attacker.card.name} → {target.card.name}（消灭）");
                target.currentHealth = 0;
                HandleUnitDeath(target);
            }
            else
            {
                target.currentHealth -= remainingDamage;
                Debug.Log($"[攻击] {attacker.card.name}{BattleUtils.FormatPos(attacker.gridPosition)} → {target.card.name}{BattleUtils.FormatPos(target.gridPosition)}，造成 {remainingDamage} 伤害（剩余 {Math.Max(0, target.currentHealth)} 血）");
                if (attacker.isPlayerSide)
                    BattleLog.Info($"[攻击] {attacker.card.name} → {target.card.name}（{remainingDamage} 伤害）");
                remainingDamage = 0;
            }
        }

        if (remainingDamage <= 0)
        {
            SyncBoardViewHP();
            SyncBoardViewAll();
            return;
        }

        string spillLabel = hitAnyUnit ? "（顺延伤害）" : string.Empty;
        if (attacker.isPlayerSide)
        {
            bossHp -= remainingDamage;
            Debug.Log($"[攻击] {attacker.card.name}{BattleUtils.FormatPos(attacker.gridPosition)} → Boss{spillLabel}，造成 {remainingDamage} 伤害（Boss剩余 {Math.Max(0, bossHp)} 血）");
            if (attacker.isPlayerSide)
                BattleLog.Info($"[攻击] {attacker.card.name} → Boss（{remainingDamage} 伤害）");
            TryTriggerSummonerHalfHpPassives();
        }
        else
        {
            playerHp -= remainingDamage;
            Debug.Log($"[攻击] {attacker.card.name}{BattleUtils.FormatPos(attacker.gridPosition)} → 玩家{spillLabel}，造成 {remainingDamage} 伤害（玩家剩余 {Math.Max(0, playerHp)} 血）");
        }

        SyncBoardViewHP();
        SyncBoardViewAll();
    }

    private Unit FindAttackTarget(Unit attacker)
    {
        int col = attacker.gridPosition.x;

        if (attacker.isPlayerSide)
        {
            bool enemySide = false;
            int frontRow = board.GetFrontRow(enemySide);
            Unit front = board.GetUnitAt(new Vector2Int(col, frontRow));
            if (front != null)
                return front;

            for (int y = board.GetTerritoryMinRow(enemySide); y <= board.GetTerritoryMaxRow(enemySide); y++)
            {
                if (y == frontRow)
                    continue;

                Unit back = board.GetUnitAt(new Vector2Int(col, y));
                if (back != null)
                    return back;
            }
        }
        else
        {
            Unit front = board.GetUnitAt(new Vector2Int(col, board.GetFrontRow(true)));
            if (front != null)
                return front;
        }

        return null;
    }

    internal bool CanUnitAttackFromPosition(Unit unit)
    {
        return CanUnitAttackFromPosition(unit, unit.gridPosition);
    }

    internal bool CanUnitAttackFromPosition(Unit unit, Vector2Int pos)
    {
        bool isFront = board.IsFrontRow(pos, unit.isPlayerSide);

        switch (unit.card.attackType)
        {
            case AttackType.Melee:
                return isFront;
            case AttackType.Ranged:
                return !isFront;
            case AttackType.Both:
                return true;
            default:
                return false;
        }
    }

    private void AttackWithUnit(string unitName)
    {
        Unit unit = FindUnitByName(unitName, playerSide: true);
        if (unit == null)
        {
            Debug.Log($"[攻击失败] 场上找不到 {unitName}");
            return;
        }

        ExecuteUnitAttack(unit);
    }

    private void AttackWithAllPlayerUnits()
    {
        foreach (Unit unit in board.GetAllUnits())
        {
            if (unit.isPlayerSide && !unit.hasAttackedThisTurn)
                ExecuteUnitAttack(unit);
        }
    }

    internal void UpdateUnitAttackStat(Unit unit)
    {
        int baseAttack;
        if (unit.card.attackType == AttackType.Both)
        {
            bool isFront = board.IsFrontRow(unit.gridPosition, unit.isPlayerSide);
            baseAttack = isFront ? unit.card.frontAttack : unit.card.backAttack;
        }
        else
        {
            baseAttack = unit.card.attack;
        }

        unit.currentAttack = baseAttack + unit.attackBonus;
    }

    private void ResetAttackFlags(bool playerSide)
    {
        foreach (Unit unit in board.GetAllUnits())
        {
            if (unit.isPlayerSide == playerSide)
                unit.hasAttackedThisTurn = false;
        }
    }

    internal void HandleUnitDeath(Unit unit)
    {
        Vector2Int deadPos = unit.gridPosition;

        if (!unit.isPlayerSide)
        {
            board.RemoveUnit(unit);
            Debug.Log($"  → {unit.card.name} 被消灭");
            if (selectedBoardPos.HasValue && selectedBoardPos.Value == unit.gridPosition)
                ClearSelection();
            SyncBoardViewTile(deadPos);
            return;
        }

        if (unit.card.isDerivedToken)
        {
            board.RemoveUnit(unit);
            Debug.Log($"  → {unit.card.name}（衍生物）消失");
            if (selectedBoardPos.HasValue && selectedBoardPos.Value == unit.gridPosition)
                ClearSelection();
            SyncBoardViewTile(deadPos);
            return;
        }

        int reviveTurns = unit.reviveCounter;
        if (graveyard.TryAdd(unit))
        {
            board.RemoveUnit(unit);
            Debug.Log($"  → {unit.card.name} 进入墓地（复活倒计时 {reviveTurns} 回合）");
        }
        else
        {
            board.RemoveUnit(unit);
            Debug.Log($"  → {unit.card.name} 墓地已满，被消耗");
        }

        if (selectedBoardPos.HasValue && selectedBoardPos.Value == unit.gridPosition)
            ClearSelection();

        SyncBoardViewTile(deadPos);
        SyncPilesView();
    }

    private Unit FindUnitByName(string cardName, bool playerSide)
    {
        foreach (Unit unit in board.GetAllUnits())
        {
            if (unit.isPlayerSide == playerSide && unit.card.name == cardName)
                return unit;
        }

        return null;
    }
}
