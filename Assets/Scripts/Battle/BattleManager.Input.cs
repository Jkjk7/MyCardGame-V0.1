using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public partial class BattleManager
{
    /*
    private IEnumerator RunInputLoopCoroutine()
    {
        while (true)
        {
            yield return WaitForPlayerCommand();

            if (string.IsNullOrWhiteSpace(pendingCommand))
                continue;

            if (ProcessPlayerCommand(pendingCommand))
            {
                inputPanel.EndWaiting();
                break;
            }
        }
    }
    */

    private bool ProcessPlayerCommand(string input)
    {
        string[] parts = input.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string cmd = parts[0].ToLowerInvariant();

        if (cmd == "er")
        {
            EndPlayerTurn();
            return true;
        }

        if (cmd == "es")
        {
            CancelPendingSpell();
            ClearSelection();
            Debug.Log("已取消");
            return false;
        }

        if (cmd == "help")
        {
            LogInputHelp();
            return false;
        }

        if (cmd == "board")
        {
            PrintBoardState();
            return false;
        }

        if (cmd == "s")
        {
            HandleSelect(parts);
            return false;
        }

        if (spellTargetState != SpellTargetState.None)
        {
            Debug.Log("[提示] 法术施放中，请用 s b <x> <y> 选择目标，或 es 取消");
            return false;
        }

        if (cmd == "u")
        {
            HandleUseCommand(parts);
            return false;
        }

        if (cmd == "a")
        {
            HandleAttackCommand();
            return false;
        }

        if (cmd == "m")
        {
            HandleMoveCommand(parts);
            return false;
        }

        if (cmd == "sf")
        {
            ShuffleDiscardIntoDrawPile();
            return false;
        }

        Debug.Log("[未知指令] 可用: s / u / a / m / sf / es / er / board / help");
        return false;
    }

    private void HandleSelect(string[] parts)
    {
        if (parts.Length < 2)
        {
            Debug.Log("[选择失败] 用法: s h <序号> 或 s b <x> <y>");
            return;
        }

        string target = parts[1].ToLowerInvariant();

        if (target == "h")
        {
            if (spellTargetState != SpellTargetState.None)
            {
                Debug.Log("[选择失败] 法术施放中，请先完成目标选择或 es 取消");
                return;
            }

            if (parts.Length < 3 || !BattleUtils.TryParseInt(parts[2], out int index))
            {
                Debug.Log("[选择失败] 用法: s h <手牌序号>");
                return;
            }

            SelectHandCard(index);
            return;
        }

        if (target == "b")
        {
            if (parts.Length < 4 || !BattleUtils.TryParseInt(parts[2], out int x) || !BattleUtils.TryParseInt(parts[3], out int y))
            {
                Debug.Log("[选择失败] 用法: s b <x> <y>");
                return;
            }

            var pos = new Vector2Int(x, y);
            HandleBoardSelect(pos);
            return;
        }

        Debug.Log("[选择失败] 用法: s h <序号> 或 s b <x> <y>");
    }

    internal void HandleBoardSelect(Vector2Int pos)
    {
        if (spellTargetState == SpellTargetState.AwaitingUnit)
        {
            Unit unit = board.GetUnitAt(pos);
            if (unit == null)
            {
                Debug.Log($"[选择失败] {BattleUtils.FormatPos(pos)} 没有随从");
                return;
            }

            if (!IsValidSpellUnitTarget(unit))
            {
                Debug.Log($"[选择失败] {BattleUtils.FormatPos(pos)} 不是有效的法术目标");
                return;
            }

            pendingTargetUnit = unit;
            Debug.Log($"[法术目标] 已选择随从: {unit.card.name} @ {BattleUtils.FormatPos(pos)}");
            AdvanceSpellTargeting();
            return;
        }

        if (spellTargetState == SpellTargetState.AwaitingPosition)
        {
            if (!pendingSpellHandIndex.HasValue)
                return;

            Card pendingCard = hand[pendingSpellHandIndex.Value];
            SummonEffect summon = GetSummonEffectAwaitingPositions(pendingCard);

            if (summon != null)
            {
                if (!board.IsPlayerTerritory(pos) || !board.IsEmpty(pos))
                {
                    Debug.Log($"[选择失败] {BattleUtils.FormatPos(pos)} 不是可用的目标空格");
                    return;
                }

                if (summon.pendingPositions.Contains(pos))
                {
                    Debug.Log("该格子已被选择，请重新选择");
                    return;
                }

                summon.pendingPositions.Add(pos);

                if (summon.RemainingPositionsNeeded() > 0)
                {
                    spellTargetState = SpellTargetState.AwaitingPosition;
                    Debug.Log($"[{pendingCard.name}] 已选择 {summon.pendingPositions.Count}/{summon.count} 个位置，请选择第 {summon.pendingPositions.Count + 1} 个格子（s b x y）");
                    return;
                }

                spellTargetState = SpellTargetState.None;
                int handIndex = pendingSpellHandIndex.Value;
                Unit targetUnit = pendingTargetUnit;
                if (!TryPlayCard(handIndex, targetUnit))
                    CancelPendingSpell();
                else
                    SyncHandView();
                return;
            }

            if (!board.IsPlayerTerritory(pos) || !board.IsEmpty(pos))
            {
                Debug.Log($"[选择失败] {BattleUtils.FormatPos(pos)} 不是可用的目标空格");
                return;
            }

            pendingTargetPos = pos;
            Debug.Log($"[法术目标] 已选择位置: {BattleUtils.FormatPos(pos)}");
            AdvanceSpellTargeting();
            return;
        }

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

    private void HandleUseCommand(string[] parts)
    {
        if (!selectedHandIndex.HasValue)
        {
            Debug.Log("[使用失败] 请先 s h <序号> 选择手牌");
            return;
        }

        Card card = hand[selectedHandIndex.Value];

        if (card.cardType == CardType.Unit)
        {
            if (parts.Length < 3 || !BattleUtils.TryParseInt(parts[1], out int x) || !BattleUtils.TryParseInt(parts[2], out int y))
            {
                Debug.Log("[使用失败] 用法: u <x> <y>");
                return;
            }

            if (TryPlayCard(selectedHandIndex.Value, selectedPos: new Vector2Int(x, y)))
                SyncHandView();
            return;
        }

        if (parts.Length > 1)
            Debug.Log("[提示] 法术卡只需输入 u，目标通过后续 s b 选择");

        BeginSpellUse();
    }

    private void AdvanceSpellTargeting()
    {
        if (!pendingSpellHandIndex.HasValue)
            return;

        Card card = hand[pendingSpellHandIndex.Value];

        if (card.NeedsTargetUnit() && pendingTargetUnit == null)
        {
            spellTargetState = SpellTargetState.AwaitingUnit;
            string targetHint = card.NeedsAnyTargetUnit()
                ? "任意随从"
                : card.NeedsEnemyTargetUnit() ? "敌方随从" : "我方随从";
            Debug.Log($"请用 s b <x> <y> 选择要施法的{targetHint}");
            return;
        }

        SummonEffect summon = GetSummonEffectAwaitingPositions(card);
        if (summon != null)
        {
            spellTargetState = SpellTargetState.AwaitingPosition;
            Debug.Log($"[{card.name}] 请用 s b <x> <y> 选择第 1/{summon.count} 个召唤位置");
            return;
        }

        if (card.NeedsTargetPosition() && !pendingTargetPos.HasValue)
        {
            spellTargetState = SpellTargetState.AwaitingPosition;
            Debug.Log("请用 s b <x> <y> 选择目标位置（可为空格）");
            return;
        }

        spellTargetState = SpellTargetState.None;
        int handIndex = pendingSpellHandIndex.Value;
        Unit targetUnit = pendingTargetUnit;
        Vector2Int? targetPos = pendingTargetPos;

        if (!TryPlayCard(handIndex, targetUnit, targetPos))
            CancelPendingSpell();
        else
            SyncHandView();
    }

    private void HandleAttackCommand()
    {
        if (!selectedBoardPos.HasValue)
        {
            Debug.Log("[攻击失败] 请先 s b <x> <y> 选择场上随从");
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

    private void HandleMoveCommand(string[] parts)
    {
        if (!selectedBoardPos.HasValue)
        {
            Debug.Log("[移动失败] 请先 s b <x> <y> 选择场上随从");
            return;
        }

        if (parts.Length < 3 || !BattleUtils.TryParseInt(parts[1], out int x) || !BattleUtils.TryParseInt(parts[2], out int y))
        {
            Debug.Log("[移动失败] 用法: m <x> <y>（目标格须与当前位置相邻）");
            return;
        }

        Unit unit = board.GetUnitAt(selectedBoardPos.Value);
        if (unit == null || !unit.isPlayerSide)
        {
            Debug.Log("[移动失败] 所选位置没有我方随从");
            ClearSelection();
            return;
        }

        if (TryMoveUnit(unit, new Vector2Int(x, y)))
        {
            ClearSelection();
            SyncBoardViewAll();
        }
    }

    private void PrintCardOptions(int index)
    {
        Card card = hand[index];
        var sb = new StringBuilder();
        sb.AppendLine($"[已选手牌 #{index}] {card.name}（{card.cost}费，{card.cardType}）");

        bool canAfford = actionPoints >= card.cost;
        sb.AppendLine(canAfford ? $"  行动点: 足够（需要 {card.cost}，剩余 {actionPoints}）" : $"  行动点: 不足（需要 {card.cost}，剩余 {actionPoints}）");

        if (card.cardType == CardType.Unit)
        {
            AppendUnitCardStats(sb, card);
            List<Vector2Int> places = canAfford ? board.GetEmptyCells(playerSide: true) : new List<Vector2Int>();
            sb.AppendLine(canAfford && places.Count > 0
                ? $"  可放置: {BattleUtils.FormatPosList(places)}"
                : "  可放置: 无");
            sb.AppendLine("  指令: u <x> <y> 放置 | es 取消选择");
        }
        else
        {
            AppendSpellCardOptions(sb, card, canAfford);
        }

        Debug.Log(sb.ToString());
    }

    private void AppendSpellCardOptions(StringBuilder sb, Card card, bool canAfford)
    {
        foreach (SpellEffect effect in card.effects)
        {
            if (effect is SummonEffect summon)
            {
                int emptyCount = board.GetEmptyCells(playerSide: true).Count;
                string placement = summon.randomPosition
                    ? "随机空格"
                    : summon.count > 1
                        ? $"逐个指定{summon.count}个空格"
                        : "指定空格";
                sb.AppendLine(canAfford && emptyCount >= summon.count
                    ? $"  可打出: 是（召唤{summon.count}个{summon.unitToSummon.name}到{placement}，当前空格 {emptyCount}）"
                    : $"  可打出: 否（需要{summon.count}个我方空格，当前 {emptyCount}）");
            }
            else if (effect is MoveEffect)
            {
                sb.AppendLine("  效果: 移动一个我方随从到任意我方空格");
            }
            else if (effect is DrawEffect draw)
            {
                sb.AppendLine($"  效果: 抽 {draw.drawCount} 张牌");
            }
            else if (effect is KnockbackEffect)
            {
                sb.AppendLine("  效果: 令一个敌方随从后退一格");
            }
            else if (effect is EmpowerEffect empower)
            {
                sb.AppendLine($"  效果: 使任意一名随从获得 +{empower.amount} 攻击力");
            }
            else if (effect is HealEffect heal)
            {
                sb.AppendLine($"  效果: 治疗 {heal.amount} 点生命");
            }
        }

        if (!card.NeedsTargetUnit() && !card.NeedsTargetPosition())
        {
            sb.AppendLine("  指令: u 打出 | es 取消选择");
            return;
        }

        sb.AppendLine("  指令: u 使用（随后按提示选择目标）| es 取消选择");
        if (card.NeedsTargetUnit())
            sb.AppendLine("  流程: u → s b 选随从" + (card.NeedsTargetPosition() ? " → s b 选目标空格" : ""));

        SummonEffect summonEffect = null;
        foreach (SpellEffect effect in card.effects)
        {
            if (effect is SummonEffect summon && summon.needsTargetPosition)
            {
                summonEffect = summon;
                break;
            }
        }

        if (summonEffect != null && summonEffect.count > 1)
            sb.AppendLine($"  流程: u → 连续 {summonEffect.count} 次 s b 选召唤空格");
    }

    private void PrintUnitOptions(Unit unit)
    {
        UpdateUnitAttackStat(unit);
        var sb = new StringBuilder();
        sb.AppendLine($"[已选随从] {unit.card.name} @ {BattleUtils.FormatPos(unit.gridPosition)}");
        sb.AppendLine($"  状态: {unit.currentHealth}血 / {unit.currentAttack}攻");

        if (unit.hasAttackedThisTurn)
        {
            sb.AppendLine("  攻击: 本回合已攻击");
        }
        else if (!CanUnitAttackFromPosition(unit))
        {
            sb.AppendLine($"  攻击: 不可用（{DescribeAttackPositionRule(unit)}）");
        }
        else
        {
            string targetDesc = DescribeAttackTarget(unit);
            sb.AppendLine($"  攻击: 可用 → {targetDesc}");
            sb.AppendLine("  指令: a 攻击");
        }

        List<Vector2Int> moveDests = CanAffordUnitMove() && !board.BlocksNormalMovement(unit)
            ? board.GetAdjacentEmptyCells(unit.gridPosition, playerSide: true)
            : new List<Vector2Int>();

        if (board.BlocksNormalMovement(unit))
            sb.AppendLine("  移动: 被缠绕，无法移动");
        else if (CanAffordUnitMove())
            sb.AppendLine(moveDests.Count > 0
                ? $"  移动: 可用（优先消耗移动点，否则消耗{UnitMoveApCost}行动点）→ {BattleUtils.FormatPosList(moveDests)}"
                : $"  移动: 无可用相邻格");
        else
            sb.AppendLine($"  移动: 行动点和移动点均不足（需要{UnitMoveApCost}，行动点 {actionPoints}，移动点 {movePoints}）");

        sb.AppendLine("  指令: m <x> <y> 移动 | es 取消选择");

        Debug.Log(sb.ToString());
    }

    private void AppendUnitCardStats(StringBuilder sb, Card card)
    {
        if (card.attackType == AttackType.Both)
        {
            sb.AppendLine($"  属性: {card.health}血 / 两栖 前排{card.frontAttack}攻 后排{card.backAttack}攻");
            return;
        }

        sb.AppendLine($"  属性: {card.health}血 / {card.attackType} {card.attack}攻");
    }

    private string DescribeAttackPositionRule(Unit unit)
    {
        bool isFront = board.IsFrontRow(unit.gridPosition, unit.isPlayerSide);
        string rowLabel = isFront ? "最前排" : "非最前排";

        switch (unit.card.attackType)
        {
            case AttackType.Melee:
                return $"近战需在最前排，当前在{rowLabel}";
            case AttackType.Ranged:
                return $"远程需不在最前排，当前在{rowLabel}";
            default:
                return "不在可攻击位置";
        }
    }

    private string DescribeAttackTarget(Unit attacker)
    {
        Unit target = FindAttackTarget(attacker);
        if (target != null)
            return $"{target.card.name}{BattleUtils.FormatPos(target.gridPosition)}（预计伤害 {attacker.currentAttack}）";
        return $"Boss（预计伤害 {attacker.currentAttack}，Boss剩余 {bossHp}）";
    }

    private bool CanAffordUnitMove() => movePoints >= UnitMoveApCost || actionPoints >= UnitMoveApCost;

    private bool TryMoveUnit(Unit unit, Vector2Int to)
    {
        Vector2Int from = unit.gridPosition;

        if (board.BlocksNormalMovement(unit))
        {
            Debug.Log($"[缠绕] {unit.card.name} 被缠绕，无法移动");
            return false;
        }

        if (!CanAffordUnitMove())
        {
            Debug.Log($"[移动失败] 行动点和移动点均不足（需要 {UnitMoveApCost}，行动点剩余 {actionPoints}，移动点剩余 {movePoints}）");
            return false;
        }

        if (!board.IsOrthogonallyAdjacent(from, to))
        {
            Debug.Log($"[移动失败] {BattleUtils.FormatPos(to)} 与 {BattleUtils.FormatPos(from)} 不相邻（只能上下左右移动一格）");
            return false;
        }

        if (!board.IsEmpty(to) || !board.IsPlayerTerritory(to))
        {
            Debug.Log($"[移动失败] {BattleUtils.FormatPos(to)} 不可移动");
            return false;
        }

        bool usedMovePoint = movePoints >= UnitMoveApCost;
        if (usedMovePoint)
            movePoints -= UnitMoveApCost;
        else
            actionPoints -= UnitMoveApCost;

        board.MoveUnit(from, to);
        UpdateUnitAttackStat(unit);
        string costLabel = usedMovePoint ? "移动点" : "行动点";
        Debug.Log($"[移动] {unit.card.name} {BattleUtils.FormatPos(from)} → {BattleUtils.FormatPos(to)}（攻击力: {unit.currentAttack}）| 消耗{costLabel} | 行动点剩余: {actionPoints}，移动点剩余: {movePoints}");
        BattleLog.Info($"[移动] {unit.card.name} {BattleUtils.FormatPos(from)} → {BattleUtils.FormatPos(to)}");
        NotifyUnitMoved(unit, from, to);
        SyncBoardViewTiles(from, to);
        SyncActionPointsView();
        return true;
    }

    private void LogPlayerTurnHeader()
    {
        Debug.Log("--- 玩家回合 ---");
        Debug.Log(BattleUtils.FormatHand(hand));
        Debug.Log($"行动点: {actionPoints} | 移动点: {movePoints} | 玩家生命值: {playerHp} | Boss生命值: {bossHp}");
        BattleLog.Info($"--- 第 {currentRound} 回合 · 玩家回合 ---");
    }

    private void LogInputHelp()
    {
        Debug.Log(
            "指令帮助:\n" +
            "  s h <序号>     选择手牌\n" +
            "  s b <x> <y>    选择场上随从 / 法术目标\n" +
            "  u              使用法术（无目标或开始多步施法）\n" +
            "  u <x> <y>      放置随从\n" +
            "  法术多步: u → s b 选随从 → s b 选空格（自动执行）\n" +
            "  a              攻击（需先选择随从）\n" +
            "  m <x> <y>      移动随从一格（消耗1行动点，需相邻）\n" +
            "  es             取消选择 / 取消待施法法术\n" +
            "  sf             弃牌堆全部洗入抽牌堆（暂无成本）\n" +
            "  er             结束回合\n" +
            "  board          打印棋盘\n" +
            "  help           显示帮助");
    }

    private void PrintBoardState()
    {
        var sb = new StringBuilder();
        sb.AppendLine("--- 棋盘 ---");
        for (int y = board.rowCount - 1; y >= 0; y--)
        {
            sb.Append($"y={y} |");
            for (int x = 0; x < board.columnCount; x++)
            {
                var pos = new Vector2Int(x, y);
                Unit unit = board.GetUnitAt(pos);
                TileState tile = board.GetTile(pos);
                string terrainMark = BattleManager.FormatTerrainMarker(tile);

                if (unit == null)
                {
                    if (tile.type == TileType.Lava)
                        sb.Append("  [L] |");
                    else if (tile.type == TileType.Entangle)
                        sb.Append($" [缠{tile.remainingTurns}]|");
                    else
                        sb.Append(" .... |");
                }
                else
                {
                    char side = unit.isPlayerSide ? 'P' : 'E';
                    string shortName = unit.card.name.Length > 2 ? unit.card.name.Substring(0, 2) : unit.card.name;
                    sb.Append($" {side}{shortName}{unit.currentHealth,2}{terrainMark} |");
                }
            }
            sb.AppendLine();
        }

        sb.Append("      ");
        for (int x = 0; x < board.columnCount; x++)
            sb.Append($" x={x}  ");
        Debug.Log(sb.ToString());
    }

    private bool IsValidSpellUnitTarget(Unit unit)
    {
        if (!pendingSpellHandIndex.HasValue || unit == null)
            return false;

        return IsValidSpellUnitTargetFor(hand[pendingSpellHandIndex.Value], unit);
    }

    internal bool IsValidSpellUnitTargetFor(Card card, Unit unit)
    {
        if (card == null || unit == null || !card.NeedsTargetUnit())
            return false;

        if (card.NeedsAnyTargetUnit())
            return true;

        if (card.NeedsEnemyTargetUnit())
            return !unit.isPlayerSide && board.CanKnockbackUnit(unit);

        if (card.NeedsAllyTargetUnit())
            return unit.isPlayerSide;

        return false;
    }
}
