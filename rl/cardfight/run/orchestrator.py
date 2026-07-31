"""Run state and orchestration."""

from __future__ import annotations

import random
from dataclasses import dataclass, field
from enum import Enum, auto
from typing import Any, Optional

from cardfight.data_loader import (
    GoldRewardConfig,
    RANGER_STARTING_DECK,
    load_chapter,
    load_events,
    load_maps,
    load_relics,
)
from cardfight.run.map_graph import MapGraph, MapNode, MapNodeType, generate_map


class RunPhase(Enum):
    MapSelect = auto()
    Battle = auto()
    CardReward = auto()
    Shop = auto()
    Event = auto()
    Campfire = auto()
    Done = auto()


@dataclass
class BattleSetup:
    map_id: str
    is_boss: bool
    map_node_id: int
    gold_config: GoldRewardConfig = field(default_factory=GoldRewardConfig.normal_battle)


@dataclass
class BattleResult:
    won: bool
    remaining_hp: int = 0
    gold_earned: int = 0
    remaining_minions_at_win: int = 0
    card_picked_id: str = ""
    skipped_card_pick: bool = False
    is_boss_victory: bool = False


@dataclass
class RunState:
    chapter_id: str = "chapter1"
    seed: int = 0
    current_hp: int = 100
    max_hp: int = 100
    gold: int = 0
    player_class_id: str = "ranger"
    deck_ids: list[str] = field(default_factory=list)
    relic_ids: list[str] = field(default_factory=list)
    map: MapGraph = field(default_factory=MapGraph)
    current_node_id: int = -1
    completed_combat_count: int = 0
    run_completed: bool = False
    run_failed: bool = False

    @property
    def chapter(self):
        return load_chapter(self.chapter_id)

    @classmethod
    def create_new(cls, class_id: str = "ranger", seed: int = 0, chapter_id: str = "chapter1") -> RunState:
        chapter = load_chapter(chapter_id)
        state = cls(
            chapter_id=chapter_id,
            seed=seed,
            player_class_id=class_id,
            current_hp=chapter.starting_hp,
            max_hp=chapter.starting_hp,
            gold=chapter.starting_gold,
            deck_ids=list(RANGER_STARTING_DECK),
            relic_ids=[],
            map=generate_map(chapter, seed),
            current_node_id=-1,
        )
        state.map.initialize_navigation(state.current_node_id)
        return state

    def sync_hp_from_battle(self, remaining_hp: int) -> None:
        self.current_hp = max(0, min(remaining_hp, self.max_hp))

    def is_over(self) -> bool:
        return self.run_failed or self.run_completed


def create_battle_setup(node: MapNode, chapter, seed: int, completed_combat_count: int) -> BattleSetup:
    if node.type == MapNodeType.Boss:
        return BattleSetup(
            map_id=chapter.boss_map_id,
            is_boss=True,
            map_node_id=node.id,
            gold_config=GoldRewardConfig.boss_battle(),
        )
    rng = random.Random(seed + node.id * 17)
    default_id, maps, combat_ids = load_maps()
    battle_index = completed_combat_count + 1
    difficulty = "Easy" if battle_index <= 2 else "Medium"
    pool = [mid for mid in combat_ids if maps[mid].difficulty == difficulty]
    if not pool:
        pool = combat_ids or [default_id]
    map_id = rng.choice(pool)
    return BattleSetup(
        map_id=map_id,
        is_boss=False,
        map_node_id=node.id,
        gold_config=GoldRewardConfig.normal_battle(),
    )


def weighted_pick(values: list[int], weights: list[int], rng: random.Random) -> int:
    total = sum(weights)
    roll = rng.randint(0, total - 1)
    acc = 0
    for val, w in zip(values, weights):
        acc += w
        if roll < acc:
            return val
    return values[-1]


