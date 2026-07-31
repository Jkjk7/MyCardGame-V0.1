"""Consistency tests against expected C# behavior."""

from __future__ import annotations

import random

import pytest

from cardfight.battle.card_registry import get_all_cards
from cardfight.battle.engine import BattleEngine
from cardfight.data_loader import load_chapter
from cardfight.run.map_graph import MapNodeType, generate_map
from cardfight.run.orchestrator import (
    RunState,
    ShopInventory,
    create_battle_setup,
    draw_card_choices,
)


@pytest.fixture
def chapter():
    return load_chapter()


def test_map_generator_fixed_seed(chapter):
    g1 = generate_map(chapter, seed=12345)
    g2 = generate_map(chapter, seed=12345)
    assert g1.start_node_id == g2.start_node_id
    assert g1.boss_node_id == g2.boss_node_id
    assert len(g1.nodes) == len(g2.nodes)
    start = g1.get_node(g1.start_node_id)
    assert start is not None
    assert start.type == MapNodeType.Battle


def test_map_generator_different_seeds(chapter):
    g1 = generate_map(chapter, seed=1)
    g2 = generate_map(chapter, seed=2)
    # structure may differ; at minimum both valid
    assert g1.validate()
    assert g2.validate()


def test_shop_inventory_deterministic():
    inv1 = ShopInventory.generate(seed=999, owned_relics=[])
    inv2 = ShopInventory.generate(seed=999, owned_relics=[])
    assert [c.card_id for c in inv1.cards] == [c.card_id for c in inv2.cards]
    assert [r["id"] for r in inv1.relics] == [r["id"] for r in inv2.relics]


def test_card_reward_pool_deterministic():
    c1 = draw_card_choices(3, seed=555)
    c2 = draw_card_choices(3, seed=555)
    assert c1 == c2
    assert len(c1) == 3


def test_battle_initial_state():
    run = RunState.create_new(seed=42)
    node = run.map.get_node(run.map.start_node_id)
    setup = create_battle_setup(node, run.chapter, run.seed, run.completed_combat_count)
    engine = BattleEngine(rng=random.Random(42))
    state = engine.start_battle(
        deck_ids=run.deck_ids,
        player_hp=run.current_hp,
        player_max_hp=run.max_hp,
        setup=setup,
        seed=run.seed + node.id,
    )
    assert state.player_hp == run.current_hp
    # Goblin nest summonerHp is 40 (maps.json), not legacy STARTING_BOSS_HP.
    assert state.boss_hp == 40
    assert state.boss_max_hp == 40
    assert state.board.row_count == 6  # boardRows 3 * 2
    assert len(state.hand) == BattleEngine.STARTING_HAND_SIZE
    assert state.action_points == BattleEngine.ACTION_POINTS_PER_TURN
    assert state.move_points >= 1  # RangerMovePassive


def test_cards_loaded():
    from cardfight.data_loader import RANGER_STARTING_DECK

    cards = get_all_cards()
    assert "ranger_claude" in cards
    assert "ranger_cursor" in cards
    assert "ranger_empower" in cards
    assert cards["ranger_claude"].cost == 1
    draw = cards["ranger_draw_two"].effects[0]
    assert draw.amount == 2
    empower = cards["ranger_empower"].effects[0]
    assert empower.effect_type == "Empower"
    assert empower.target_any_unit
    for cid in RANGER_STARTING_DECK:
        assert cid in cards


def test_shop_price_formula():
    from cardfight.run.orchestrator import get_relic_price, get_shop_price

    assert get_shop_price("ranger_cursor") == 50  # Common
    assert get_shop_price("ranger_claude") == 80  # Rare
    assert get_shop_price("ranger_captain") == 120  # Epic
    assert get_relic_price({"weight": 8}) == 48
    assert get_relic_price({"weight": 4}) == 95


def test_gold_reward_scaled():
    from cardfight.data_loader import GoldRewardConfig
    from cardfight.run.orchestrator import roll_gold_reward

    golds = [roll_gold_reward(0, GoldRewardConfig.normal_battle(), random.Random(i)) for i in range(50)]
    assert min(golds) >= 50  # 25 * 2.0 — covers Common shop card
    assert max(golds) <= 110  # 55 * 2.0
    assert min(golds) >= 50


