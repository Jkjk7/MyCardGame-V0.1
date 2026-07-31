using UnityEngine;

public class EnemyUnitTurnPlan
{
    public Unit unit;
    public Vector2Int? moveFrom;
    public Vector2Int? moveTo;
    public bool willAttack;
    public Unit attackTarget;
}

public class EnemyUnitAI
{
    private const float ApproachScoreMax = 0.5f;

    private readonly AIPersonality personality;
    private readonly System.Random rng;

    public EnemyUnitAI(AIPersonality personality, System.Random rng)
    {
        this.personality = personality;
        this.rng = rng;
    }

    public EnemyUnitTurnPlan PlanTurn(Unit unit, Board board)
    {
        var plan = new EnemyUnitTurnPlan { unit = unit };

        if (!board.BlocksNormalMovement(unit))
        {
            Vector2Int? moveTarget = EvaluateBestMove(unit, board);
            if (moveTarget.HasValue)
            {
                plan.moveFrom = unit.gridPosition;
                plan.moveTo = moveTarget.Value;
            }
        }

        Vector2Int attackFrom = plan.moveTo ?? unit.gridPosition;
        bool canAttack;
        Unit attackTarget = FindAttackTarget(unit, attackFrom, board, out canAttack);
        if (canAttack)
        {
            plan.willAttack = true;
            plan.attackTarget = attackTarget;
        }

        return plan;
    }

    private Vector2Int? EvaluateBestMove(Unit unit, Board board)
    {
        float currentScore = ScorePosition(unit, unit.gridPosition, board);
        float bestScore = currentScore;
        Vector2Int? bestPos = null;

        foreach (Vector2Int pos in board.GetAdjacentEmptyEnemyPositions(unit.gridPosition))
        {
            if (board.GetTile(pos).IsHazard)
                continue;

            float score = ScorePosition(unit, pos, board);
            if (score > bestScore)
            {
                bestScore = score;
                bestPos = pos;
            }
        }

        return bestPos;
    }

    private float ScorePosition(Unit unit, Vector2Int pos, Board board)
    {
        bool canAttack;
        Unit target = FindAttackTarget(unit, pos, board, out canAttack);
        if (canAttack)
            return ScoreAttack(unit, pos, target, board);

        int idealRow = GetIdealAttackRow(unit, board);
        int currentDist = Mathf.Abs(unit.gridPosition.y - idealRow);
        int newDist = Mathf.Abs(pos.y - idealRow);
        if (newDist >= currentDist)
            return 0f;

        return ApproachScoreMax / (1 + newDist);
    }

    private static int GetIdealAttackRow(Unit unit, Board board)
    {
        return unit.card.attackType switch
        {
            AttackType.Melee => board.GetFrontRow(unit.isPlayerSide),
            AttackType.Ranged => board.GetBackRow(unit.isPlayerSide),
            AttackType.Both => board.GetFrontRow(unit.isPlayerSide),
            _ => board.GetFrontRow(unit.isPlayerSide)
        };
    }

    private float ScoreAttack(Unit attacker, Vector2Int fromPos, Unit target, Board board)
    {
        int attack = GetAttackAtPosition(attacker, fromPos, board);

        if (target == null)
            return attack * (1f + personality.directDamageToPlayerWeight);

        float score = attack;
        if (target.currentHealth <= attack)
            score *= 2.0f;

        return score * (1f + personality.clearBoardWeight);
    }

    private static int GetAttackAtPosition(Unit unit, Vector2Int pos, Board board)
    {
        if (unit.card.attackType == AttackType.Both)
        {
            bool isFront = board.IsFrontRow(pos, unit.isPlayerSide);
            return (isFront ? unit.card.frontAttack : unit.card.backAttack) + unit.attackBonus;
        }

        return unit.card.attack + unit.attackBonus;
    }

    private Unit FindAttackTarget(Unit attacker, Vector2Int fromPos, Board board, out bool canAttack)
    {
        bool isFront = board.IsFrontRow(fromPos, attacker.isPlayerSide);

        canAttack = attacker.card.attackType switch
        {
            AttackType.Melee => isFront,
            AttackType.Ranged => !isFront,
            AttackType.Both => true,
            _ => false
        };

        if (!canAttack)
            return null;

        return board.GetFrontPlayerUnit(fromPos.x);
    }
}
