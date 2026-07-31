"""Evaluate random vs trained agent on fixed run seeds."""

from __future__ import annotations

import argparse
import random
from dataclasses import dataclass

import numpy as np
from sb3_contrib import MaskablePPO
from sb3_contrib.common.wrappers import ActionMasker

from cardfight.env.run_env import CardFightRunEnv


def _unwrap_env(env: CardFightRunEnv) -> CardFightRunEnv:
    while hasattr(env, "env"):
        env = env.env
    return env


def eval_seed_list(start: int, count: int) -> list[int]:
    return [start + i for i in range(count)]


def parse_seed_list(start: int, episodes: int, seeds_arg: str | None) -> list[int]:
    if seeds_arg:
        return [int(s.strip()) for s in seeds_arg.split(",") if s.strip()]
    return eval_seed_list(start, episodes)


@dataclass
class EpisodeResult:
    completed: bool
    failed: bool
    combats: int
    max_layer: int
    final_hp: int
    steps: int


def run_episode(env: CardFightRunEnv, model: MaskablePPO | None, run_seed: int) -> EpisodeResult:
    base = _unwrap_env(env)
    obs, info = env.reset(seed=run_seed)
    assert info.get("run_seed") == run_seed
    steps = 0
    max_layer = 0
    done = False
    while not done:
        if model is None:
            mask = env.action_masks()
            valid = np.flatnonzero(mask)
            action = int(random.choice(valid)) if len(valid) else 0
        else:
            action, _ = model.predict(obs, action_masks=env.action_masks(), deterministic=True)
        obs, _, terminated, truncated, _ = env.step(int(action))
        steps += 1
        run = base.orchestrator.run
        for node in run.map.nodes:
            if node.is_cleared:
                max_layer = max(max_layer, node.layer)
        done = terminated or truncated
    run = base.orchestrator.run
    return EpisodeResult(
        completed=run.run_completed,
        failed=run.run_failed,
        combats=run.completed_combat_count,
        max_layer=max_layer,
        final_hp=run.current_hp,
        steps=steps,
    )


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--episodes", type=int, default=20)
    parser.add_argument("--eval-seed-start", type=int, default=1000)
    parser.add_argument("--seeds", type=str, default=None)
    parser.add_argument("--seed", type=int, default=0)
    parser.add_argument("--model-path", type=str, default=None)
    args = parser.parse_args()

    run_seeds = parse_seed_list(args.eval_seed_start, args.episodes, args.seeds)

    env = CardFightRunEnv(seed=args.seed, randomize_run_seed=False)
    env = ActionMasker(env, lambda e: e.action_masks())

    model = None
    if args.model_path:
        model = MaskablePPO.load(args.model_path, env=env)

    results: list[EpisodeResult] = []
    for run_seed in run_seeds:
        results.append(run_episode(env, model, run_seed=run_seed))

    wins = sum(1 for r in results if r.completed)
    label = "trained" if model else "random"
    n = len(results)
    avg_combats = sum(r.combats for r in results) / n
    avg_layer = sum(r.max_layer for r in results) / n
    avg_steps = sum(r.steps for r in results) / n

    print(f"{label} agent: {wins}/{n} runs completed ({100 * wins / n:.1f}%)")
    print(f"  avg combats cleared: {avg_combats:.2f}")
    print(f"  avg max map layer:   {avg_layer:.2f}")
    print(f"  avg episode steps:   {avg_steps:.1f}")
    print(f"eval seeds: {run_seeds[:5]}{'...' if n > 5 else ''} ({n} total)")


if __name__ == "__main__":
    main()
