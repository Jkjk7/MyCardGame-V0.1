using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 危险节点效果常量与执行器。
/// </summary>
public static class DangerEffectIds
{
    public const string GoblinWarcry = "goblin_warcry";
    public const string TreeRootBurst = "tree_root_burst";
}

public static class DangerEffectConstants
{
    public const int GoblinWarcryAttackBonus = 3;
    public const string EliteRootCardId = "enemy_elite_root";
}

public partial class BattleManager
{
    private DangerPhaseTracker dangerTracker;

    internal void InitDangerPhaseTracker(SummonerDefinition summoner)
    {
        dangerTracker = null;
        if (summoner?.dangerPhase == null || string.IsNullOrEmpty(summoner.dangerPhase.effectId))
            return;

        dangerTracker = new DangerPhaseTracker(summoner.dangerPhase.Clone());
        Debug.Log($"[危险节点] 已启用：循环 {summoner.dangerPhase.cycleLength} 回合，效果 {summoner.dangerPhase.effectId}");
    }

    internal void AccelerateDangerPhase(DangerPhase phase2)
    {
        if (phase2 == null || string.IsNullOrEmpty(phase2.effectId))
            return;

        dangerTracker ??= new DangerPhaseTracker(phase2.Clone());
        dangerTracker.ReplacePhase(phase2.Clone());
        EnsureBoardView();
        boardView?.HideDangerWarning();
        Debug.Log($"[危险节点] 节奏加速：循环改为 {phase2.cycleLength} 回合");
        BattleLog.Info("[危险节点] 大树狂怒，危险节奏加快！");
    }

    internal void TryAccelerateDangerPhaseForActiveSummoner()
    {
        if (activeMap == null)
            return;

        SummonerDefinition summoner = SummonerRegistry.Get(activeMap.summonerId);
        if (summoner?.phase2DangerPhase != null)
            AccelerateDangerPhase(summoner.phase2DangerPhase);
    }

    private void ProcessDangerPhaseAtTurnStart()
    {
        if (dangerTracker == null)
        {
            EnsureBoardView();
            boardView?.HideDangerWarning();
            return;
        }

        DangerPhaseStatus status = dangerTracker.Tick();
        EnsureBoardView();

        switch (status)
        {
            case DangerPhaseStatus.Warning:
            {
                string message = dangerTracker.GetWarningMessage();
                boardView?.ShowDangerWarning(message);
                Debug.Log($"[预警] {message}");
                BattleLog.Info($"[预警] {message}");
                break;
            }
            case DangerPhaseStatus.Trigger:
                boardView?.HideDangerWarning();
                ExecuteDangerEffect(dangerTracker.GetEffectId());
                break;
            default:
                boardView?.HideDangerWarning();
                break;
        }
    }

    private void ExecuteDangerEffect(string effectId)
    {
        if (string.IsNullOrEmpty(effectId))
            return;

        switch (effectId)
        {
            case DangerEffectIds.GoblinWarcry:
                ExecuteGoblinWarcry();
                break;
            case DangerEffectIds.TreeRootBurst:
                ExecuteTreeRootBurst();
                break;
            default:
                Debug.LogWarning($"[DangerEffect] 未知 effectId: {effectId}");
                break;
        }
    }

    private void ExecuteGoblinWarcry()
    {
        int buffed = 0;
        foreach (Unit unit in board.GetAllUnits())
        {
            if (unit.isPlayerSide)
                continue;

            unit.attackBonus += DangerEffectConstants.GoblinWarcryAttackBonus;
            UpdateUnitAttackStat(unit);
            buffed++;
            Debug.Log($"[怒吼] {unit.card.name} 攻击力 +{DangerEffectConstants.GoblinWarcryAttackBonus}，当前 {unit.currentAttack}");
        }

        Debug.Log($"[哥布林怒吼] 所有哥布林攻击力提升！（{buffed} 个单位）");
        BattleLog.Info($"[哥布林怒吼] 敌方全体 +{DangerEffectConstants.GoblinWarcryAttackBonus} 攻击");
        SyncBoardViewAll();
    }

    private void ExecuteTreeRootBurst()
    {
        int entangled = 0;
        foreach (Vector2Int pos in board.GetAllPositions())
        {
            TileState tile = board.GetTile(pos);
            if (tile.type == TileType.Lava)
                continue;

            board.SetTile(pos, TileType.Entangle);
            if (board.GetTile(pos).type == TileType.Entangle)
                entangled++;
        }

        List<Vector2Int> emptyFront = board.GetEmptyCells(playerSide: false)
            .Where(p => board.IsFrontRow(p, isPlayerSide: false))
            .ToList();

        if (emptyFront.Count > 0)
        {
            Vector2Int pos = emptyFront[rng.Next(emptyFront.Count)];
            Unit elite = new Unit(CardRegistry.Clone(DangerEffectConstants.EliteRootCardId), pos, isPlayerSide: false);
            UpdateUnitAttackStat(elite);
            board.PlaceUnit(elite, pos);
            Debug.Log($"[根系爆发] 全场缠绕 {entangled} 格！召唤强化树根到 {BattleUtils.FormatPos(pos)}");
            BattleLog.Info($"[根系爆发] 全场缠绕并召唤强化树根 → {BattleUtils.FormatPos(pos)}");
        }
        else
        {
            Debug.Log($"[根系爆发] 全场缠绕 {entangled} 格！无空位召唤强化树根");
            BattleLog.Info("[根系爆发] 全场缠绕（无空位召唤）");
        }

        SyncBoardViewAll();
    }
}
