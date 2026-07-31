using System.Collections.Generic;
using UnityEngine;

public partial class BattleManager
{
    private bool playerTurnEnded;

    public InputState GetInputState() => (InputState)spellTargetState;

    public bool IsSpellInProgress() => spellTargetState != SpellTargetState.None || pendingSpellHandIndex.HasValue;

    public Card GetPendingCard()
    {
        if (pendingSpellHandIndex.HasValue && pendingSpellHandIndex.Value >= 0 && pendingSpellHandIndex.Value < hand.Count)
            return hand[pendingSpellHandIndex.Value];

        if (selectedHandIndex.HasValue && selectedHandIndex.Value >= 0 && selectedHandIndex.Value < hand.Count)
            return hand[selectedHandIndex.Value];

        return null;
    }

    public Unit GetSelectedUnit()
    {
        if (!selectedBoardPos.HasValue)
            return null;

        return board.GetUnitAt(selectedBoardPos.Value);
    }

    public List<Vector2Int> GetValidPlacements()
    {
        Card card = GetPendingCard();
        if (card == null || card.cardType != CardType.Unit || actionPoints < card.cost)
            return new List<Vector2Int>();

        return board.GetEmptyCells(playerSide: true);
    }

    public List<Vector2Int> GetValidTargetPositions()
    {
        var results = new List<Vector2Int>();
        if (!pendingSpellHandIndex.HasValue || pendingSpellHandIndex.Value >= hand.Count)
            return results;

        Card card = hand[pendingSpellHandIndex.Value];
        SummonEffect summon = GetSummonEffectAwaitingPositions(card);
        if (summon != null)
        {
            foreach (Vector2Int pos in board.GetEmptyCells(playerSide: true))
            {
                if (!summon.pendingPositions.Contains(pos))
                    results.Add(pos);
            }

            return results;
        }

        if (card.NeedsTargetPosition())
        {
            foreach (Vector2Int pos in board.GetEmptyCells(playerSide: true))
                results.Add(pos);
        }

        return results;
    }

    public List<(Vector2Int pos, bool isPlayerSide)> GetValidTargetUnits()
    {
        var results = new List<(Vector2Int, bool)>();
        if (!pendingSpellHandIndex.HasValue || pendingSpellHandIndex.Value >= hand.Count)
            return results;

        Card card = hand[pendingSpellHandIndex.Value];
        if (!card.NeedsTargetUnit())
            return results;

        foreach (Unit unit in board.GetAllUnits())
        {
            if (IsValidSpellUnitTargetFor(card, unit))
                results.Add((unit.gridPosition, unit.isPlayerSide));
        }

        return results;
    }

    public List<Vector2Int> GetMovablePositions()
    {
        Unit unit = GetSelectedUnit();
        if (unit == null || board.BlocksNormalMovement(unit) || !CanAffordUnitMove())
            return new List<Vector2Int>();

        return board.GetAdjacentEmptyCells(unit.gridPosition, playerSide: true);
    }

    public List<(Vector2Int pos, bool isPlayerSide)> GetAttackableTargets()
    {
        var results = new List<(Vector2Int, bool)>();
        Unit unit = GetSelectedUnit();
        if (unit == null || unit.hasAttackedThisTurn || !CanUnitAttackFromPosition(unit))
            return results;

        Unit target = FindAttackTarget(unit);
        if (target != null)
        {
            results.Add((target.gridPosition, target.isPlayerSide));
            return results;
        }

        int col = unit.gridPosition.x;
        int frontRow = board.GetFrontRow(isPlayerSide: false);
        results.Add((new Vector2Int(col, frontRow), false));
        return results;
    }

    public bool CanPlaceUnitAt(Vector2Int pos) =>
        GetValidPlacements().Contains(pos);

    public bool CanMoveTo(Vector2Int pos) =>
        GetMovablePositions().Contains(pos);

    public bool CanAttackTargetAt(Vector2Int pos, bool isPlayerSide)
    {
        foreach ((Vector2Int targetPos, bool side) in GetAttackableTargets())
        {
            if (targetPos == pos && side == isPlayerSide)
                return true;
        }

        return false;
    }

