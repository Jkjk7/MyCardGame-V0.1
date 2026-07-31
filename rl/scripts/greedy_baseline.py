"""Simple heuristic baseline to test whether full runs are winnable."""

from __future__ import annotations

import argparse
import sys

sys.path.insert(0, ".")

import numpy as np
from sb3_contrib.common.wrappers import ActionMasker

from cardfight.battle.engine import BattleActionType
from cardfight.env.action_space import ActionEntry, build_action_mask
from cardfight.env.run_env import CardFightRunEnv
from cardfight.run.map_graph import MapNodeType
from cardfight.run.orchestrator import RunPhase


def _unwrap(env):
    while hasattr(env, "env"):
        env = env.env
    return env


def _pick_greedy_action(base: CardFightRunEnv) -> tuple[int, str]:
    mask, entries = build_action_mask(base.orchestrator, base.battle_engine)
    valid = [i for i, v in enumerate(mask) if v > 0]
    if not valid:
        return 0, "noop"

    phase = base.orchestrator.ctx.phase
    run = base.orchestrator.run

    if phase == RunPhase.MapSelect:
        nodes = base.orchestrator.available_map_nodes()
        if not nodes:
            return valid[0], entries[valid[0]].description

        def score(node):
            if node.type == MapNodeType.Boss:
                return 1000
            if node.type == MapNodeType.Battle:
                return 500 + node.layer
            if node.type == MapNodeType.Campfire and run.current_hp < run.max_hp * 0.6:
                return 400 + node.layer
            if node.type == MapNodeType.Shop and run.gold >= 50:
                return 200 + node.layer
            if node.type == MapNodeType.Event:
                return 150 + node.layer
            return node.layer

        best_node = max(nodes, key=score)
        for i in valid:
            e = entries[i]
            if e.payload[0] == "map" and e.payload[1] == best_node.id:
                return i, e.description
        return valid[0], entries[valid[0]].description

    if phase == RunPhase.Battle:
        priority = {
            BattleActionType.PlayUnit: 0,
            BattleActionType.Attack: 1,
            BattleActionType.BeginSpell: 2,
            BattleActionType.MoveUnit: 3,
            BattleActionType.SpellTargetUnit: 4,
            BattleActionType.SpellTargetPos: 5,
            BattleActionType.EndTurn: 9,
        }

        def battle_rank(idx: int) -> tuple[int, int]:
            payload = entries[idx].payload
            if payload[0] != "battle":
                return (99, idx)
            action = payload[1]
            return (priority.get(action[0], 50), idx)

        best = min(valid, key=battle_rank)
        return best, entries[best].description

    if phase == RunPhase.CardReward:
        for i in valid:
            if entries[i].payload[0] == "reward" and entries[i].payload[1] == -1:
                return i, entries[i].description
        return valid[0], entries[valid[0]].description

    if phase == RunPhase.Shop:
        for i in valid:
            if entries[i].payload == ("shop", 6):
                return i, "leave shop"
        return valid[0], entries[valid[0]].description

    if phase == RunPhase.Campfire:
        for i in valid:
            if entries[i].payload == ("campfire", True) and run.current_hp < run.max_hp:
                return i, "rest"
        for i in valid:
            if entries[i].payload == ("campfire", False):
                return i, "leave campfire"
        return valid[0], entries[valid[0]].description

    if phase == RunPhase.Event:
        return valid[0], entries[valid[0]].description

    return valid[0], entries[valid[0]].description


def run_episode(env, run_seed: int) -> dict:
    base = _unwrap(env)
    obs, info = env.reset(seed=run_seed)
    steps = 0
    total_reward = 0.0
    done = False
    while not done:
        action, _desc = _pick_greedy_action(base)
        obs, reward, terminated, truncated, info = env.step(action)
        total_reward += float(reward)
        steps += 1
        done = terminated or truncated
    return {
        "seed": run_seed,
        "steps": steps,
        "reward": total_reward,
        "completed": base.orchestrator.run.run_completed,
        "failed": base.orchestrator.run.run_failed,
        "hp": base.orchestrator.run.current_hp,
        "combats": base.orchestrator.run.completed_combat_count,
    }


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--episodes", type=int, default=50)
    parser.add_argument("--eval-seed-start", type=int, default=1000)
    args = parser.parse_args()

    env = CardFightRunEnv(seed=0, randomize_run_seed=False)
    env = ActionMasker(env, lambda e: e.action_masks())

    wins = 0
    results = []
    for i in range(args.episodes):
        seed = args.eval_seed_start + i
        r = run_episode(env, seed)
        results.append(r)
        if r["completed"]:
            wins += 1

    print(f"greedy baseline: {wins}/{args.episodes} runs completed ({100 * wins / args.episodes:.1f}%)")
    for r in results[:5]:
        print(
            f"  seed={r['seed']} steps={r['steps']} reward={r['reward']:.1f} "
            f"completed={r['completed']} failed={r['failed']} combats={r['combats']} hp={r['hp']}"
        )
    if args.episodes > 5:
        print("  ...")


if __name__ == "__main__":
    main()