def roll_gold_reward(remaining_minions: int, config: GoldRewardConfig, rng: random.Random) -> int:
    from cardfight.data_loader import GOLD_REWARD_MULTIPLIER

    values: list[int] = []
    weights: list[int] = []
    for gold in range(config.min_gold, config.max_gold + 1):
        base_weight = config.max_gold - gold + 1
        effective = max(0, base_weight - remaining_minions * config.penalty_per_minion)
        if effective <= 0:
            continue
        values.append(gold)
        weights.append(effective)
    if not values:
        return int(round(config.min_gold * GOLD_REWARD_MULTIPLIER))
    return int(round(weighted_pick(values, weights, rng) * GOLD_REWARD_MULTIPLIER))


def draw_card_choices(count: int, seed: int, exclude: Optional[list[str]] = None) -> list[str]:
    from cardfight.battle.card import CardRarity
    from cardfight.battle.card_registry import get_card
    from cardfight.data_loader import load_card_pool

    draw_weight = {
        CardRarity.Common: 10,
        CardRarity.Rare: 5,
        CardRarity.Epic: 2,
        CardRarity.Legendary: 1,
    }
    rng = random.Random(seed)
    entries: list[tuple[str, int]] = []
    for cid in load_card_pool():
        if exclude is not None and cid in exclude:
            continue
        try:
            rarity = get_card(cid).rarity
        except KeyError:
            rarity = CardRarity.Common
        entries.append((cid, draw_weight.get(rarity, 10)))

    result: list[str] = []
    while len(result) < count and entries:
        total = sum(max(1, w) for _, w in entries)
        roll = rng.randint(0, total - 1)
        acc = 0
        picked_idx = 0
        for i, (cid, w) in enumerate(entries):
            acc += max(1, w)
            if roll < acc:
                picked_idx = i
                break
        picked_id = entries[picked_idx][0]
        result.append(picked_id)
        entries = [e for e in entries if e[0] != picked_id]
    return result


@dataclass
class ShopCardOffer:
    card_id: str


@dataclass
class ShopInventory:
    cards: list[ShopCardOffer] = field(default_factory=list)
    relics: list[dict[str, Any]] = field(default_factory=list)

    @classmethod
    def generate(cls, seed: int, owned_relics: list[str]) -> ShopInventory:
        from cardfight.data_loader import load_card_pool, load_relics

        rng = random.Random(seed)
        inv = cls()
        card_pool = list(load_card_pool())
        while len(inv.cards) < 3 and card_pool:
            idx = rng.randint(0, len(card_pool) - 1)
            inv.cards.append(ShopCardOffer(card_id=card_pool.pop(idx)))

        relic_pool = [r for r in load_relics() if r["id"] not in owned_relics]
        while len(inv.relics) < 2 and relic_pool:
            idx = rng.randint(0, len(relic_pool) - 1)
            inv.relics.append(relic_pool.pop(idx))
        return inv


def get_shop_price(card_id: str) -> int:
    """C# ShopPriceTable.GetPriceFromRarity."""
    from cardfight.battle.card import CardRarity
    from cardfight.battle.card_registry import get_card

    prices = {
        CardRarity.Common: 50,
        CardRarity.Rare: 80,
        CardRarity.Epic: 120,
        CardRarity.Legendary: 180,
    }
    try:
        return prices[get_card(card_id).rarity]
    except KeyError:
        return 50


RELIC_PRICE_BASE = 380


def get_relic_price(relic: dict[str, Any]) -> int:
    """C# ShopPriceTable.GetPriceFromWeight for relics."""
    w = max(1, int(relic.get("weight", 8)))
    return int(round(RELIC_PRICE_BASE / float(w)))


def get_random_event(seed: int) -> dict[str, Any]:
    events = load_events()
    if not events:
        return {
            "id": "fallback",
            "title": "神秘神龛",
            "body": "你发现一座古老神龛。",
            "choices": [{"text": "祈祷（+15 HP）", "effects": [{"type": "Heal", "value": 15}]}],
        }
    rng = random.Random(seed)
    return events[rng.randint(0, len(events) - 1)]


