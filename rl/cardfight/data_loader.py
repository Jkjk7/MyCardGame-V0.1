"""Load game JSON data from Assets/Resources."""

from __future__ import annotations

import json
from dataclasses import dataclass
from functools import lru_cache
from typing import Any

from cardfight.paths import DATA_ROOT


def _load_json(relative: str) -> Any:
    path = DATA_ROOT / relative
    with path.open(encoding="utf-8") as f:
        return json.load(f)


@dataclass
class ChapterDefinition:
    chapter_id: str
    mainline_length: int
    min_fork_count: int
    max_fork_count: int
    min_battles: int
    max_battles: int
    min_reward_nodes: int
    max_reward_nodes: int
    max_consecutive_same_type: int
    boss_map_id: str
    starting_hp: int
    starting_gold: int
    campfire_heal_ratio: float
    remove_card_cost: int


@dataclass
class BattleMapConfig:
    map_id: str
    display_name: str
    summoner_id: str
    board_rows: int
    board_cols: int
    is_boss_map: bool
    difficulty: str = "Easy"
    summoner_hp: int = 100

    @property
    def total_rows(self) -> int:
        """C# BattleMapConfig.TotalRows = boardRows * 2 (player + enemy halves)."""
        return self.board_rows * 2


@dataclass
class GoldRewardConfig:
    # Synced with C# GoldRewardConfig (+ GOLD_REWARD_MULTIPLIER).
    # Common shop card = 50; after *2.0 one win always covers Common.
    min_gold: int = 25
    max_gold: int = 55
    penalty_per_minion: int = 2

    @classmethod
    def normal_battle(cls) -> GoldRewardConfig:
        return cls()

    @classmethod
    def boss_battle(cls) -> GoldRewardConfig:
        return cls(min_gold=50, max_gold=90, penalty_per_minion=3)


GOLD_REWARD_MULTIPLIER = 2.0


@lru_cache(maxsize=1)
def load_chapter(chapter_id: str = "chapter1") -> ChapterDefinition:
    data = _load_json("Run/Chapter1/chapter.json")
    return ChapterDefinition(
        chapter_id=data.get("chapterId", chapter_id),
        mainline_length=data["mainlineLength"],
        min_fork_count=data["minForkCount"],
        max_fork_count=data["maxForkCount"],
        min_battles=data["minBattles"],
        max_battles=data["maxBattles"],
        min_reward_nodes=data["minRewardNodes"],
        max_reward_nodes=data["maxRewardNodes"],
        max_consecutive_same_type=data["maxConsecutiveSameType"],
        boss_map_id=data["bossMapId"],
        starting_hp=data["startingHp"],
        starting_gold=data["startingGold"],
        campfire_heal_ratio=data["campfireHealRatio"],
        remove_card_cost=data["removeCardCost"],
    )


@lru_cache(maxsize=1)
def load_cards() -> dict[str, dict[str, Any]]:
    """Merge player_cards.json + enemy_cards.json (C# CardDatabase)."""
    result: dict[str, dict[str, Any]] = {}
    for relative in ("Cards/player_cards.json", "Cards/enemy_cards.json"):
        data = _load_json(relative)
        for entry in data.get("cards", []):
            result[entry["id"]] = entry
    return result


@lru_cache(maxsize=1)
def load_card_pool() -> list[str]:
    """Chapter card pool ids only; rarity/price come from card data."""
    data = _load_json("Run/Chapter1/card_pool.json")
    ids: list[str] = []
    for entry in data.get("cards", []):
        cid = entry.get("id")
        if cid and cid not in ids:
            ids.append(cid)
    return ids


@lru_cache(maxsize=1)
def load_events() -> list[dict[str, Any]]:
    data = _load_json("Run/Chapter1/events.json")
    return data.get("events", [])


@lru_cache(maxsize=1)
def load_relics() -> list[dict[str, Any]]:
    data = _load_json("Run/Chapter1/relics.json")
    return data.get("relics", [])


@lru_cache(maxsize=1)
def load_maps() -> tuple[str, dict[str, BattleMapConfig], list[str]]:
    data = _load_json("Battle/maps.json")
    default_id = data["defaultMapId"]
    maps: dict[str, BattleMapConfig] = {}
    combat_ids: list[str] = []
    for entry in data["maps"]:
        cfg = BattleMapConfig(
            map_id=entry["mapId"],
            display_name=entry["displayName"],
            summoner_id=entry["summonerId"],
            board_rows=entry["boardRows"],
            board_cols=entry["boardCols"],
            is_boss_map=entry.get("isBossMap", False),
            difficulty=entry.get("difficulty", "Easy"),
            summoner_hp=entry.get("summonerHp", 100) or 100,
        )
        maps[cfg.map_id] = cfg
        if not cfg.is_boss_map:
            combat_ids.append(cfg.map_id)
    return default_id, maps, combat_ids


# Synced with C# PlayerClass.Ranger()
RANGER_STARTING_DECK = [
    "ranger_claude",
    "ranger_claude",
    "ranger_cursor",
    "ranger_cursor",
    "ranger_move",
    "ranger_move",
    "ranger_draw_two",
    "ranger_empower",
]
