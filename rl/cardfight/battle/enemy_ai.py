"""Enemy AI for summoner and units."""

from __future__ import annotations

import random
from dataclasses import dataclass
from typing import Optional

from cardfight.battle.board import Board
from cardfight.battle.card_registry import clone_card
from cardfight.battle.summoner_registry import SummonerActionDef, SummonerActionType, SummonerDefinition
from cardfight.battle.unit import Unit


@dataclass
class EnemyAction:
    action_type: str  # Summon, Ability, DoNothing
    summon_card_id: str = ""
    summon_count: int = 1
    summon_positions: list[tuple[int, int]] = None  # type: ignore[assignment]
    ability_id: str = ""

    def __post_init__(self):
        if self.summon_positions is None:
            self.summon_positions = []


@dataclass
class EnemyUnitTurnPlan:
    unit: Unit
    move_to: Optional[tuple[int, int]] = None
    move_from: Optional[tuple[int, int]] = None
    will_attack: bool = False
    attack_target: Optional[Unit] = None


def weighted_choice(items: list[tuple[object, float]], rng: random.Random):
    total = sum(w for _, w in items)
    if total <= 0:
        return items[0][0] if items else None
    roll = rng.random() * total
    acc = 0.0
    for item, w in items:
        acc += w
        if roll < acc:
            return item
    return items[-1][0]


class EnemySummonerAI:
    def __init__(self, definition: SummonerDefinition, rng: random.Random):
        self.definition = definition
        self.rng = rng
        self.last_action_id: Optional[str] = None

    def choose_next_action(self, board: Board) -> EnemyAction:
        candidates: list[tuple[SummonerActionDef, float]] = []
        for action_def in self.definition.action_pool:
            weight = action_def.base_weight
            if action_def.action_type == SummonerActionType.Summon:
                count = max(1, action_def.summon_count)
                if len(board.get_empty_cells(player_side=False)) < count:
                    continue
            elif action_def.action_type == SummonerActionType.Ability:
                if action_def.ability_id == "boss_growth":
                    enemy_count = board.count_enemy_units()
                    if enemy_count < 3:
                        continue
                    weight = 1.2 + (enemy_count - 3) * 0.35
            if self.last_action_id:
                if action_def.action_id == self.last_action_id:
                    weight *= self.definition.repeat_penalty
                else:
                    weight *= self.definition.variety_bonus
            if weight > 0:
                candidates.append((action_def, weight))

        if not candidates:
            return EnemyAction(action_type="DoNothing")

        chosen: SummonerActionDef = weighted_choice(candidates, self.rng)  # type: ignore[assignment]
        self.last_action_id = chosen.action_id
        if chosen.action_type == SummonerActionType.Summon:
            positions = board.get_empty_cells(player_side=False)
            self.rng.shuffle(positions)
            count = min(max(1, chosen.summon_count), len(positions))
            return EnemyAction(
                action_type="Summon",
                summon_card_id=chosen.card_id,
                summon_count=count,
                summon_positions=positions[:count],
            )
        if chosen.action_type == SummonerActionType.Ability:
            return EnemyAction(action_type="Ability", ability_id=chosen.ability_id)
        return EnemyAction(action_type="DoNothing")


class EnemyUnitAI:
    """Simple forward-move + attack AI for enemy minions."""

    def __init__(self, rng: random.Random):
        self.rng = rng

    def plan_turn(self, unit: Unit, board: Board) -> EnemyUnitTurnPlan:
        plan = EnemyUnitTurnPlan(unit=unit)
        if unit.has_attacked_this_turn:
            return plan

        # Try move toward player front row
        adjacent = board.get_adjacent_empty_cells(unit.grid_x, unit.grid_y, player_side=False)
        if adjacent:
            # prefer moving toward player (lower y for enemy in top half... enemy territory is upper rows)
            # enemy front row is min row in enemy territory; move toward it if in back
            front = board.front_row(False)
            adjacent.sort(key=lambda p: abs(p[1] - front))
            dest = adjacent[0]
            plan.move_from = (unit.grid_x, unit.grid_y)
            plan.move_to = dest

        # Check if can attack after potential move
        test_x, test_y = (plan.move_to or (unit.grid_x, unit.grid_y))
        temp_unit = unit
        col = test_x
        target = board.get_next_unit_in_column(col, player_side=True)
        if target and _can_attack_from(board, temp_unit, test_x, test_y):
            plan.will_attack = True
            plan.attack_target = target
        elif _can_attack_from(board, temp_unit, test_x, test_y):
            plan.will_attack = True
        return plan


def _can_attack_from(board: Board, unit: Unit, x: int, y: int, player_side: bool = False) -> bool:
    from cardfight.battle.card import AttackType

    is_front = board.is_front_row(x, y, unit.is_player_side)
    if unit.card.attack_type == AttackType.Melee:
        return is_front
    if unit.card.attack_type == AttackType.Ranged:
        return not is_front
    return True
