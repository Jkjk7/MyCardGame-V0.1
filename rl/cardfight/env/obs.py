"""Observation encoding for CardFightRunEnv."""

from __future__ import annotations

import numpy as np

from cardfight.battle.engine import BattleEngine, BattleState
from cardfight.run.orchestrator import RunContext, RunPhase, RunState

MAX_NODES = 40
MAX_HAND = 10
# Maps use TotalRows = boardRows * 2 (up to 3*2 = 6).
MAX_BOARD_ROWS = 6
MAX_BOARD_COLS = 4
MAX_DECK_SIZE = 30
MAX_RELICS = 5
NUM_CARD_IDS = 32

OBS_DIM = (
    6  # run globals
    + MAX_NODES  # map availability
    + 6  # phase one-hot
    + MAX_BOARD_ROWS * MAX_BOARD_COLS * 4  # board channels
    + MAX_HAND  # hand card indices
    + 6  # battle resources
)


def _phase_index(phase: RunPhase) -> int:
    mapping = {
        RunPhase.MapSelect: 0,
        RunPhase.Battle: 1,
        RunPhase.CardReward: 2,
        RunPhase.Shop: 3,
        RunPhase.Event: 4,
        RunPhase.Campfire: 5,
        RunPhase.Done: 5,
    }
    return mapping.get(phase, 0)


def encode_obs(
    run: RunState,
    ctx: RunContext,
    battle: BattleState | None,
    card_id_to_idx: dict[str, int],
) -> np.ndarray:
    obs = np.zeros(OBS_DIM, dtype=np.float32)
    idx = 0

    obs[idx] = run.current_hp / max(1, run.max_hp)
    idx += 1
    obs[idx] = run.gold / 200.0  # higher gold ceiling after reward buff
    idx += 1
    obs[idx] = len(run.deck_ids) / MAX_DECK_SIZE
    idx += 1
    obs[idx] = run.completed_combat_count / 10.0
    idx += 1
    obs[idx] = 1.0 if run.run_completed else 0.0
    idx += 1
    obs[idx] = 1.0 if run.run_failed else 0.0
    idx += 1

    for node in run.map.nodes:
        if node.id < MAX_NODES and node.is_available:
            obs[idx + node.id] = 1.0
    idx += MAX_NODES

    phase_i = _phase_index(ctx.phase)
    obs[idx + phase_i] = 1.0
    idx += 6

    if battle and ctx.phase == RunPhase.Battle:
        for unit in battle.board.get_all_units():
            x, y = unit.grid_x, unit.grid_y
            if x >= MAX_BOARD_COLS or y >= MAX_BOARD_ROWS:
                continue
            base = idx + (y * MAX_BOARD_COLS + x) * 4
            if unit.is_player_side:
                obs[base] = 1.0
            else:
                obs[base + 1] = 1.0
            obs[base + 2] = unit.current_health / 30.0
            obs[base + 3] = unit.current_attack / 20.0
        idx += MAX_BOARD_ROWS * MAX_BOARD_COLS * 4

        for i in range(min(MAX_HAND, len(battle.hand))):
            cid = battle.hand[i].card_id
            obs[idx + i] = card_id_to_idx.get(cid, 0) / NUM_CARD_IDS
        idx += MAX_HAND

        obs[idx] = battle.action_points / BattleEngine.ACTION_POINTS_PER_TURN
        idx += 1
        obs[idx] = battle.player_hp / max(1, battle.player_max_hp)
        idx += 1
        boss_max = getattr(battle, "boss_max_hp", None) or BattleEngine.STARTING_BOSS_HP
        obs[idx] = battle.boss_hp / max(1, boss_max)
        idx += 1
        obs[idx] = battle.current_round / BattleEngine.MAX_ROUNDS
        idx += 1
        obs[idx] = len(battle.hand) / MAX_HAND
        idx += 1
        obs[idx] = len(battle.draw_pile) / MAX_DECK_SIZE
        idx += 1
    else:
        idx += MAX_BOARD_ROWS * MAX_BOARD_COLS * 4 + MAX_HAND + 6

    return obs
