using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 点击交互门面：将 UI 事件转发给 BattleManager 的状态机。
/// </summary>
public class PlayerInputHandler : MonoBehaviour
{
    private BattleManager battle;

    private void Awake()
    {
        battle = BattleManager.Instance;
        if (battle == null)
            battle = FindAnyObjectByType<BattleManager>();
    }

    private BattleManager Battle => battle != null ? battle : BattleManager.Instance;

    public Card GetPendingCard() => Battle.GetPendingCard();

    public Unit GetSelectedUnit() => Battle.GetSelectedUnit();

    public InputState GetInputState() => Battle.GetInputState();

    public bool IsSpellInProgress() => Battle.IsSpellInProgress();

    public List<Vector2Int> GetValidPlacements() => Battle.GetValidPlacements();

    public List<Vector2Int> GetValidTargetPositions() => Battle.GetValidTargetPositions();

    public List<(Vector2Int pos, bool isPlayerSide)> GetValidTargetUnits() => Battle.GetValidTargetUnits();

    public List<Vector2Int> GetMovablePositions() => Battle.GetMovablePositions();

    public List<(Vector2Int pos, bool isPlayerSide)> GetAttackableTargets() => Battle.GetAttackableTargets();

    public bool CanPlaceUnitAt(Vector2Int pos) => Battle.CanPlaceUnitAt(pos);

    public bool CanMoveTo(Vector2Int pos) => Battle.CanMoveTo(pos);

    public bool CanAttackTargetAt(Vector2Int pos, bool isPlayerSide) => Battle.CanAttackTargetAt(pos, isPlayerSide);

    public void SelectHandCard(int index) => Battle.SelectHandCard(index);

    public void SelectBoardUnit(Vector2Int pos) => Battle.SelectBoardUnit(pos);

    public void UseCard(Vector2Int pos) => Battle.UseCard(pos);

    public void BeginSpellUse() => Battle.BeginSpellUse();

    public void FeedTargetUnit(Vector2Int pos) => Battle.FeedTargetUnit(pos);

    public void FeedTargetPosition(Vector2Int pos) => Battle.FeedTargetPosition(pos);

    public void AttackTarget(Vector2Int pos) => Battle.AttackTarget(pos);

    public void MoveUnit(Vector2Int pos) => Battle.MoveUnit(pos);

    public void EndTurn() => Battle.EndTurn();

    public void Cancel() => Battle.Cancel();
}
