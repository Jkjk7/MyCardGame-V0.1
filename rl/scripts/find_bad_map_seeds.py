"""Find seeds where map generation fails and diagnose why."""

from __future__ import annotations

import random
import sys

sys.path.insert(0, ".")

from cardfight.data_loader import load_chapter
from cardfight.run import map_graph as mg


def diagnose_seed(chapter, seed: int) -> dict:
    reasons: dict[str, int] = {}
    for attempt in range(33):
        rng = random.Random(seed + attempt)
        mainline = mg._build_mainline_types(chapter, rng)
        if mainline is None:
            reasons["mainline_null"] = reasons.get("mainline_null", 0) + 1
            continue
        graph = mg.MapGraph()
        mainline_nodes: list[mg.MapNode] = []
        next_id = [0]
        for i, ntype in enumerate(mainline):
            node = mg.MapNode(id=next_id[0], layer=i, type=ntype, lane=0, is_on_mainline=True)
            next_id[0] += 1
            mainline_nodes.append(node)
            graph.nodes.append(node)
        graph.start_node_id = mainline_nodes[0].id
        graph.boss_node_id = mainline_nodes[-1].id
        for i in range(len(mainline_nodes) - 1):
            graph.add_edge(mainline_nodes[i], mainline_nodes[i + 1])
        fork_count = rng.randint(chapter.min_fork_count, chapter.max_fork_count)
        used_indices: set[int] = set()
        for _ in range(fork_count):
            for _attempt in range(20):
                index = rng.randint(1, len(mainline_nodes) - 3)
                if index in used_indices:
                    continue
                used_indices.add(index)
                fork_depth = rng.randint(1, 2)
                mg._apply_fork(graph, mainline_nodes, index, fork_depth, rng, next_id)
                break
        mg._assign_layers(graph)
        if not graph.validate():
            reasons["validate_fail"] = reasons.get("validate_fail", 0) + 1
            continue
        if mg._has_adjacent_same_reward(graph):
            reasons["adjacent_reward"] = reasons.get("adjacent_reward", 0) + 1
            continue
        start = graph.get_node(graph.start_node_id)
        if not start or start.type != mg.MapNodeType.Battle:
            reasons["bad_start"] = reasons.get("bad_start", 0) + 1
            continue
        return {"ok": True, "attempt": attempt}
    return {"ok": False, "reasons": reasons}


def main():
    chapter = load_chapter()
    hard_fails = []
    for seed in range(200000):
        d = diagnose_seed(chapter, seed)
        if not d.get("ok"):
            hard_fails.append((seed, d["reasons"]))
            if len(hard_fails) <= 5:
                print(f"seed={seed} reasons={d['reasons']}")

    print(f"hard_fail_count in 0..199999: {len(hard_fails)}")
    if hard_fails:
        print(f"first: {hard_fails[0]}")


if __name__ == "__main__":
    main()
