import time
import numpy as np
from cardfight.env.run_env import CardFightRunEnv

env = CardFightRunEnv(seed=42, randomize_run_seed=True)
obs, info = env.reset()
t0 = time.perf_counter()
steps = 0
episodes = 0
while steps < 512:
    mask = env.action_masks()
    valid = np.flatnonzero(mask)
    action = int(np.random.choice(valid)) if len(valid) else 0
    obs, r, term, trunc, info = env.step(action)
    steps += 1
    if term or trunc:
        episodes += 1
        obs, info = env.reset()
elapsed = time.perf_counter() - t0
print(f"512 steps: {elapsed:.1f}s ({steps / elapsed:.0f} steps/s), episodes={episodes}")
print(f"last phase={info.get('phase')}, completed={info.get('run_completed')}, failed={info.get('run_failed')}")
