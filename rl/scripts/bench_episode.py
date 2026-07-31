import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

import time
import numpy as np
from cardfight.env.run_env import CardFightRunEnv

env = CardFightRunEnv(seed=42, randomize_run_seed=True)
obs, info = env.reset()
steps = 0
t0 = time.perf_counter()
while True:
    mask = env.action_masks()
    valid = np.flatnonzero(mask)
    action = int(np.random.choice(valid)) if len(valid) else 0
    obs, r, term, trunc, info = env.step(action)
    steps += 1
    if term or trunc:
        break
    if steps > 100_000:
        print("HIT STEP LIMIT - possible infinite loop")
        print("phase", info.get("phase"), "actions", info.get("available_actions"))
        break
elapsed = time.perf_counter() - t0
print(f"episode steps={steps}, time={elapsed:.2f}s, completed={info.get('run_completed')}, failed={info.get('run_failed')}")
