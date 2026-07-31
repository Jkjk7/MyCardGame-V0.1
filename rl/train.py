"""Train a MaskablePPO agent on CardFightRunEnv."""

from __future__ import annotations

# Avoid PyTorch / OpenMP deadlocks on Windows (must be set before importing torch).
import os

os.environ.setdefault("OMP_NUM_THREADS", "1")
os.environ.setdefault("MKL_NUM_THREADS", "1")
os.environ.setdefault("KMP_DUPLICATE_LIB_OK", "TRUE")

import argparse
import time

import torch

torch.set_num_threads(1)
torch.set_num_interop_threads(1)

from sb3_contrib import MaskablePPO
from sb3_contrib.common.wrappers import ActionMasker
from stable_baselines3.common.callbacks import BaseCallback
from stable_baselines3.common.vec_env import DummyVecEnv, VecMonitor

from cardfight.env.run_env import CardFightRunEnv


def mask_fn(env: CardFightRunEnv):
    return env.unwrapped.action_masks()


class RolloutProgressCallback(BaseCallback):
    """Print rollout progress so training does not look stuck."""

    def __init__(self, log_every: int = 128):
        super().__init__()
        self.log_every = log_every
        self._rollout_t0 = 0.0
        self._train_t0 = 0.0
        self._rollout_local_step = 0

    def _on_rollout_start(self) -> None:
        if self._train_t0 > 0:
            print(
                f"Policy update finished ({time.perf_counter() - self._train_t0:.1f}s)",
                flush=True,
            )
            self._train_t0 = 0.0
        self._rollout_t0 = time.perf_counter()
        self._rollout_local_step = 0
        total = self.model.num_timesteps if self.model else 0
        print(f"Collecting rollout... (total timesteps={total})", flush=True)

    def _on_step(self) -> bool:
        self._rollout_local_step += 1
        if self._rollout_local_step % self.log_every == 0:
            elapsed = time.perf_counter() - self._rollout_t0
            total = self.model.num_timesteps if self.model else 0
            print(
                f"  rollout step {self._rollout_local_step}, total={total} ({elapsed:.1f}s)",
                flush=True,
            )
        return True

    def _on_rollout_end(self) -> None:
        elapsed = time.perf_counter() - self._rollout_t0
        total = self.model.num_timesteps if self.model else 0
        print(
            f"Rollout done ({self._rollout_local_step} steps, total={total}, {elapsed:.1f}s). "
            "Updating policy...",
            flush=True,
        )
        self._train_t0 = time.perf_counter()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--seed",
        type=int,
        default=42,
        help="RNG seed for SB3 (network init, action sampling). Run seeds are randomized each episode.",
    )
    parser.add_argument("--timesteps", type=int, default=50_000)
    parser.add_argument("--n-steps", type=int, default=256, help="Steps per rollout before each policy update")
    parser.add_argument("--max-episode-steps", type=int, default=800, help="Force reset after this many env steps")
    parser.add_argument("--save-path", type=str, default="models/cardfight_ppo")
    parser.add_argument(
        "--load-path",
        type=str,
        default=None,
        help="Continue training from a saved model (e.g. models/cardfight_ppo)",
    )
    parser.add_argument("--progress-bar", action="store_true", help="Enable tqdm bar (can hang on some Windows terminals)")
    parser.add_argument("--monitor-log", action="store_true", help="Write monitor.csv (off by default to avoid file locks)")
    args = parser.parse_args()

    monitor_path = None
    if args.monitor_log:
        os.makedirs("logs", exist_ok=True)
        monitor_path = os.path.join("logs", f"monitor_{int(time.time())}.csv")
        print(f"Monitor log: {monitor_path}", flush=True)

    def make_env():
        env = CardFightRunEnv(
            seed=args.seed,
            randomize_run_seed=True,
            max_episode_steps=args.max_episode_steps,
        )
        return ActionMasker(env, mask_fn)

    print("Building env and model...", flush=True)
    env = DummyVecEnv([make_env])
    env = VecMonitor(env, filename=monitor_path)

    if args.load_path:
        print(f"Loading model from {args.load_path}...", flush=True)
        model = MaskablePPO.load(args.load_path, env=env)
    else:
        model = MaskablePPO(
            "MlpPolicy",
            env,
            verbose=1,
            seed=args.seed,
            n_steps=args.n_steps,
            batch_size=32,
            n_epochs=3,
            ent_coef=0.02,
            vf_coef=0.5,
            max_grad_norm=0.5,
            learning_rate=3e-4,
        )

    print(f"Training for {args.timesteps} timesteps (first log after {args.n_steps} env steps)...", flush=True)
    model.learn(
        total_timesteps=args.timesteps,
        callback=RolloutProgressCallback(log_every=max(64, args.n_steps // 4)),
        progress_bar=args.progress_bar,
        reset_num_timesteps=not bool(args.load_path),
    )
    model.save(args.save_path)
    print(f"Model saved to {args.save_path}")


if __name__ == "__main__":
    main()
