"""Trace agent decisions step-by-step on a fixed run seed."""

from __future__ import annotations

import argparse
import sys

sys.path.insert(0, ".")

import numpy as np
from sb3_contrib import MaskablePPO
from sb3_contrib.common.wrappers import ActionMasker

from cardfight.env.action_space import build_action_mask
from cardfight.env.run_env import CardFightRunEnv
from scripts.greedy_baseline import _pick_greedy_action, _unwrap


def _describe_action(base, action_idx: int) -> str:
    _mask, entries = build_action_mask(base.orchestrator, base.battle_engine)
    if 0 <= action_idx < len(entries):
        return entries[action_idx].description or str(entries[action_idx].payload)
    return f"action#{action_idx}"


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--seed", type=int, default=1000, help="Run seed (map layout)")
    parser.add_argument("--max-steps", type=int, default=120)
    parser.add_argument("--model-path", type=str, default=None)
    parser.add_argument("--greedy", action="store_true", help="Use greedy baseline instead of model")
    args = parser.parse_args()

    env = CardFightRunEnv(seed=0, randomize_run_seed=False, max_episode_steps=800)
    env = ActionMasker(env, lambda e: e.action_masks())
    base = _unwrap(env)

    model = None
    if args.model_path and not args.greedy:
        model = MaskablePPO.load(args.model_path, env=env)

    obs, info = env.reset(seed=args.seed)
    print(f"=== trace run_seed={args.seed} agent={'greedy' if args.greedy or not model else args.model_path} ===")
    print(f"start hp={base.orchestrator.run.current_hp} gold={base.orchestrator.run.gold} deck={len(base.orchestrator.run.deck_ids)}")

    for step in range(1, args.max_steps + 1):
        phase = base.orchestrator.ctx.phase.name
        if model is None or args.greedy:
            action, desc = _pick_greedy_action(base)
        else:
            action, _ = model.predict(obs, action_masks=env.action_masks(), deterministic=True)
            action = int(action)
            desc = _describe_action(base, action)

        run = base.orchestrator.run
        battle = base.battle_engine.state
        extra = ""
        if battle and phase == "Battle":
            extra = f" round={battle.current_round} ap={battle.action_points} boss_hp={battle.boss_hp} hand={len(battle.hand)}"

        print(
            f"{step:3d} | {phase:10s} | hp={run.current_hp:3d} gold={run.gold:3d} "
            f"combats={run.completed_combat_count} | {desc}{extra}"
        )

        obs, reward, terminated, truncated, info = env.step(action)
        if terminated or truncated:
            print(
                f"--- end steps={step} reward={reward:.2f} completed={run.run_completed} "
                f"failed={run.run_failed} truncated={truncated} ---"
            )
            break
    else:
        print(f"--- stopped at max-steps={args.max_steps} ---")


if __name__ == "__main__":
    main()
