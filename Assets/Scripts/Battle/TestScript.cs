using UnityEngine;

public partial class BattleManager
{
    /*
     * ===== 固定演示序列（已停用，保留供对比） =====
     * 在 RunPlayerPhase 中调用 RunTestScriptForRound(currentRound) 即可恢复自动演示模式。
     */

    /*
    private void RunTestScriptForRound(int round)
    {
        switch (round)
        {
            case 1:
                PlayUnitFromHandByName("克劳德", new Vector2Int(0, board.GetFrontRow(true)));
                CastMoveSpellByName("克劳德", new Vector2Int(1, board.GetFrontRow(true)));
                AttackWithUnit("克劳德");
                EndPlayerTurn();
                break;
            case 2:
                PlayGangSpellByName();
                EndPlayerTurn();
                break;
            case 3:
                PlayFirstPlayableUnitFromHand();
                AttackWithAllPlayerUnits();
                EndPlayerTurn();
                break;
            default:
                AttackWithAllPlayerUnits();
                EndPlayerTurn();
                break;
        }
    }

    private void PlayUnitFromHandByName(string cardName, Vector2Int pos)
    {
        Card card = TakeCardFromHand(cardName);
        if (card == null)
        {
            Debug.Log($"[行动失败] 手牌中没有 {cardName}");
            return;
        }

        if (card.cardType != CardType.Unit)
        {
            hand.Add(card);
            Debug.Log($"[行动失败] {cardName} 不是随从卡");
            return;
        }

        if (actionPoints < card.cost)
        {
            hand.Add(card);
            Debug.Log($"[行动失败] 行动点不足，无法打出 {cardName}（需要 {card.cost}，剩余 {actionPoints}）");
            return;
        }

        if (!board.IsEmpty(pos) || !board.IsPlayerTerritory(pos))
        {
            hand.Add(card);
            Debug.Log($"[行动失败] 目标格 {BattleUtils.FormatPos(pos)} 不可用");
            return;
        }

        actionPoints -= card.cost;
        Unit unit = new Unit(BattleUtils.CloneCard(card), pos, isPlayerSide: true);
        UpdateUnitAttackStat(unit);
        board.PlaceUnit(unit, pos);
        Debug.Log($"[打出随从] {card.name} → {BattleUtils.FormatPos(pos)}（{unit.currentHealth}血/{unit.currentAttack}攻）| 行动点剩余: {actionPoints}");
    }

    private void PlayGangSpellByName()
    {
        Card card = TakeCardFromHand("侠义团伙");
        if (card == null)
        {
            Debug.Log("[行动失败] 手牌中没有 侠义团伙");
            return;
        }

        if (actionPoints < card.cost)
        {
            hand.Add(card);
            Debug.Log($"[行动失败] 行动点不足，无法打出 侠义团伙（需要 {card.cost}，剩余 {actionPoints}）");
            return;
        }

        var emptyCells = board.GetEmptyCells(playerSide: true);
        if (emptyCells.Count < 3)
        {
            hand.Add(card);
            Debug.Log($"[行动失败] 我方空格不足（需要3格，当前 {emptyCells.Count}）");
            return;
        }

        actionPoints -= card.cost;
        BattleUtils.Shuffle(emptyCells, rng);

        Debug.Log("[打出法术] 侠义团伙 → 召唤3个侠义成员到随机空格");
        for (int i = 0; i < 3; i++)
        {
            Vector2Int pos = emptyCells[i];
            Unit minion = new Unit(CardRegistry.Clone("token_gang_minion"), pos, isPlayerSide: true);
            board.PlaceUnit(minion, pos);
            Debug.Log($"  召唤 侠义成员 → {BattleUtils.FormatPos(pos)}（5血/5攻）");
        }

        Debug.Log($"行动点剩余: {actionPoints}");
    }

    private void CastMoveSpellByName(string unitName, Vector2Int to)
    {
        Card card = TakeCardFromHand("挪移");
        if (card == null)
        {
            Debug.Log("[行动失败] 手牌中没有 挪移");
            return;
        }

        if (actionPoints < card.cost)
        {
            hand.Add(card);
            Debug.Log($"[行动失败] 行动点不足，无法打出 挪移（需要 {card.cost}，剩余 {actionPoints}）");
            return;
        }

        Unit unit = FindUnitByName(unitName, playerSide: true);
        if (unit == null)
        {
            hand.Add(card);
            Debug.Log($"[行动失败] 场上找不到 {unitName}");
            return;
        }

        Vector2Int from = unit.gridPosition;
        if (!board.IsEmpty(to) || !board.IsPlayerTerritory(to))
        {
            hand.Add(card);
            Debug.Log($"[行动失败] 目标格 {BattleUtils.FormatPos(to)} 不可用");
            return;
        }

        actionPoints -= card.cost;
        board.MoveUnit(from, to);
        UpdateUnitAttackStat(unit);
        Debug.Log($"[打出法术] 挪移 → {unitName} 从 {BattleUtils.FormatPos(from)} 移动到 {BattleUtils.FormatPos(to)}（当前攻击力: {unit.currentAttack}）| 行动点剩余: {actionPoints}");
    }

    private Card TakeCardFromHand(string cardName)
    {
        for (int i = 0; i < hand.Count; i++)
        {
            if (hand[i].name == cardName)
            {
                Card card = hand[i];
                hand.RemoveAt(i);
                return card;
            }
        }

        return null;
    }
    */
}