    public void SelectHandCard(int index)
    {
        if (spellTargetState != SpellTargetState.None)
        {
            Debug.Log("[选择失败] 法术施放中，请先完成目标选择或取消");
            return;
        }

        if (index < 0 || index >= hand.Count)
        {
            Debug.Log($"[选择失败] 手牌序号无效: {index}（当前手牌数 {hand.Count}）");
            return;
        }

        selectedBoardPos = null;
        selectedHandIndex = index;
        PrintCardOptions(index);
    }

    public void SelectBoardUnit(Vector2Int pos)
    {
        if (spellTargetState != SpellTargetState.None)
            return;

        Unit boardUnit = board.GetUnitAt(pos);
        if (boardUnit == null || !boardUnit.isPlayerSide)
        {
            Debug.Log($"[选择失败] {BattleUtils.FormatPos(pos)} 没有我方随从");
            return;
        }

        selectedHandIndex = null;
        selectedBoardPos = pos;
        PrintUnitOptions(boardUnit);
    }

    public void UseCard(Vector2Int pos)
    {
        if (!selectedHandIndex.HasValue)
        {
            Debug.Log("[使用失败] 请先选择手牌");
            return;
        }

        Card card = hand[selectedHandIndex.Value];
        if (card.cardType != CardType.Unit)
        {
            Debug.Log("[使用失败] 法术卡请通过 BeginSpellUse 使用");
            return;
        }

        if (TryPlayCard(selectedHandIndex.Value, selectedPos: pos))
            SyncHandView();
    }

    public void BeginSpellUse()
    {
        if (!selectedHandIndex.HasValue)
        {
            Debug.Log("[使用失败] 请先选择手牌");
            return;
        }

        Card card = hand[selectedHandIndex.Value];
        if (card.cardType == CardType.Unit)
        {
            Debug.Log("[使用失败] 随从卡请点击空格放置");
            return;
        }

        pendingSpellHandIndex = selectedHandIndex;
        pendingTargetUnit = null;
        pendingTargetPos = null;
        ClearSummonPendingPositions(card);
        AdvanceSpellTargeting();
    }

    public void FeedTargetUnit(Vector2Int pos)
    {
        if (spellTargetState != SpellTargetState.AwaitingUnit)
            return;

        HandleBoardSelect(pos);
        if (spellTargetState == SpellTargetState.None)
            SyncHandView();
    }

    public void FeedTargetPosition(Vector2Int pos)
    {
        if (spellTargetState != SpellTargetState.AwaitingPosition)
            return;

        HandleBoardSelect(pos);
        if (spellTargetState == SpellTargetState.None)
            SyncHandView();
    }

    public void AttackTarget(Vector2Int pos)
    {
        if (!selectedBoardPos.HasValue)
        {
            Debug.Log("[攻击失败] 请先选择场上随从");
            return;
        }

        if (!CanAttackTargetAt(pos, isPlayerSide: false))
        {
            Debug.Log("[攻击失败] 该位置不是可攻击目标");
            return;
        }

        Unit unit = board.GetUnitAt(selectedBoardPos.Value);
        if (unit == null || !unit.isPlayerSide)
        {
            Debug.Log("[攻击失败] 所选位置没有我方随从");
            ClearSelection();
            return;
        }

        ExecuteUnitAttack(unit);
        ClearSelection();
        SyncBoardViewAll();
    }

    public void MoveUnit(Vector2Int pos)
    {
        if (!selectedBoardPos.HasValue)
        {
            Debug.Log("[移动失败] 请先选择场上随从");
            return;
        }

        Unit unit = board.GetUnitAt(selectedBoardPos.Value);
        if (unit == null || !unit.isPlayerSide)
        {
            Debug.Log("[移动失败] 所选位置没有我方随从");
            ClearSelection();
            return;
        }

        if (TryMoveUnit(unit, pos))
        {
            ClearSelection();
            SyncBoardViewAll();
        }
    }

    public void EndTurn()
    {
        EndPlayerTurn();
        playerTurnEnded = true;
        SyncHandView();
    }

    public void Cancel()
    {
        CancelPendingSpell();
        ClearSelection();
        Debug.Log("已取消");
        SyncHandView();
    }

    internal void SignalPlayerTurnReady()
    {
        playerTurnEnded = false;
    }

    private System.Collections.IEnumerator WaitForPlayerTurnEndCoroutine()
    {
        SignalPlayerTurnReady();
        EnsureBattleInputController();
        battleInputController?.SetInputEnabled(true);

        while (!playerTurnEnded)
            yield return null;

        battleInputController?.SetInputEnabled(false);
    }
}
