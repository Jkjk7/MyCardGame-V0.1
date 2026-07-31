"""On-board unit state."""

from __future__ import annotations

from dataclasses import dataclass

from cardfight.battle.card import AttackType, Card


@dataclass
class Unit:
    card: Card
    current_health: int
    current_attack: int
    grid_x: int
    grid_y: int
    is_player_side: bool
    has_attacked_this_turn: bool = False
    revive_counter: int = 0
    attack_bonus: int = 0

    @classmethod
    def from_card(cls, card: Card, x: int, y: int, is_player_side: bool) -> Unit:
        atk = card.front_attack if card.attack_type == AttackType.Both else card.attack
        return cls(
            card=card,
            current_health=card.health,
            current_attack=atk,
            grid_x=x,
            grid_y=y,
            is_player_side=is_player_side,
            revive_counter=card.base_revive_counter,
        )
