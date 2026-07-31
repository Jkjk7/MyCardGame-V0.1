"""Reward shaping — dense signals for long roguelike episodes."""

from __future__ import annotations

from cardfight.run.map_graph import MapNodeType
from cardfight.run.orchestrator import RunState


def step_penalty() -> float:
    return -0.005


def map_node_reward(node_type: MapNodeType) -> float:
    if node_type == MapNodeType.Battle:
        return 1.0
    if node_type == MapNodeType.Boss:
        return 3.0
    if node_type == MapNodeType.Campfire:
        return 0.5
    if node_type == MapNodeType.Shop:
        return 0.5
    if node_type == MapNodeType.Event:
        return 0.5
    return 0.0


def battle_win_reward() -> float:
    return 25.0


def battle_loss_reward() -> float:
    return -8.0


def combat_node_reward() -> float:
    return 8.0


def boss_damage_reward(delta: int) -> float:
    """Reward reducing boss HP (summoner HP bar)."""
    return 0.08 * max(0, delta)


def survival_reward(remaining_hp: int, max_hp: int) -> float:
    """Strong bonus for finishing a fight with HP left."""
    if remaining_hp <= 0:
        return -5.0
    ratio = remaining_hp / max(1, max_hp)
    # Emphasize high HP exit (buy later shop / survive next fight).
    return 3.0 + 7.0 * ratio


def run_complete_reward() -> float:
    return 100.0


def run_failed_reward() -> float:
    return -40.0


def shop_purchase_reward() -> float:
    return 1.0


def card_pick_reward() -> float:
    return 0.5


def compute_terminal_reward(run: RunState) -> float:
    if run.run_completed:
        return run_complete_reward()
    if run.run_failed:
        # Soften pure fail with combat progress credit.
        return run_failed_reward() + 4.0 * run.completed_combat_count
    return 0.0
