using System.Collections.Generic;
using UnityEngine;

public class SummonEffect : SpellEffect
{
    public Card unitToSummon;
    public int count;
    public bool randomPosition;
    public List<Vector2Int> pendingPositions = new List<Vector2Int>();

    public int RemainingPositionsNeeded()
    {
        if (!needsTargetPosition)
            return 0;

        return count - pendingPositions.Count;
    }

    public override bool Validate(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos)
    {
        var emptyCells = ctx.board.GetEmptyCells(ctx.isPlayerSide);
        if (emptyCells.Count < count)
            return false;

        if (randomPosition)
            return true;

        if (!needsTargetPosition)
            return false;

        if (pendingPositions.Count != count)
            return false;

        foreach (Vector2Int pos in pendingPositions)
        {
            if (!ctx.board.IsPlayerTerritory(pos) || !ctx.board.IsEmpty(pos))
                return false;
        }

        return true;
    }

    public override void Execute(BattleContext ctx, Unit selectedUnit, Vector2Int? selectedPos)
    {
        var emptyCells = ctx.board.GetEmptyCells(ctx.isPlayerSide);
        if (emptyCells.Count < count)
        {
            Debug.Log($"[效果失败] 空格不足（需要{count}格，当前 {emptyCells.Count}）");
            return;
        }

        List<Vector2Int> spawnPositions;
        if (randomPosition)
        {
            BattleUtils.Shuffle(emptyCells, ctx.battleManager.rng);
            spawnPositions = emptyCells.GetRange(0, count);
        }
        else
        {
            spawnPositions = new List<Vector2Int>(pendingPositions);
            pendingPositions.Clear();
        }

        string spellName = ctx.playingCard != null ? ctx.playingCard.name : "法术";
        string placementDesc = randomPosition
            ? "随机空格"
            : $"指定空格 {BattleUtils.FormatPosList(spawnPositions)}";
        Debug.Log($"[打出法术] {spellName} → 召唤{count}个{unitToSummon.name}到{placementDesc}");

        foreach (Vector2Int pos in spawnPositions)
        {
            Unit minion = new Unit(BattleUtils.CloneCard(unitToSummon), pos, isPlayerSide: ctx.isPlayerSide);
            ctx.battleManager.UpdateUnitAttackStat(minion);
            ctx.board.PlaceUnit(minion, pos);
            Debug.Log($"  召唤 {unitToSummon.name} → {BattleUtils.FormatPos(pos)}（{minion.currentHealth}血/{minion.currentAttack}攻）");
            ctx.battleManager.SyncBoardViewTile(pos);
        }
    }

    public override SpellEffect Clone()
    {
        var clone = new SummonEffect
        {
            unitToSummon = unitToSummon != null ? BattleUtils.CloneCard(unitToSummon) : null,
            count = count,
            randomPosition = randomPosition
        };
        CopyTargetFlagsTo(clone);
        return clone;
    }
}
