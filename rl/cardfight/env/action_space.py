"""Action space and masking for multi-phase run."""

from __future__ import annotations

from dataclasses import dataclass
from typing import Optional

import numpy as np

from cardfight.battle.engine import BattleActionType, BattleEngine, BattleState
from cardfight.run.orchestrator import RunContext, RunOrchestrator, RunPhase, RunState

MAX_ACTIONS = 64


@dataclass
class ActionEntry:
    payload: tuple
    description: str = ""


def build_action_mask(
    orchestrator: RunOrchestrator,
    battle_engine: BattleEngine,
) -> tuple[np.ndarray, list[ActionEntry]]:
    mask = np.zeros(MAX_ACTIONS, dtype=np.float32)
    entries: list[ActionEntry] = []
    run = orchestrator.run
    ctx = orchestrator.ctx
    phase = ctx.phase

    def add(payload: tuple, desc: str = "") -> None:
        if len(entries) >= MAX_ACTIONS:
            return
        entries.append(ActionEntry(payload=payload, description=desc))
        mask[len(entries) - 1] = 1.0

    if phase == RunPhase.MapSelect:
        for node in orchestrator.available_map_nodes():
            add(("map", node.id), f"select node {node.id}")

    elif phase == RunPhase.Battle:
        s = battle_engine.state
        if s and s.player_turn_active and not s.battle_ended:
            for action in battle_engine.get_valid_actions():
                add(("battle", action), str(action))

    elif phase == RunPhase.CardReward:
        for i, cid in enumerate(ctx.card_reward_choices):
            add(("reward", i, cid), f"pick {cid}")
        add(("reward", -1, ""), "skip card")

    elif phase == RunPhase.Shop:
        inv = ctx.shop_inventory
        if inv:
            for i, offer in enumerate(inv.cards):
                add(("shop", i), f"buy card {offer.card_id}")
            for i, relic in enumerate(inv.relics):
                add(("shop", 3 + i), f"buy relic {relic['id']}")
            add(("shop", 5), "remove card mode")
            add(("shop", 6), "leave shop")
            if ctx.remove_card_mode:
                entries.clear()
                mask[:] = 0
                for i, cid in enumerate(orchestrator._unique_deck_cards()):
                    add(("shop_remove", i, cid), f"remove {cid}")

    elif phase == RunPhase.Event:
        event = ctx.current_event or {}
        for i, choice in enumerate(event.get("choices", [])):
            from cardfight.run.orchestrator import can_choose_event

            if can_choose_event(choice, run):
                add(("event", i), choice.get("text", str(i)))

    elif phase == RunPhase.Campfire:
        add(("campfire", True), "rest")
        add(("campfire", False), "leave")

    if len(entries) == 0 and phase not in (RunPhase.Done,):
        add(("noop",), "noop")

    return mask, entries


def decode_action(index: int, entries: list[ActionEntry]) -> Optional[tuple]:
    if index < 0 or index >= len(entries):
        return None
    return entries[index].payload
