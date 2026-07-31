"""Check if any seed fails map generation for attempts 0..max_attempt-1."""

from __future__ import annotations

import random
import sys

sys.path.insert(0, ".")

from cardfight.data_loader import load_chapter
from cardfight.run.map_graph import _try_generate


def main():
    chapter = load_chapter()
    max_attempt = 256
    hard = []
    for seed in range(200000):
        ok = False
        for attempt in range(max_attempt):
            if _try_generate(chapter, random.Random(seed + attempt)):
                ok = True
                break
        if not ok:
            hard.append(seed)
    print(f"failed all {max_attempt} attempts: {len(hard)}")
    print(f"examples: {hard[:10]}")


if __name__ == "__main__":
    main()
