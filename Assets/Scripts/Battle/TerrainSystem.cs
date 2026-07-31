using System.Collections.Generic;
using UnityEngine;

public partial class BattleManager
{
    private readonly HashSet<string> triggeredHalfHpPassives = new HashSet<string>();

    private void RunSummonerBattleStartPassives()
    {
        if (activeMap == null)
            return;

        SummonerDefinition summoner = SummonerRegistry.Get(activeMap.summonerId);
        if (summoner.passiveIds == null || summoner.passiveIds.Count == 0)
            return;

        BattleContext ctx = CreateBattleContext(isPlayerSide: false);
        foreach (string passiveId in summoner.passiveIds)
        {
            SummonerPassive passive = SummonerPassiveRegistry.Get(passiveId);
            passive.OnBattleStart(board, ctx);
        }
    }

    internal void TryTriggerSummonerHalfHpPassives()
    {
        if (activeMap == null || bossHp > bossMaxHp / 2)
            return;

        SummonerDefinition summoner = SummonerRegistry.Get(activeMap.summonerId);
        if (summoner.passiveIds == null || summoner.passiveIds.Count == 0)
            return;

        BattleContext ctx = CreateBattleContext(isPlayerSide: false);
        foreach (string passiveId in summoner.passiveIds)
        {
            if (triggeredHalfHpPassives.Contains(passiveId))
                continue;

            SummonerPassive passive = SummonerPassiveRegistry.Get(passiveId);
            if (!passive.HasHalfHpTrigger)
                continue;

            triggeredHalfHpPassives.Add(passiveId);
            passive.OnHalfHp(board, ctx);
        }
    }

    private void ProcessEntangleAtTurnStart()
    {
        foreach (Vector2Int pos in board.GetEntangleTilePositions())
        {
            TileState tile = board.GetTile(pos);
            Unit unit = board.GetUnitAt(pos);

            if (unit != null)
            {
                unit.currentHealth -= TileState.EntangleDamage;
                Debug.Log($"[缠绕] {unit.card.name} 受到 {TileState.EntangleDamage} 点伤害，所在格为缠绕格（剩余 {tile.remainingTurns} 回合）");

                if (unit.currentHealth <= 0)
                    HandleUnitDeath(unit);
            }

            tile.Tick();
        }
    }

    internal void ProcessTerrainOnEnter(Unit unit, Vector2Int pos)
    {
        if (unit == null)
            return;

        TileState tile = board.GetTile(pos);
        switch (tile.type)
        {
            case TileType.Lava:
                Debug.Log($"[地形] {unit.card.name} 踏入岩浆，被消灭");
                HandleUnitDeath(unit);
                break;
            case TileType.Entangle:
                Debug.Log($"[地形] {unit.card.name} 进入缠绕格，无法普通移动（剩余 {tile.remainingTurns} 回合）");
                break;
        }
    }

    internal static string FormatTerrainMarker(TileState tile)
    {
        if (tile == null || tile.type == TileType.Normal)
            return string.Empty;

        return tile.type switch
        {
            TileType.Lava => "[L]",
            TileType.Entangle => $"[缠{tile.remainingTurns}]",
            _ => string.Empty
        };
    }
}
