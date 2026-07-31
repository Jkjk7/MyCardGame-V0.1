"""Headless battle engine."""

from __future__ import annotations

import random
from dataclasses import dataclass, field
from enum import Enum, auto
from typing import Callable, Optional

from cardfight.battle.board import Board
from cardfight.battle.card import AttackType, Card, CardType
from cardfight.battle.card_registry import clone_card
from cardfight.battle.enemy_ai import EnemyAction, EnemySummonerAI, EnemyUnitAI
from cardfight.battle.piles import DiscardPile, Graveyard
from cardfight.battle.summoner_registry import get_summoner
from cardfight.battle.unit import Unit
from cardfight.data_loader import BattleMapConfig, load_maps
from cardfight.run.orchestrator import BattleSetup, roll_gold_reward


class BattleActionType(Enum):
    EndTurn = 0
    PlayUnit = 1
    MoveUnit = 2
    Attack = 3
    BeginSpell = 4
    SpellTargetUnit = 5
    SpellTargetPos = 6
    SelectHand = 7
    SelectBoardUnit = 8


@dataclass
class BattleState:
    board: Board
    player_hp: int
    player_max_hp: int
    boss_hp: int
    boss_max_hp: int
    action_points: int
    move_points: int
    current_round: int
    hand: list[Card] = field(default_factory=list)
    draw_pile: list[Card] = field(default_factory=list)
    graveyard: Graveyard = field(default_factory=lambda: Graveyard(2))
    discard_pile: DiscardPile = field(default_factory=DiscardPile)
    fatigue_counter: int = 0
    battle_ended: bool = False
    player_won: bool = False
    selected_hand_index: Optional[int] = None
    selected_board_pos: Optional[tuple[int, int]] = None
    pending_spell_index: Optional[int] = None
    spell_awaiting_unit: bool = False
    spell_awaiting_pos: bool = False
    player_turn_active: bool = True
    map_config: Optional[BattleMapConfig] = None
    setup: Optional[BattleSetup] = None
    seed: int = 0
    relic_ids: list[str] = field(default_factory=list)
    ranger_extra_move: int = 1  # PlayerClass.Ranger() RangerMovePassive

    @property
    def enemy_minions(self) -> int:
        return self.board.count_enemy_units()


