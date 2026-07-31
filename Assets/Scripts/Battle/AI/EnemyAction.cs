using System.Collections.Generic;
using UnityEngine;

public enum EnemyActionType
{
    Summon,
    Move,
    Attack,
    UseAbility,
    DoNothing
}

public class EnemyAction
{
    public EnemyActionType type;
    public Unit actor;
    public string summonCardId;
    public string abilityId;
    public int summonCount = 1;
    public Vector2Int targetPos;
    public List<Vector2Int> summonPositions;
    public Unit targetUnit;
    public float score;
}
