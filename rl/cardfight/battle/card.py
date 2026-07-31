"""Battle domain models."""

from __future__ import annotations

from dataclasses import dataclass, field
from enum import Enum, auto
from typing import Any


class CardType(Enum):
    Unit = auto()
    Spell = auto()


class AttackType(Enum):
    Melee = auto()
    Ranged = auto()
    Both = auto()


class CardRarity(Enum):
    Common = auto()
    Rare = auto()
    Epic = auto()
    Legendary = auto()


@dataclass
class SpellEffect:
    effect_type: str
    needs_target_unit: bool = False
    target_enemy_unit: bool = False
    target_any_unit: bool = False
    needs_target_position: bool = False
    unit_id: str = ""
    count: int = 1
    random_position: bool = False
    amount: int = 0
    pending_positions: list[tuple[int, int]] = field(default_factory=list)

    def clone(self) -> SpellEffect:
        return SpellEffect(
            effect_type=self.effect_type,
            needs_target_unit=self.needs_target_unit,
            target_enemy_unit=self.target_enemy_unit,
            target_any_unit=self.target_any_unit,
            needs_target_position=self.needs_target_position,
            unit_id=self.unit_id,
            count=self.count,
            random_position=self.random_position,
            amount=self.amount,
            pending_positions=list(self.pending_positions),
        )


@dataclass
class TriggerAction:
    action_type: str
    amount: int = 0


@dataclass
class CardTrigger:
    event_name: str
    conditions: list[str] = field(default_factory=list)
    actions: list[TriggerAction] = field(default_factory=list)

    def clone(self) -> CardTrigger:
        return CardTrigger(
            event_name=self.event_name,
            conditions=list(self.conditions),
            actions=[TriggerAction(a.action_type, a.amount) for a in self.actions],
        )


@dataclass
class Card:
    card_id: str
    name: str
    cost: int
    card_type: CardType
    attack: int = 0
    health: int = 0
    attack_type: AttackType = AttackType.Melee
    front_attack: int = 0
    back_attack: int = 0
    is_derived_token: bool = False
    base_revive_counter: int = 0
    description: str = ""
    rarity: CardRarity = CardRarity.Common
    effects: list[SpellEffect] = field(default_factory=list)
    triggers: list[CardTrigger] = field(default_factory=list)

    def needs_target_unit(self) -> bool:
        return any(e.needs_target_unit for e in self.effects)

    def needs_enemy_target_unit(self) -> bool:
        return any(e.needs_target_unit and e.target_enemy_unit and not e.target_any_unit for e in self.effects)

    def needs_any_unit_target(self) -> bool:
        return any(e.needs_target_unit and e.target_any_unit for e in self.effects)

    def needs_target_position(self) -> bool:
        return any(e.needs_target_position for e in self.effects)

    def clone(self) -> Card:
        return Card(
            card_id=self.card_id,
            name=self.name,
            cost=self.cost,
            card_type=self.card_type,
            attack=self.attack,
            health=self.health,
            attack_type=self.attack_type,
            front_attack=self.front_attack,
            back_attack=self.back_attack,
            is_derived_token=self.is_derived_token,
            base_revive_counter=self.base_revive_counter,
            description=self.description,
            rarity=self.rarity,
            effects=[e.clone() for e in self.effects],
            triggers=[t.clone() for t in self.triggers],
        )