class BattleEngine:
    MAX_ROUNDS = 30
    STARTING_BOSS_HP = 100
    ACTION_POINTS_PER_TURN = 3
    STARTING_HAND_SIZE = 3
    CARDS_DRAWN_PER_TURN = 1
    FATIGUE_DAMAGE_STEP = 4
    UNIT_MOVE_AP_COST = 1
    MAX_TRAINING_ACTIONS = 40

    def __init__(self, rng: Optional[random.Random] = None):
        self.rng = rng or random.Random()
        self.state: Optional[BattleState] = None
        self._summoner_ai: Optional[EnemySummonerAI] = None
        self._on_victory: Optional[Callable[[BattleState, int, int], None]] = None

    def start_battle(
        self,
        deck_ids: list[str],
        player_hp: int,
        player_max_hp: int,
        setup: BattleSetup,
        seed: int,
        relic_ids: Optional[list[str]] = None,
        on_victory: Optional[Callable[[BattleState, int, int], None]] = None,
    ) -> BattleState:
        self.rng = random.Random(seed)
        self._on_victory = on_victory
        _, maps, _ = load_maps()
        map_cfg = maps[setup.map_id]
        board = Board(row_count=map_cfg.total_rows, column_count=map_cfg.board_cols)
        graveyard = Graveyard(2)
        discard = DiscardPile()
        relics = list(relic_ids or [])

        draw_pile = [clone_card(cid) for cid in deck_ids]
        self.rng.shuffle(draw_pile)
        hand: list[Card] = []
        for _ in range(min(self.STARTING_HAND_SIZE, len(draw_pile))):
            hand.append(draw_pile.pop(0))

        summoner = get_summoner(map_cfg.summoner_id)
        self._summoner_ai = EnemySummonerAI(summoner, self.rng)

        boss_max = map_cfg.summoner_hp if map_cfg.summoner_hp > 0 else self.STARTING_BOSS_HP
        self.state = BattleState(
            board=board,
            player_hp=player_hp,
            player_max_hp=player_max_hp,
            boss_hp=boss_max,
            boss_max_hp=boss_max,
            action_points=self.ACTION_POINTS_PER_TURN,
            move_points=0,
            current_round=1,
            hand=hand,
            draw_pile=draw_pile,
            graveyard=graveyard,
            discard_pile=discard,
            map_config=map_cfg,
            setup=setup,
            seed=seed,
            relic_ids=relics,
        )
        # Class passive: RangerMovePassive(+1) at battle / turn start.
        self.state.move_points = self.state.ranger_extra_move
        if "relic_ranger_move" in relics:
            self.state.move_points += 1
        return self.state

    def get_valid_actions(self) -> list[tuple[BattleActionType, ...]]:
        s = self.state
        if not s or s.battle_ended or not s.player_turn_active:
            return []

        actions: list[tuple[BattleActionType, ...]] = [(BattleActionType.EndTurn,)]
        can_move = s.move_points >= self.UNIT_MOVE_AP_COST or s.action_points >= self.UNIT_MOVE_AP_COST

        for i, card in enumerate(s.hand):
            if card.card_type == CardType.Unit and s.action_points >= card.cost:
                for pos in s.board.get_empty_cells(player_side=True):
                    actions.append((BattleActionType.PlayUnit, i, pos[0], pos[1]))
            elif card.card_type == CardType.Spell and s.action_points >= card.cost:
                actions.append((BattleActionType.BeginSpell, i))

        player_units = [u for u in s.board.get_all_units() if u.is_player_side]
        for idx, unit in enumerate(player_units):
            if not unit.has_attacked_this_turn and self._can_attack(unit):
                actions.append((BattleActionType.Attack, idx))
            if can_move:
                for pos in s.board.get_adjacent_empty_cells(unit.grid_x, unit.grid_y, True):
                    actions.append((BattleActionType.MoveUnit, idx, pos[0], pos[1]))

        if s.pending_spell_index is not None:
            actions = [(BattleActionType.EndTurn,)]
            card = s.hand[s.pending_spell_index]
            if s.spell_awaiting_unit:
                for u in s.board.get_all_units():
                    if card.needs_any_unit_target():
                        pass  # any unit ok
                    elif card.needs_enemy_target_unit():
                        if u.is_player_side:
                            continue
                        if not s.board.can_knockback_unit(u):
                            continue
                    else:
                        if not u.is_player_side:
                            continue
                    actions.append((BattleActionType.SpellTargetUnit, u.grid_x, u.grid_y))
            elif s.spell_awaiting_pos:
                card = s.hand[s.pending_spell_index]
                if any(e.effect_type == "Move" for e in card.effects) and s.selected_board_pos is not None:
                    ux, uy = s.selected_board_pos
                    for pos in s.board.get_adjacent_empty_cells(ux, uy, True):
                        actions.append((BattleActionType.SpellTargetPos, pos[0], pos[1]))
                else:
                    for pos in s.board.get_empty_cells(player_side=True):
                        actions.append((BattleActionType.SpellTargetPos, pos[0], pos[1]))
            else:
                actions.append((BattleActionType.BeginSpell, s.pending_spell_index))
        if len(actions) > self.MAX_TRAINING_ACTIONS:
            end_turn = actions[0]
            rest = [a for a in actions[1:] if a[0] != BattleActionType.EndTurn]
            actions = [end_turn] + rest[: self.MAX_TRAINING_ACTIONS - 1]
        return actions

    def step_player_action(self, action: tuple) -> float:
        """Apply player action, return immediate reward delta."""
        s = self.state
        if not s or s.battle_ended:
            return 0.0

        reward = 0.0
        prev_boss_hp = s.boss_hp
        prev_player_hp = s.player_hp

        atype = action[0]
        if atype == BattleActionType.EndTurn:
            self._end_player_turn()
        elif atype == BattleActionType.PlayUnit:
            _, hand_idx, x, y = action
            self._play_unit(int(hand_idx), int(x), int(y))
        elif atype == BattleActionType.MoveUnit:
            _, unit_idx, x, y = action
            self._move_unit(int(unit_idx), int(x), int(y))
        elif atype == BattleActionType.Attack:
            _, unit_idx = action
            self._attack_with_unit(int(unit_idx))
        elif atype == BattleActionType.BeginSpell:
            _, hand_idx = action
            self._begin_or_cast_spell(int(hand_idx))
        elif atype == BattleActionType.SpellTargetUnit:
            _, x, y = action
            self._spell_target_unit(int(x), int(y))
        elif atype == BattleActionType.SpellTargetPos:
            _, x, y = action
            self._spell_target_pos(int(x), int(y))

        reward += 0.25 * max(0, prev_boss_hp - s.boss_hp)
        reward -= 0.2 * max(0, prev_player_hp - s.player_hp)
        return reward

    def run_until_player_turn(self) -> None:
        """Run enemy phase and advance to next player turn."""
        s = self.state
        if not s or s.battle_ended:
            return
        self._run_enemy_phase()
        if self._check_battle_end():
            return
        s.current_round += 1
        if s.current_round > self.MAX_ROUNDS:
            s.battle_ended = True
            s.player_won = False
            return
        self._start_player_turn()

    def _start_player_turn(self) -> None:
        s = self.state
        assert s
        s.player_turn_active = True
        s.action_points = self.ACTION_POINTS_PER_TURN
        s.move_points = s.ranger_extra_move
        if "relic_ranger_move" in s.relic_ids:
            s.move_points += 1
        self._reset_attack_flags(True)
        self._process_graveyard_revivals()
        if s.current_round > 1:
            draw_count = self.CARDS_DRAWN_PER_TURN
            if "relic_extra_draw" in s.relic_ids:
                draw_count += 1
            self._draw_cards(draw_count)
            self._check_battle_end()

    def _end_player_turn(self) -> None:
        s = self.state
        assert s
        self._fire_triggers("OnTurnEnd")
        s.player_turn_active = False
        s.selected_hand_index = None
        s.selected_board_pos = None
        s.pending_spell_index = None
        s.spell_awaiting_unit = False
        s.spell_awaiting_pos = False

    def _draw_cards(self, count: int = -1) -> None:
        s = self.state
        assert s
        if count < 0:
            count = self.CARDS_DRAWN_PER_TURN
        for _ in range(count):
            if not s.draw_pile:
                s.fatigue_counter += 1
                s.player_hp -= s.fatigue_counter * self.FATIGUE_DAMAGE_STEP
                continue
            s.hand.append(s.draw_pile.pop(0))

    def _process_graveyard_revivals(self) -> None:
        s = self.state
        assert s
        for card in s.graveyard.tick_and_collect_revived():
            s.discard_pile.add(card)

    def _play_unit(self, hand_idx: int, x: int, y: int) -> bool:
        s = self.state
        assert s
        if hand_idx < 0 or hand_idx >= len(s.hand):
            return False
        card = s.hand[hand_idx]
        if card.card_type != CardType.Unit or s.action_points < card.cost:
            return False
        if not s.board.is_empty(x, y) or not s.board.is_player_territory(x, y):
            return False
        s.action_points -= card.cost
        s.hand.pop(hand_idx)
        unit = Unit.from_card(card.clone(), x, y, True)
        self._update_unit_attack(unit)
        s.board.place_unit(unit, x, y)
        return True

    def _move_unit(self, unit_idx: int, x: int, y: int) -> bool:
        s = self.state
        assert s
        units = [u for u in s.board.get_all_units() if u.is_player_side]
        if unit_idx < 0 or unit_idx >= len(units):
            return False
        unit = units[unit_idx]
        can_use_move = s.move_points >= self.UNIT_MOVE_AP_COST
        can_use_ap = s.action_points >= self.UNIT_MOVE_AP_COST
        if not can_use_move and not can_use_ap:
            return False
        if (x, y) not in s.board.get_adjacent_empty_cells(unit.grid_x, unit.grid_y, True):
            return False
        if s.board.move_unit(unit.grid_x, unit.grid_y, x, y):
            if can_use_move:
                s.move_points -= self.UNIT_MOVE_AP_COST
            else:
                s.action_points -= self.UNIT_MOVE_AP_COST
            self._update_unit_attack(unit)
            self._fire_triggers("OnUnitMoved", moved_unit=unit)
            return True
        return False

    def _attack_with_unit(self, unit_idx: int) -> None:
        s = self.state
        assert s
        units = [u for u in s.board.get_all_units() if u.is_player_side]
        if unit_idx < 0 or unit_idx >= len(units):
            return
        unit = units[unit_idx]
        if unit.has_attacked_this_turn or not self._can_attack(unit):
            return
        unit.has_attacked_this_turn = True
        self._execute_attack(unit)

    def _begin_or_cast_spell(self, hand_idx: int) -> None:
        s = self.state
        assert s
        if hand_idx < 0 or hand_idx >= len(s.hand):
            return
        card = s.hand[hand_idx]
        if card.card_type != CardType.Spell or s.action_points < card.cost:
            return

        if s.pending_spell_index == hand_idx:
            if card.needs_target_unit():
                s.spell_awaiting_unit = True
                return
            if card.needs_target_position():
                # Move targets position after unit; for non-unit-first positions (Summon).
                s.spell_awaiting_pos = True
                return
            self._cast_spell(hand_idx)
            return

        # Move: first select unit, then adjacent cell (two-step).
        if any(e.effect_type == "Move" for e in card.effects):
            s.pending_spell_index = hand_idx
            s.spell_awaiting_unit = True
            return

        if card.needs_target_unit() or card.needs_target_position():
            s.pending_spell_index = hand_idx
            return
        self._cast_spell(hand_idx)

    def _spell_target_unit(self, x: int, y: int) -> None:
        s = self.state
        assert s and s.pending_spell_index is not None
        unit = s.board.get_unit_at(x, y)
        if not unit:
            return
        card = s.hand[s.pending_spell_index]
        # Move spell needs a destination next.
        if any(e.effect_type == "Move" for e in card.effects):
            s.selected_board_pos = (x, y)
            s.spell_awaiting_unit = False
            s.spell_awaiting_pos = True
            return
        self._cast_spell(s.pending_spell_index, target_unit=unit)

    def _spell_target_pos(self, x: int, y: int) -> None:
        s = self.state
        assert s and s.pending_spell_index is not None
        card = s.hand[s.pending_spell_index]
        if any(e.effect_type == "Move" for e in card.effects) and s.selected_board_pos is not None:
            unit = s.board.get_unit_at(*s.selected_board_pos)
            self._cast_spell(s.pending_spell_index, target_unit=unit, target_pos=(x, y))
            return
        self._cast_spell(s.pending_spell_index, target_pos=(x, y))

    def _cast_spell(
        self,
        hand_idx: int,
        target_unit: Optional[Unit] = None,
        target_pos: Optional[tuple[int, int]] = None,
    ) -> None:
        s = self.state
        assert s
        if hand_idx < 0 or hand_idx >= len(s.hand):
            return
        card = s.hand[hand_idx]
        s.action_points -= card.cost
        s.hand.pop(hand_idx)
        self._execute_spell_effects(card, target_unit, target_pos)
        s.discard_pile.add(card)
        s.pending_spell_index = None
        s.spell_awaiting_unit = False
        s.spell_awaiting_pos = False
        s.selected_board_pos = None

    def _execute_spell_effects(
        self,
        card: Card,
        target_unit: Optional[Unit],
        target_pos: Optional[tuple[int, int]],
    ) -> None:
        s = self.state
        assert s
        for effect in card.effects:
            etype = effect.effect_type
            if etype == "Draw":
                self._draw_cards(effect.amount or 1)
            elif etype == "Summon":
                card_id = effect.unit_id
                count = effect.count
                positions = s.board.get_empty_cells(player_side=True)
                self.rng.shuffle(positions)
                placed = 0
                for pos in positions:
                    if placed >= count:
                        break
                    ucard = clone_card(card_id)
                    unit = Unit.from_card(ucard, pos[0], pos[1], True)
                    self._update_unit_attack(unit)
                    s.board.place_unit(unit, pos[0], pos[1])
                    placed += 1
            elif etype == "Knockback" and target_unit:
                s.board.try_knockback_unit(target_unit)
            elif etype == "Move" and target_unit and target_unit.is_player_side:
                if target_pos and target_pos in s.board.get_adjacent_empty_cells(
                    target_unit.grid_x, target_unit.grid_y, True
                ):
                    s.board.move_unit(target_unit.grid_x, target_unit.grid_y, target_pos[0], target_pos[1])
                    self._update_unit_attack(target_unit)
                    self._fire_triggers("OnUnitMoved", moved_unit=target_unit)
                else:
                    adj = s.board.get_adjacent_empty_cells(target_unit.grid_x, target_unit.grid_y, True)
                    if adj:
                        dest = adj[0]
                        s.board.move_unit(target_unit.grid_x, target_unit.grid_y, dest[0], dest[1])
                        self._update_unit_attack(target_unit)
                        self._fire_triggers("OnUnitMoved", moved_unit=target_unit)
            elif etype == "Heal" and target_unit:
                target_unit.current_health += effect.amount or 5
            elif etype == "Empower" and target_unit:
                target_unit.attack_bonus += effect.amount or 5
                self._update_unit_attack(target_unit)

    def _fire_triggers(self, event_name: str, moved_unit: Optional[Unit] = None) -> None:
        s = self.state
        assert s
        for unit in list(s.board.get_all_units()):
            for trigger in unit.card.triggers:
                if trigger.event_name != event_name:
                    continue
                if "OwnerMoved" in trigger.conditions and moved_unit is not unit:
                    continue
                for action in trigger.actions:
                    if action.action_type == "HealAdjacentAllies":
                        amt = action.amount or 5
                        for nx, ny in (
                            (unit.grid_x + 1, unit.grid_y),
                            (unit.grid_x - 1, unit.grid_y),
                            (unit.grid_x, unit.grid_y + 1),
                            (unit.grid_x, unit.grid_y - 1),
                        ):
                            ally = s.board.get_unit_at(nx, ny)
                            if ally and ally.is_player_side == unit.is_player_side:
                                ally.current_health += amt
                    elif action.action_type == "GainSelfAttack":
                        unit.attack_bonus += action.amount or 5
                        self._update_unit_attack(unit)
                    elif action.action_type == "TryAttack":
                        if not unit.has_attacked_this_turn and self._can_attack(unit):
                            # Extra attack that ignores once-per-turn for captain free hit.
                            unit.has_attacked_this_turn = False
                            self._execute_attack(unit)
                            unit.has_attacked_this_turn = True

    def _execute_attack(self, attacker: Unit) -> None:
        s = self.state
        assert s
        self._update_unit_attack(attacker)
        if not self._can_attack(attacker):
            return
        col = attacker.grid_x
        target_side = not attacker.is_player_side
        remaining = attacker.current_attack
        hit_unit = False

        while remaining > 0:
            target = s.board.get_next_unit_in_column(col, target_side)
            if not target:
                break
            hit_unit = True
            if remaining >= target.current_health:
                dmg = target.current_health
                remaining -= dmg
                target.current_health = 0
                self._handle_unit_death(target)
            else:
                target.current_health -= remaining
                remaining = 0

        if remaining <= 0:
            return

        if attacker.is_player_side:
            s.boss_hp -= remaining
        else:
            s.player_hp -= remaining

    def _handle_unit_death(self, unit: Unit) -> None:
        s = self.state
        assert s
        if not unit.is_player_side:
            s.board.remove_unit(unit)
            return
        if unit.card.is_derived_token:
            s.board.remove_unit(unit)
            return
        s.graveyard.try_add(unit.card.clone(), unit.revive_counter)
        s.board.remove_unit(unit)

    def _can_attack(self, unit: Unit) -> bool:
        s = self.state
        assert s
        is_front = s.board.is_front_row(unit.grid_x, unit.grid_y, unit.is_player_side)
        if unit.card.attack_type == AttackType.Melee:
            return is_front
        if unit.card.attack_type == AttackType.Ranged:
            return not is_front
        return True

    def _update_unit_attack(self, unit: Unit) -> None:
        s = self.state
        assert s
        if unit.card.attack_type == AttackType.Both:
            is_front = s.board.is_front_row(unit.grid_x, unit.grid_y, unit.is_player_side)
            base = unit.card.front_attack if is_front else unit.card.back_attack
        else:
            base = unit.card.attack
        unit.current_attack = base + unit.attack_bonus

    def _reset_attack_flags(self, player_side: bool) -> None:
        s = self.state
        assert s
        for u in s.board.get_all_units():
            if u.is_player_side == player_side:
                u.has_attacked_this_turn = False

    def _run_enemy_phase(self) -> None:
        s = self.state
        assert s and self._summoner_ai
        self._reset_attack_flags(False)
        action = self._summoner_ai.choose_next_action(s.board)
        if action.action_type == "Summon":
            for pos in action.summon_positions[: action.summon_count]:
                if not s.board.is_empty(*pos):
                    continue
                card = clone_card(action.summon_card_id)
                unit = Unit.from_card(card, pos[0], pos[1], False)
                self._update_unit_attack(unit)
                s.board.place_unit(unit, pos[0], pos[1])
        elif action.action_type == "Ability" and action.ability_id == "boss_growth":
            # GrowthAbility: +5 attack bonus to all enemy minions if count >= 3
            enemies = [u for u in s.board.get_all_units() if not u.is_player_side]
            if len(enemies) >= 3:
                for u in enemies:
                    u.attack_bonus += 5
                    self._update_unit_attack(u)

        for unit in list(s.board.get_all_units()):
            if unit.is_player_side:
                continue
            ai = EnemyUnitAI(self.rng)
            plan = ai.plan_turn(unit, s.board)
            if plan.move_to and plan.move_from:
                s.board.move_unit(plan.move_from[0], plan.move_from[1], plan.move_to[0], plan.move_to[1])
                self._update_unit_attack(unit)
            if plan.will_attack and not unit.has_attacked_this_turn:
                unit.has_attacked_this_turn = True
                self._execute_attack(unit)

    def _check_battle_end(self) -> bool:
        s = self.state
        assert s
        if s.boss_hp <= 0:
            s.battle_ended = True
            s.player_won = True
            return True
        if s.player_hp <= 0:
            s.battle_ended = True
            s.player_won = False
            return True
        return False

    def get_battle_outcome(self) -> tuple[bool, int, int]:
        s = self.state
        assert s and s.setup
        gold = 0
        if s.player_won and s.setup:
            gold = roll_gold_reward(
                s.enemy_minions,
                s.setup.gold_config,
                random.Random(s.seed + s.current_round * 31),
            )
        return s.player_won, s.player_hp, gold
