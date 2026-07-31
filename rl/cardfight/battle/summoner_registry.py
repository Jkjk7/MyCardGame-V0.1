"""Summoner definitions for enemy AI."""

from __future__ import annotations

from dataclasses import dataclass, field
from enum import Enum, auto


class SummonerActionType(Enum):
    Summon = auto()
    Ability = auto()


@dataclass
class SummonerActionDef:
    action_id: str
    action_type: SummonerActionType
    card_id: str = ""
    summon_count: int = 1
    ability_id: str = ""
    base_weight: float = 1.0


@dataclass
class SummonerDefinition:
    summoner_id: str
    display_name: str
    repeat_penalty: float = 0.3
    variety_bonus: float = 1.5
    action_pool: list[SummonerActionDef] = field(default_factory=list)


SUMMONERS: dict[str, SummonerDefinition] = {
    "summoner_evil_tree": SummonerDefinition(
        summoner_id="summoner_evil_tree",
        display_name="邪恶大树",
        repeat_penalty=0.25,
        variety_bonus=1.6,
        action_pool=[
            SummonerActionDef("summon_branch", SummonerActionType.Summon, "enemy_evil_branch"),
            SummonerActionDef("summon_root", SummonerActionType.Summon, "enemy_evil_root"),
            SummonerActionDef(
                "cast_growth",
                SummonerActionType.Ability,
                ability_id="boss_growth",
                base_weight=1.1,
            ),
        ],
    ),
    "summoner_goblin_nest": SummonerDefinition(
        summoner_id="summoner_goblin_nest",
        display_name="哥布林巢穴",
        repeat_penalty=0.3,
        variety_bonus=1.5,
        action_pool=[
            SummonerActionDef("summon_goblin_warrior", SummonerActionType.Summon, "enemy_goblin_warrior", 1),
            SummonerActionDef("summon_goblin_archers", SummonerActionType.Summon, "enemy_goblin_archer", 2),
        ],
    ),
    "summoner_goblin_big_nest": SummonerDefinition(
        summoner_id="summoner_goblin_big_nest",
        display_name="哥布林大巢穴",
        repeat_penalty=0.3,
        variety_bonus=1.5,
        action_pool=[
            SummonerActionDef("summon_goblin_elite_warrior", SummonerActionType.Summon, "enemy_goblin_elite_warrior", 1),
            SummonerActionDef("summon_goblin_archers", SummonerActionType.Summon, "enemy_goblin_archer", 2),
        ],
    ),
}


def get_summoner(summoner_id: str) -> SummonerDefinition:
    if summoner_id not in SUMMONERS:
        raise KeyError(f"Unknown summoner: {summoner_id}")
    return SUMMONERS[summoner_id]
