"""Card registry built from player_cards.json + enemy_cards.json."""

from __future__ import annotations

from functools import lru_cache

from cardfight.battle.card import (
    AttackType,
    Card,
    CardRarity,
    CardTrigger,
    CardType,
    SpellEffect,
    TriggerAction,
)
from cardfight.data_loader import load_cards


def _parse_attack_type(raw: str) -> AttackType:
    mapping = {"Melee": AttackType.Melee, "Ranged": AttackType.Ranged, "Both": AttackType.Both}
    return mapping.get(raw, AttackType.Melee)


def _parse_rarity(raw: str) -> CardRarity:
    mapping = {
        "Common": CardRarity.Common,
        "Rare": CardRarity.Rare,
        "Epic": CardRarity.Epic,
        "Legendary": CardRarity.Legendary,
    }
    return mapping.get(raw, CardRarity.Common)


def _parse_effect(data: dict) -> SpellEffect:
    etype = data.get("type", "")
    effect = SpellEffect(effect_type=etype)
    if etype == "Summon":
        effect.unit_id = data.get("unitId", "")
        effect.count = data.get("count", 1)
        effect.random_position = data.get("randomPosition", False)
        effect.needs_target_position = not effect.random_position
    elif etype == "Knockback":
        effect.needs_target_unit = True
        effect.target_enemy_unit = True
    elif etype == "Move":
        effect.needs_target_unit = True
        effect.target_enemy_unit = False
        effect.needs_target_position = True
    elif etype == "Draw":
        # C# uses drawCount; keep amount as fallback
        effect.amount = data.get("drawCount") or data.get("amount") or 1
    elif etype == "Heal":
        effect.amount = data.get("amount", 0)
        effect.needs_target_unit = data.get("targetUnit", False)
    elif etype == "Empower":
        effect.amount = data.get("amount", 5)
        effect.needs_target_unit = True
        effect.target_any_unit = True
    return effect


def _parse_triggers(raw: list | None) -> list[CardTrigger]:
    triggers: list[CardTrigger] = []
    for entry in raw or []:
        conditions = [c.get("type", "") for c in (entry.get("conditions") or []) if c.get("type")]
        actions: list[TriggerAction] = []
        for act in entry.get("actions") or []:
            actions.append(
                TriggerAction(
                    action_type=act.get("type", ""),
                    amount=int(act.get("amount", 0) or 0),
                )
            )
        triggers.append(
            CardTrigger(
                event_name=entry.get("eventName", ""),
                conditions=conditions,
                actions=actions,
            )
        )
    return triggers


def _build_card(data: dict) -> Card:
    ctype = CardType.Unit if data.get("type") == "Unit" else CardType.Spell
    card = Card(
        card_id=data["id"],
        name=data.get("name", data["id"]),
        cost=data.get("cost", 0),
        card_type=ctype,
        attack=data.get("attack", 0),
        health=data.get("health", 0),
        attack_type=_parse_attack_type(data.get("attackType", "Melee")),
        front_attack=data.get("frontAttack", 0),
        back_attack=data.get("backAttack", 0),
        is_derived_token=data.get("isDerivedToken", False),
        base_revive_counter=data.get("baseReviveCounter", 0),
        description=data.get("description", ""),
        rarity=_parse_rarity(data.get("rarity", "Common")),
        triggers=_parse_triggers(data.get("triggers")),
    )
    for eff in data.get("effects") or []:
        card.effects.append(_parse_effect(eff))
    return card


@lru_cache(maxsize=1)
def get_all_cards() -> dict[str, Card]:
    raw = load_cards()
    return {cid: _build_card(data) for cid, data in raw.items()}


def clone_card(card_id: str) -> Card:
    db = get_all_cards()
    if card_id not in db:
        raise KeyError(f"Unknown card: {card_id}")
    return db[card_id].clone()


def get_card(card_id: str) -> Card:
    return get_all_cards()[card_id]