def can_choose_event(choice: dict[str, Any], run: RunState) -> bool:
    effects = choice.get("effects") or []
    if not effects:
        return True
    gold_cost = sum(e.get("value", 0) for e in effects if e.get("type") == "LoseGold")
    if run.gold < gold_cost:
        return False
    for e in effects:
        if e.get("type") == "RemoveCard" and not run.deck_ids:
            return False
    return True


def apply_event_effects(effects: list[dict[str, Any]], run: RunState) -> None:
    for effect in effects:
        etype = effect.get("type")
        value = effect.get("value", 0)
        if etype == "Heal":
            run.current_hp = min(run.max_hp, run.current_hp + value)
        elif etype == "Damage":
            run.current_hp = max(0, run.current_hp - value)
        elif etype == "GainGold":
            run.gold += value
        elif etype == "LoseGold":
            if run.gold >= value:
                run.gold -= value
        elif etype == "AddCard":
            card_id = effect.get("cardId")
            if card_id:
                run.deck_ids.append(card_id)
        elif etype == "RemoveCard":
            if run.deck_ids:
                run.deck_ids.pop()


@dataclass
class RunContext:
    """Tracks transient UI-equivalent state for headless run."""

    phase: RunPhase = RunPhase.MapSelect
    pending_battle: Optional[BattleSetup] = None
    pending_battle_result: Optional[BattleResult] = None
    card_reward_choices: list[str] = field(default_factory=list)
    pending_gold_earned: int = 0
    shop_inventory: Optional[ShopInventory] = None
    current_event: Optional[dict[str, Any]] = None
    active_node_id: int = -1
    remove_card_mode: bool = False

    def reset_transient(self) -> None:
        self.pending_battle = None
        self.pending_battle_result = None
        self.card_reward_choices.clear()
        self.pending_gold_earned = 0
        self.shop_inventory = None
        self.current_event = None
        self.remove_card_mode = False


