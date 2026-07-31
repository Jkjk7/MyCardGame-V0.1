using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EnemySummonerAI
{
    private readonly SummonerDefinition definition;
    private readonly System.Random rng;
    private string lastActionId;

    public EnemySummonerAI(SummonerDefinition definition, System.Random rng)
    {
        this.definition = definition;
        this.rng = rng;
    }

    public EnemyAction ChooseNextAction(Board board, BattleContext ctx)
    {
        if (definition?.actionPool == null || definition.actionPool.Count == 0)
            return new EnemyAction { type = EnemyActionType.DoNothing };

        List<WeightedAction> candidates = BuildWeightedCandidates(board, ctx);
        if (candidates.Count == 0)
        {
            Debug.Log($"[召唤者/{definition.displayName}] 无可用行动，跳过");
            return new EnemyAction { type = EnemyActionType.DoNothing };
        }

        WeightedAction chosen = AIWeightedChoice.Choose(candidates, c => c.weight, rng);
        lastActionId = chosen.def.actionId;

        if (chosen.def.actionType == SummonerActionType.Summon)
            return ResolveSummonAction(chosen.def, board);

        if (chosen.def.actionType == SummonerActionType.Ability)
            return ResolveAbilityAction(chosen.def, board, ctx);

        return new EnemyAction { type = EnemyActionType.DoNothing };
    }

    private List<WeightedAction> BuildWeightedCandidates(Board board, BattleContext ctx)
    {
        var result = new List<WeightedAction>();

        foreach (SummonerActionDef def in definition.actionPool)
        {
            float weight = def.baseWeight;

            if (def.actionType == SummonerActionType.Summon)
            {
                int summonCount = def.summonCount > 0 ? def.summonCount : 1;
                int currentEnemyCount = board.CountEnemyUnits();
                int maxUnits = definition.maxUnitsOnField;

                if (maxUnits > 0 && currentEnemyCount >= maxUnits)
                {
                    Debug.Log($"[召唤者/{definition.displayName}] 场上已有 {currentEnemyCount} 个随从，达到上限 {maxUnits}，跳过召唤候选");
                    continue;
                }

                int remainingSlots = maxUnits > 0
                    ? maxUnits - currentEnemyCount
                    : int.MaxValue;
                if (summonCount > remainingSlots)
                {
                    Debug.Log($"[召唤者/{definition.displayName}] 剩余空位 {remainingSlots}，无法召唤 {summonCount} 个，跳过该召唤");
                    continue;
                }

                if (board.GetEmptyCells(playerSide: false).Count < summonCount)
                    continue;
            }
            else if (def.actionType == SummonerActionType.Ability)
            {
                SummonerAbility ability = SummonerAbilityRegistry.Get(def.abilityId);
                weight *= ability.GetActionWeight(board, ctx);
                if (weight <= 0f)
                    continue;
            }

            if (!string.IsNullOrEmpty(lastActionId))
            {
                if (def.actionId == lastActionId)
                    weight *= definition.repeatPenalty;
                else
                    weight *= definition.varietyBonus;
            }

            if (weight > 0f)
                result.Add(new WeightedAction { def = def, weight = weight });
        }

        if (result.Count > 0)
        {
            var weightLog = string.Join(", ", result.ConvertAll(c =>
            {
                string label = c.def.actionType == SummonerActionType.Summon
                    ? $"召唤:{CardRegistry.Get(c.def.cardId).name}"
                    : $"技能:{SummonerAbilityRegistry.Get(c.def.abilityId).displayName}";
                return $"{label}({c.weight:F2})";
            }));
            Debug.Log($"[召唤者/{definition.displayName}] 行动权重 → {weightLog}");
        }

        return result;
    }

    private EnemyAction ResolveSummonAction(SummonerActionDef def, Board board)
    {
        int summonCount = def.summonCount > 0 ? def.summonCount : 1;
        List<Vector2Int> emptyPositions = board.GetEmptyCells(playerSide: false);
        if (emptyPositions.Count < summonCount)
            return new EnemyAction { type = EnemyActionType.DoNothing };

        Debug.Log($"[召唤者/{definition.displayName}] 选择召唤 {summonCount}x {CardRegistry.Get(def.cardId).name}");

        List<EnemyAction> scoredPositions = emptyPositions.Select(pos => new EnemyAction
        {
            type = EnemyActionType.Summon,
            summonCardId = def.cardId,
            summonCount = summonCount,
            targetPos = pos,
            score = ScoreSummonPosition(pos, board, def.cardId)
        }).OrderByDescending(action => action.score).ToList();

        var positions = new List<Vector2Int>(summonCount);
        foreach (EnemyAction candidate in scoredPositions)
        {
            if (positions.Count >= summonCount)
                break;

            positions.Add(candidate.targetPos);
        }

        EnemyAction best = scoredPositions[0];
        best.summonPositions = positions;
        return best;
    }

    private EnemyAction ResolveAbilityAction(SummonerActionDef def, Board board, BattleContext ctx)
    {
        SummonerAbility ability = SummonerAbilityRegistry.Get(def.abilityId);
        if (!ability.CanExecute(board, ctx))
            return new EnemyAction { type = EnemyActionType.DoNothing };

        Debug.Log($"[召唤者/{definition.displayName}] 选择技能 {ability.displayName}");

        return new EnemyAction
        {
            type = EnemyActionType.UseAbility,
            abilityId = def.abilityId
        };
    }

    private float ScoreSummonPosition(Vector2Int pos, Board board, string cardId)
    {
        if (board.GetTile(pos).IsHazard)
            return 0f;

        int idealRow = GetIdealSummonRow(cardId, board);
        int enemyFront = board.GetFrontRow(isPlayerSide: false);
        int enemyBack = board.GetBackRow(isPlayerSide: false);
        float rowSpan = Mathf.Max(1, enemyBack - enemyFront);
        float proximity = 1f - (Mathf.Abs(pos.y - idealRow) / rowSpan);

        // 列向：略偏中列，并加随机抖动，避免空位同分时永远选最左格
        float centerCol = (board.columnCount - 1) * 0.5f;
        float colSpan = Mathf.Max(1f, centerCol);
        float colScore = 1f - Mathf.Abs(pos.x - centerCol) / colSpan;
        float jitter = (float)rng.NextDouble() * 2.5f;

        return 5f + proximity * 5f + colScore * 1.5f + jitter;
    }

    private static int GetIdealSummonRow(string cardId, Board board)
    {
        Card card = CardRegistry.Get(cardId);
        if (card == null)
            return board.GetFrontRow(isPlayerSide: false);

        return card.attackType switch
        {
            AttackType.Melee => board.GetFrontRow(isPlayerSide: false),
            AttackType.Ranged => board.GetBackRow(isPlayerSide: false),
            AttackType.Both => board.GetBackRow(isPlayerSide: false),
            _ => board.GetFrontRow(isPlayerSide: false)
        };
    }

    private struct WeightedAction
    {
        public SummonerActionDef def;
        public float weight;
    }
}
