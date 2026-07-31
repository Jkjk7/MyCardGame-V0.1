using UnityEngine;

public partial class BattleManager
{
    private bool TryPlayCard(int handIndex, Unit selectedUnit = null, Vector2Int? selectedPos = null)
    {
        if (handIndex < 0 || handIndex >= hand.Count)
            return false;

        Card card = hand[handIndex];

        if (actionPoints < card.cost)
        {
            Debug.Log($"[打出失败] 行动点不足（需要 {card.cost}，剩余 {actionPoints}）");
            return false;
        }

        if (card.cardType == CardType.Unit)
        {
            if (!selectedPos.HasValue)
            {
                Debug.Log("[打出失败] 请先指定放置位置: u <x> <y>");
                return false;
            }

            Vector2Int pos = selectedPos.Value;
            if (!board.IsEmpty(pos) || !board.IsPlayerTerritory(pos))
            {
                Debug.Log($"[打出失败] {BattleUtils.FormatPos(pos)} 不可放置");
                return false;
            }

            actionPoints -= card.cost;
            hand.RemoveAt(handIndex);
            ClearSelection();
            CancelPendingSpell();

            Unit unit = new Unit(BattleUtils.CloneCard(card), pos, isPlayerSide: true);
            UpdateUnitAttackStat(unit);
            board.PlaceUnit(unit, pos);
            Debug.Log($"[打出随从] {card.name} → {BattleUtils.FormatPos(pos)}（{unit.currentHealth}血/{unit.currentAttack}攻）| 行动点剩余: {actionPoints}");
            BattleLog.Info($"[打出随从] {card.name} → {BattleUtils.FormatPos(pos)}");
            SyncBoardViewTile(pos);
            SyncHandView();
            SyncPilesView();
            SyncActionPointsView();
            return true;
        }

        if (card.effects == null || card.effects.Count == 0)
        {
            Debug.Log($"[打出失败] {card.name} 没有配置法术效果");
            return false;
        }

        if (card.NeedsTargetUnit() && selectedUnit == null)
        {
            Debug.Log("[打出失败] 该法术需要先选择目标随从");
            return false;
        }

        SummonEffect summonAwaitingPositions = GetSummonEffectAwaitingPositions(card);
        if (summonAwaitingPositions != null)
        {
            Debug.Log("[打出失败] 请先完成所有召唤位置选择");
            return false;
        }

        if (card.NeedsTargetPosition() && !UsesMultiStepSummonPositions(card) && !selectedPos.HasValue)
        {
            Debug.Log("[打出失败] 该法术需要先选择目标位置");
            return false;
        }

        BattleContext ctx = CreateBattleContext();
        ctx.playingCard = card;

        foreach (SpellEffect effect in card.effects)
        {
            if (!effect.Validate(ctx, selectedUnit, selectedPos))
            {
                Debug.Log("[打出失败] 法术效果条件不满足");
                return false;
            }
        }

        actionPoints -= card.cost;
        hand.RemoveAt(handIndex);

        foreach (SpellEffect effect in card.effects)
            effect.Execute(ctx, selectedUnit, selectedPos);

        discardPile.Add(card);
        Debug.Log($"[弃牌堆] {card.name} 进入弃牌堆");

        ClearSelection();
        CancelPendingSpell();
        Debug.Log($"行动点剩余: {actionPoints}");
        BattleLog.Info($"[打出法术] {card.name}");
        SyncHandView();
        SyncBoardViewAll();
        SyncPilesView();
        SyncActionPointsView();

        return true;
    }

    private void PlayFirstPlayableUnitFromHand()
    {
        for (int i = 0; i < hand.Count; i++)
        {
            Card card = hand[i];
            if (card.cardType != CardType.Unit || actionPoints < card.cost)
                continue;

            var emptyCells = board.GetEmptyCells(playerSide: true);
            if (emptyCells.Count == 0)
                continue;

            TryPlayCard(i, selectedPos: emptyCells[0]);
            return;
        }

        Debug.Log("[跳过] 无可用随从可打出");
    }
}
