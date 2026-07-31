using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class BattleManager
{
    private static class EnemyAnimTiming
    {
        public const float ActionGap = 0.35f;
        public const float MoveDuration = 0.4f;
        public const float AttackWindup = 0.2f;
        public const float AttackDuration = 0.35f;
        public const float SummonPopDuration = 0.25f;
    }

    private EnemySummonerAI summonerAI;
    private BattleMapConfig activeMap;

    private void InitSummonerAI()
    {
        SummonerDefinition summoner = SummonerRegistry.Get(activeMap.summonerId);
        summonerAI = new EnemySummonerAI(summoner, rng);
        InitDangerPhaseTracker(summoner);
    }

    private IEnumerator RunEnemyPhaseAICoroutine()
    {
        Debug.Log("--- 敌方回合 ---");
        BattleLog.Info("--- 敌方回合 ---");
        ResetAttackFlags(playerSide: false);
        ClearEnemySummonSickness();

        BattleContext ctx = CreateBattleContext(isPlayerSide: false);

        EnemyAction summonerAction = summonerAI.ChooseNextAction(board, ctx);
        yield return ExecuteEnemyActionAnimated(summonerAction, ctx);

        foreach (Unit unit in board.GetAllUnits().ToList())
        {
            if (unit.isPlayerSide || unit.card.aiPersonality == null)
                continue;

            if (unit.justSummoned)
            {
                Debug.Log($"[敌方] {unit.card.name} 本回合刚被召唤，跳过行动");
                continue;
            }

            var unitAI = new EnemyUnitAI(unit.card.aiPersonality, rng);
            EnemyUnitTurnPlan plan = unitAI.PlanTurn(unit, board);
            yield return ExecuteEnemyUnitTurnAnimated(plan, ctx);
        }
    }

    private void ClearEnemySummonSickness()
    {
        foreach (Unit unit in board.GetAllUnits())
        {
            if (!unit.isPlayerSide)
                unit.justSummoned = false;
        }
    }

    private IEnumerator ExecuteEnemyUnitTurnAnimated(EnemyUnitTurnPlan plan, BattleContext ctx)
    {
        Unit unit = plan.unit;
        if (unit == null)
            yield break;

        if (plan.moveTo.HasValue)
        {
            Vector2Int from = plan.moveFrom ?? unit.gridPosition;
            Vector2Int to = plan.moveTo.Value;

            EnsureBoardView();
            if (boardView != null)
                yield return boardView.AnimateUnitMove(from, to, isPlayerSide: false, EnemyAnimTiming.MoveDuration);

            board.MoveUnit(from, to);
            UpdateUnitAttackStat(unit);
            SyncBoardViewTiles(from, to);
            Debug.Log($"[敌方移动] {unit.card.name} → {BattleUtils.FormatPos(to)}");
            yield return new WaitForSeconds(EnemyAnimTiming.ActionGap);
        }
        else if (board.BlocksNormalMovement(unit))
        {
            Debug.Log($"[敌方移动] {unit.card.name} 被缠绕，跳过移动");
        }

        if (plan.willAttack)
        {
            EnsureBoardView();
            if (boardView != null)
                yield return boardView.PlayAttackFlash(unit.gridPosition, isPlayerSide: false, EnemyAnimTiming.AttackWindup);

            ExecuteUnitAttackExternal(unit, plan.attackTarget);
            yield return new WaitForSeconds(EnemyAnimTiming.AttackDuration);
        }
        else
        {
            Debug.Log($"[敌方] {unit.card.name} 当前位置无法攻击，跳过");
            yield return new WaitForSeconds(EnemyAnimTiming.ActionGap * 0.5f);
        }
    }

    private IEnumerator ExecuteEnemyActionAnimated(EnemyAction action, BattleContext ctx)
    {
        switch (action.type)
        {
            case EnemyActionType.Summon:
                yield return ExecuteEnemySummonAnimated(action);
                break;
            case EnemyActionType.UseAbility:
                ExecuteEnemyAbility(action, ctx);
                SyncBoardViewAll();
                yield return new WaitForSeconds(EnemyAnimTiming.ActionGap);
                break;
            case EnemyActionType.DoNothing:
                Debug.Log("[敌方] Boss 跳过行动");
                yield return new WaitForSeconds(EnemyAnimTiming.ActionGap * 0.5f);
                break;
        }
    }

    private IEnumerator ExecuteEnemySummonAnimated(EnemyAction action)
    {
        if (action.type != EnemyActionType.Summon)
            yield break;

        int summonCount = action.summonCount > 0 ? action.summonCount : 1;
        List<Vector2Int> positions = action.summonPositions;
        if (positions == null || positions.Count == 0)
            positions = new List<Vector2Int> { action.targetPos };

        Card card = CardRegistry.Get(action.summonCardId);
        int placed = 0;

        foreach (Vector2Int pos in positions)
        {
            if (placed >= summonCount)
                break;

            if (!board.IsEmpty(pos) || !board.IsEnemyTerritory(pos))
                continue;

            Unit unit = new Unit(CardRegistry.Clone(action.summonCardId), pos, isPlayerSide: false);
            unit.justSummoned = true;
            UpdateUnitAttackStat(unit);
            board.PlaceUnit(unit, pos);
            placed++;
            Debug.Log($"[敌方召唤] {card.name} → {BattleUtils.FormatPos(pos)}（{unit.currentHealth}血/{unit.currentAttack}攻，本回合不行动）");
            SyncBoardViewTile(pos);

            EnsureBoardView();
            if (boardView != null)
                yield return boardView.PlaySummonPop(pos, isPlayerSide: false, EnemyAnimTiming.SummonPopDuration);

            yield return new WaitForSeconds(EnemyAnimTiming.ActionGap);
        }

        if (placed == 0)
            Debug.Log($"[敌方召唤失败] 无可用位置召唤 {card.name}");
    }

    private void ExecuteEnemyAbility(EnemyAction action, BattleContext ctx)
    {
        if (string.IsNullOrEmpty(action.abilityId))
            return;

        SummonerAbility ability = SummonerAbilityRegistry.Get(action.abilityId);
        if (!ability.CanExecute(board, ctx))
        {
            Debug.Log($"[Boss技能] {ability.displayName} 条件不满足，跳过");
            return;
        }

        ability.Execute(board, ctx);
    }
}
