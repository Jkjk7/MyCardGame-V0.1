import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

print("importing sb3...", flush=True)
t0 = time.perf_counter()
from sb3_contrib import MaskablePPO
from sb3_contrib.common.wrappers import ActionMasker

print(f"import done {time.perf_counter()-t0:.1f}s", flush=True)

from cardfight.env.run_env import CardFightRunEnv

print("creating env...", flush=True)
env = CardFightRunEnv(seed=42, randomize_run_seed=True)
env = ActionMasker(env, lambda e: e.action_masks())

print("creating model...", flush=True)
t1 = time.perf_counter()
model = MaskablePPO("MlpPolicy", env, verbose=1, seed=42, n_steps=512, batch_size=64)
print(f"model created {time.perf_counter()-t1:.1f}s", flush=True)

print("learning 512 steps...", flush=True)
t2 = time.perf_counter()
model.learn(total_timesteps=512)
print(f"learn done {time.perf_counter()-t2:.1f}s", flush=True)
