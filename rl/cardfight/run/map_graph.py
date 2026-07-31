"""Map graph types and generation."""

from __future__ import annotations

import random
from dataclasses import dataclass, field
from enum import Enum, auto
from typing import Optional


class MapNodeType(Enum):
    Battle = auto()
    Campfire = auto()
    Shop = auto()
    Event = auto()
    Boss = auto()


REWARD_TYPES = [MapNodeType.Campfire, MapNodeType.Shop, MapNodeType.Event]


@dataclass
class MapNode:
    id: int
    layer: int = 0
    type: MapNodeType = MapNodeType.Battle
    lane: int = 0
    is_on_mainline: bool = True
    next_node_ids: list[int] = field(default_factory=list)
    prev_node_ids: list[int] = field(default_factory=list)
    is_cleared: bool = False
    is_available: bool = False
    is_locked: bool = False

    @property
    def is_reward_node(self) -> bool:
        return self.type in REWARD_TYPES

    @property
    def is_combat_node(self) -> bool:
        return self.type in (MapNodeType.Battle, MapNodeType.Boss)


@dataclass
class MapGraph:
    nodes: list[MapNode] = field(default_factory=list)
    start_node_id: int = -1
    boss_node_id: int = -1

    def get_node(self, node_id: int) -> Optional[MapNode]:
        for node in self.nodes:
            if node.id == node_id:
                return node
        return None

    def add_edge(self, src: MapNode, dst: MapNode) -> None:
        if dst.id not in src.next_node_ids:
            src.next_node_ids.append(dst.id)
        if src.id not in dst.prev_node_ids:
            dst.prev_node_ids.append(src.id)

    def initialize_navigation(self, current_node_id: int) -> None:
        for node in self.nodes:
            node.is_cleared = False
            node.is_available = False
            node.is_locked = False

        if current_node_id < 0:
            start = self.get_node(self.start_node_id)
            if start:
                start.is_available = True
            return

        current = self.get_node(current_node_id)
        if not current:
            return

        current.is_cleared = True
        current.is_available = False
        for next_id in current.next_node_ids:
            nxt = self.get_node(next_id)
            if nxt and not nxt.is_locked:
                nxt.is_available = True

    def complete_node(self, node_id: int) -> None:
        node = self.get_node(node_id)
        if not node:
            return

        node.is_cleared = True
        node.is_available = False

        for prev_id in node.prev_node_ids:
            parent = self.get_node(prev_id)
            if not parent or len(parent.next_node_ids) != 2:
                continue
            for sibling_id in parent.next_node_ids:
                if sibling_id != node_id:
                    self._lock_branch_from(sibling_id)

        self._unlock_successors(node)

    @staticmethod
    def _is_convergence(node: MapNode) -> bool:
        return len(node.prev_node_ids) > 1

    def _unlock_successors(self, node: MapNode) -> None:
        for next_id in node.next_node_ids:
            self._try_unlock_successor(self.get_node(next_id))

    def _try_unlock_successor(self, nxt: Optional[MapNode]) -> None:
        if not nxt:
            return
        if self._is_convergence(nxt):
            nxt.is_locked = False
        if nxt.is_locked:
            return
        if nxt.is_cleared:
            self._unlock_successors(nxt)
            return
        nxt.is_available = True

    def _lock_branch_from(self, node_id: int) -> None:
        node = self.get_node(node_id)
        if not node or node.is_cleared:
            return
        if self._is_convergence(node):
            return
        node.is_locked = True
        node.is_available = False
        for next_id in node.next_node_ids:
            self._lock_branch_from(next_id)

    def validate(self) -> bool:
        for node in self.nodes:
            if len(node.next_node_ids) > 2:
                return False
        start = self.get_node(self.start_node_id)
        boss = self.get_node(self.boss_node_id)
        if not start or not boss:
            return False
        return start.type == MapNodeType.Battle

    def count_battles(self) -> int:
        return sum(
            1 for n in self.nodes
            if n.is_combat_node and n.type != MapNodeType.Boss
        )

    def available_nodes(self) -> list[MapNode]:
        return [n for n in self.nodes if n.is_available and not n.is_locked]


def _pick_reward_type(rng: random.Random, exclude: Optional[MapNodeType] = None) -> MapNodeType:
    chosen = rng.choice(REWARD_TYPES)
    guard = 0
    while exclude is not None and chosen == exclude and guard < 8:
        chosen = rng.choice(REWARD_TYPES)
        guard += 1
    return chosen


def _build_mainline_types(config, rng: random.Random) -> Optional[list[MapNodeType]]:
    length = max(4, config.mainline_length)
    types: list[MapNodeType] = [MapNodeType.Battle]
    battle_count = 1
    reward_count = 0
    last_type = MapNodeType.Battle
    consecutive = 1

    for _ in range(1, length - 1):
        need_battle = battle_count < config.min_battles - 1
        need_reward = reward_count < config.min_reward_nodes
        at_battle_cap = battle_count >= config.max_battles - 1
        at_reward_cap = reward_count >= config.max_reward_nodes

        if need_battle and (not need_reward or rng.random() < 0.55):
            chosen = MapNodeType.Battle
        elif need_reward and not at_reward_cap:
            chosen = _pick_reward_type(rng)
        elif at_battle_cap:
            chosen = _pick_reward_type(rng)
        elif at_reward_cap:
            chosen = MapNodeType.Battle
        else:
            chosen = MapNodeType.Battle if rng.random() < 0.5 else _pick_reward_type(rng)

        if last_type == chosen:
            consecutive += 1
            if consecutive > config.max_consecutive_same_type:
                chosen = (
                    _pick_reward_type(rng, last_type)
                    if chosen == MapNodeType.Battle
                    else MapNodeType.Battle
                )
                consecutive = 1
        else:
            consecutive = 1

        if chosen == MapNodeType.Battle:
            battle_count += 1
        else:
            reward_count += 1
        types.append(chosen)
        last_type = chosen

    types.append(MapNodeType.Boss)
    if battle_count < config.min_battles - 1 or reward_count < config.min_reward_nodes:
        return None
    return types