class RunOrchestrator:
    """Headless run state machine mirroring RunManager flow."""

    def __init__(self, run: Optional[RunState] = None, seed: int = 42):
        self.run = run or RunState.create_new(seed=seed)
        self.ctx = RunContext()

    def reset(self, seed: int = 42, class_id: str = "ranger") -> RunState:
        self.run = RunState.create_new(class_id=class_id, seed=seed)
        self.ctx = RunContext(phase=RunPhase.MapSelect)
        return self.run

    def available_map_nodes(self) -> list[MapNode]:
        return self.run.map.available_nodes()

    def select_map_node(self, node_id: int) -> None:
        if self.run.is_over() or self.ctx.phase != RunPhase.MapSelect:
            return
        node = self.run.map.get_node(node_id)
        if not node or not node.is_available or node.is_locked:
            return

        self.run.current_node_id = node_id
        node.is_available = False
        self.ctx.active_node_id = node_id

        if node.is_combat_node:
            setup = create_battle_setup(
                node, self.run.chapter, self.run.seed, self.run.completed_combat_count
            )
            self.ctx.pending_battle = setup
            self.ctx.phase = RunPhase.Battle
            return

        if node.type == MapNodeType.Shop:
            self.ctx.shop_inventory = ShopInventory.generate(
                self.run.seed + node.id, self.run.relic_ids
            )
            self.ctx.phase = RunPhase.Shop
        elif node.type == MapNodeType.Event:
            self.ctx.current_event = get_random_event(self.run.seed + node.id * 13)
            self.ctx.phase = RunPhase.Event
        elif node.type == MapNodeType.Campfire:
            self.ctx.phase = RunPhase.Campfire
        else:
            self._complete_current_node()

    def on_battle_finished(self, result: BattleResult) -> None:
        self.run.sync_hp_from_battle(result.remaining_hp)
        if not result.won:
            self.run.run_failed = True
            self.ctx.phase = RunPhase.Done
            return

        self.run.gold += result.gold_earned
        if result.card_picked_id:
            self.run.deck_ids.append(result.card_picked_id)

        node_id = self.ctx.active_node_id
        is_boss = result.is_boss_victory or (
            self.run.map.get_node(node_id) and self.run.map.get_node(node_id).type == MapNodeType.Boss
        )

        if is_boss:
            self.run.run_completed = True
            self.run.map.complete_node(node_id)
            self.ctx.phase = RunPhase.Done
            return

        self.run.completed_combat_count += 1
        self.run.map.complete_node(node_id)
        self.ctx.phase = RunPhase.MapSelect
        self.ctx.pending_battle = None

    def stage_battle_reward(self, gold_earned: int, reward_seed: int) -> None:
        self.ctx.pending_gold_earned = gold_earned
        self.ctx.card_reward_choices = draw_card_choices(3, reward_seed)
        self.ctx.phase = RunPhase.CardReward

    def finalize_battle_reward(self, card_id: str, skipped: bool) -> None:
        result = BattleResult(
            won=True,
            remaining_hp=self.run.current_hp,
            gold_earned=self.ctx.pending_gold_earned,
            card_picked_id="" if skipped else card_id,
            skipped_card_pick=skipped,
        )
        self.on_battle_finished(result)

    def shop_action(self, action: int) -> None:
        """0..2 buy card, 3..4 buy relic, 5 remove card, 6 leave."""
        if self.ctx.phase != RunPhase.Shop or not self.ctx.shop_inventory:
            return
        inv = self.ctx.shop_inventory
        chapter = self.run.chapter

        if action == 6:
            self._complete_current_node()
            return

        if action == 5:
            if self.run.gold >= chapter.remove_card_cost and self.run.deck_ids:
                self.ctx.remove_card_mode = True
            return

        if self.ctx.remove_card_mode:
            if 0 <= action < len(self.run.deck_ids):
                self.run.gold -= chapter.remove_card_cost
                card_id = self._unique_deck_cards()[action]
                self.run.deck_ids.remove(card_id)
            self.ctx.remove_card_mode = False
            return

        if 0 <= action < len(inv.cards):
            offer = inv.cards[action]
            price = get_shop_price(offer.card_id)
            if self.run.gold >= price:
                self.run.gold -= price
                self.run.deck_ids.append(offer.card_id)
                inv.cards.pop(action)
        elif 0 <= action - 3 < len(inv.relics):
            relic = inv.relics[action - 3]
            price = get_relic_price(relic)
            rid = relic["id"]
            if self.run.gold >= price and rid not in self.run.relic_ids:
                self.run.gold -= price
                self.run.relic_ids.append(rid)
                inv.relics.pop(action - 3)

    def event_action(self, choice_index: int) -> None:
        if self.ctx.phase != RunPhase.Event or not self.ctx.current_event:
            return
        choices = self.ctx.current_event.get("choices", [])
        if choice_index < 0 or choice_index >= len(choices):
            return
        choice = choices[choice_index]
        if not can_choose_event(choice, self.run):
            return
        apply_event_effects(choice.get("effects") or [], self.run)
        self._complete_current_node()

    def campfire_action(self, rest: bool) -> None:
        if self.ctx.phase != RunPhase.Campfire:
            return
        if rest:
            heal = max(1, round(self.run.max_hp * self.run.chapter.campfire_heal_ratio))
            self.run.current_hp = min(self.run.max_hp, self.run.current_hp + heal)
        self._complete_current_node()

    def _unique_deck_cards(self) -> list[str]:
        seen: set[str] = set()
        unique: list[str] = []
        for cid in self.run.deck_ids:
            if cid not in seen:
                seen.add(cid)
                unique.append(cid)
        return unique

    def _complete_current_node(self) -> None:
        node_id = self.ctx.active_node_id
        if node_id >= 0:
            self.run.map.complete_node(node_id)
            self.run.current_node_id = node_id
        self.ctx.shop_inventory = None
        self.ctx.current_event = None
        self.ctx.remove_card_mode = False
        self.ctx.phase = RunPhase.MapSelect