def test_env_random_run_seeds_differ():
    from cardfight.env.run_env import CardFightRunEnv

    env = CardFightRunEnv(seed=1, randomize_run_seed=True)
    _, info_a = env.reset(seed=999)
    _, info_b = env.reset()
    _, info_c = env.reset()
    assert info_a["run_seed"] == 999
    assert info_b["run_seed"] != info_a["run_seed"]
    assert info_c["run_seed"] != info_b["run_seed"]


def test_env_fixed_eval_seeds():
    from cardfight.env.run_env import CardFightRunEnv

    env = CardFightRunEnv(seed=1, randomize_run_seed=False)
    _, info1 = env.reset(seed=1000)
    start1 = env.orchestrator.run.map.start_node_id
    _, info2 = env.reset(seed=1000)
    start2 = env.orchestrator.run.map.start_node_id
    _, info3 = env.reset(seed=1001)
    assert info1["run_seed"] == info2["run_seed"] == 1000
    assert info3["run_seed"] == 1001
    assert start1 == start2
    assert env.orchestrator.run.seed == 1001


def test_graveyard_full_removes_unit_from_board():
    """Match C# CombatResolver: unit always leaves board even when graveyard is full."""
    from cardfight.battle.board import Board
    from cardfight.battle.card_registry import clone_card
    from cardfight.battle.engine import BattleEngine, BattleState
    from cardfight.battle.piles import Graveyard
    from cardfight.battle.unit import Unit

    board = Board()
    graveyard = Graveyard(capacity=2)
    graveyard.try_add(clone_card("enemy_goblin_warrior"), 2)
    graveyard.try_add(clone_card("enemy_goblin_warrior"), 2)

    card = clone_card("enemy_goblin_warrior")
    unit = Unit.from_card(card, 0, 1, True)
    unit.current_health = 0
    board.place_unit(unit, 0, 1)

    engine = BattleEngine()
    engine.state = BattleState(
        board=board,
        player_hp=20,
        player_max_hp=20,
        boss_hp=100,
        boss_max_hp=100,
        action_points=3,
        move_points=0,
        current_round=1,
        graveyard=graveyard,
    )

    engine._handle_unit_death(unit)
    assert board.get_unit_at(0, 1) is None
    assert len(graveyard.entries) == 2


def test_execute_attack_does_not_hang_when_graveyard_full():
    from cardfight.battle.board import Board
    from cardfight.battle.card_registry import clone_card
    from cardfight.battle.engine import BattleEngine, BattleState
    from cardfight.battle.piles import Graveyard
    from cardfight.battle.unit import Unit

    board = Board()
    graveyard = Graveyard(capacity=2)
    graveyard.try_add(clone_card("enemy_goblin_warrior"), 2)
    graveyard.try_add(clone_card("enemy_goblin_warrior"), 2)

    card = clone_card("enemy_goblin_warrior")
    unit = Unit.from_card(card, 0, 1, True)
    unit.current_health = 1
    board.place_unit(unit, 0, 1)

    enemy = Unit.from_card(clone_card("enemy_goblin_warrior"), 0, 2, False)
    enemy.current_attack = 5
    board.place_unit(enemy, 0, 2)

    engine = BattleEngine()
    engine.state = BattleState(
        board=board,
        player_hp=20,
        player_max_hp=20,
        boss_hp=100,
        boss_max_hp=100,
        action_points=3,
        move_points=0,
        current_round=1,
        graveyard=graveyard,
    )

    engine._execute_attack(enemy)
    assert board.get_unit_at(0, 1) is None


def test_summoner_card_ids_exist_in_registry():
    from cardfight.battle.card_registry import get_all_cards
    from cardfight.battle.summoner_registry import SUMMONERS, SummonerActionType

    cards = get_all_cards()
    for summoner in SUMMONERS.values():
        for action in summoner.action_pool:
            if action.action_type == SummonerActionType.Summon:
                assert action.card_id in cards, f"{summoner.summoner_id} references unknown card {action.card_id}"


def test_generate_map_never_returns_none(chapter):
    from cardfight.run.map_graph import generate_map

    for seed in range(500):
        graph = generate_map(chapter, seed)
        assert graph is not None
        assert graph.start_node_id >= 0
        assert graph.boss_node_id >= 0
        assert len(graph.nodes) >= 2

    # Known hard seed: fails attempts 0-32 (adjacent_reward), succeeds at attempt 33.
    graph = generate_map(chapter, 160885)
    assert graph.validate()
    assert graph.count_battles() >= chapter.min_battles - 1