def _has_adjacent_same_reward(graph: MapGraph) -> bool:
    for node in graph.nodes:
        if not node.is_reward_node:
            continue
        for next_id in node.next_node_ids:
            nxt = graph.get_node(next_id)
            if nxt and nxt.is_reward_node and nxt.type == node.type:
                return True
    return False


def _assign_layers(graph: MapGraph) -> None:
    start = graph.get_node(graph.start_node_id)
    if not start:
        return
    queue = [start]
    visited = {start.id}
    start.layer = 0
    while queue:
        node = queue.pop(0)
        for next_id in node.next_node_ids:
            nxt = graph.get_node(next_id)
            if not nxt or nxt.id in visited:
                continue
            nxt.layer = node.layer + 1
            visited.add(nxt.id)
            queue.append(nxt)


def _apply_fork(
    graph: MapGraph,
    mainline_nodes: list[MapNode],
    merge_index: int,
    fork_depth: int,
    rng: random.Random,
    next_id: list[int],
) -> None:
    if merge_index < 0 or merge_index >= len(mainline_nodes) - 1:
        return

    prev = mainline_nodes[merge_index]
    merge = mainline_nodes[merge_index + 1]
    prev.next_node_ids.remove(merge.id)
    merge.prev_node_ids.remove(prev.id)

    merge_exclude = merge.type if merge.is_reward_node else None

    def pick(*excludes):
        chosen = rng.choice(REWARD_TYPES)
        guard = 0
        while any(chosen == e for e in excludes if e is not None) and guard < 12:
            chosen = rng.choice(REWARD_TYPES)
            guard += 1
        return chosen

    type_a = pick(merge_exclude)
    type_b = pick(type_a, merge_exclude)

    def create_node(ntype: MapNodeType, lane: int) -> MapNode:
        node = MapNode(id=next_id[0], type=ntype, lane=lane, is_on_mainline=False)
        next_id[0] += 1
        return node

    fork_a = create_node(type_a, 0)
    fork_b = create_node(type_b, 1)
    graph.nodes.extend([fork_a, fork_b])
    graph.add_edge(prev, fork_a)
    graph.add_edge(prev, fork_b)

    if fork_depth <= 1:
        graph.add_edge(fork_a, merge)
        graph.add_edge(fork_b, merge)
        return

    fork_a2 = create_node(pick(type_a), 0)
    fork_b2 = create_node(pick(type_b), 1)
    graph.nodes.extend([fork_a2, fork_b2])
    graph.add_edge(fork_a, fork_a2)
    graph.add_edge(fork_b, fork_b2)
    graph.add_edge(fork_a2, merge)
    graph.add_edge(fork_b2, merge)


def _try_generate(config, rng: random.Random) -> Optional[MapGraph]:
    mainline_types = _build_mainline_types(config, rng)
    if not mainline_types:
        return None

    graph = MapGraph()
    mainline_nodes: list[MapNode] = []
    next_id = [0]

    for i, ntype in enumerate(mainline_types):
        node = MapNode(id=next_id[0], layer=i, type=ntype, lane=0, is_on_mainline=True)
        next_id[0] += 1
        mainline_nodes.append(node)
        graph.nodes.append(node)

    graph.start_node_id = mainline_nodes[0].id
    graph.boss_node_id = mainline_nodes[-1].id

    for i in range(len(mainline_nodes) - 1):
        graph.add_edge(mainline_nodes[i], mainline_nodes[i + 1])

    fork_count = rng.randint(config.min_fork_count, config.max_fork_count)
    used_indices: set[int] = set()
    for _ in range(fork_count):
        for _attempt in range(20):
            index = rng.randint(1, len(mainline_nodes) - 3)
            if index in used_indices:
                continue
            used_indices.add(index)
            fork_depth = rng.randint(1, 2)
            _apply_fork(graph, mainline_nodes, index, fork_depth, rng, next_id)
            break

    _assign_layers(graph)
    if not graph.validate():
        return None
    if _has_adjacent_same_reward(graph):
        return None
    start = graph.get_node(graph.start_node_id)
    if not start or start.type != MapNodeType.Battle:
        return None
    return graph


def generate_map(config, seed: int) -> MapGraph:
    """Generate a valid map for the given run seed.

    Uses seed + attempt for RNG so each retry gets a distinct layout (same as C# intent).
    The old 32-attempt + duplicate seed retry could still return None (e.g. seed 160885
    succeeds only at attempt 33).
    """
    max_attempts = 256
    for attempt in range(max_attempts):
        graph = _try_generate(config, random.Random(seed + attempt))
        if graph:
            return graph
    raise RuntimeError(
        f"Map generation failed after {max_attempts} attempts for seed {seed}. "
        "Check chapter constraints or fork validation rules."
    )
