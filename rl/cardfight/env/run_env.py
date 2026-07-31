"""Gymnasium environment for full roguelike run."""

from __future__ import annotations

from typing import Any, Optional

import gymnasium as gym
import numpy as np
from gymnasium import spaces

from cardfight.battle.card_registry import get_all_cards
from cardfight.battle.engine import BattleActionType, BattleEngine
from cardfight.env.action_space import MAX_ACTIONS, build_action_mask, decode_action
from cardfight.env import obs as obs_module
from cardfight.env import rewards as reward_module
from cardfight.run.map_graph import MapNodeType
from cardfight.run.orchestrator import BattleResult, RunOrchestrator, RunPhase


class CardFightRunEnv(gym.Env):
    metadata = {"render_modes": []}

    def __init__(
        self,
        seed: int = 42,
        class_id: str = "ranger",
        *,
        randomize_run_seed: bool = False,
        max_episode_steps: int = 800,
    ):
        super().__init__()
        self._seed = seed
        self._class_id = class_id
        self._randomize_run_seed = randomize_run_seed
        self._max_episode_steps = max_episode_steps
        self._episode_steps = 0
        self.orchestrator = RunOrchestrator(seed=seed)
        self.battle_engine = BattleEngine()
        self._card_id_to_idx = {cid: i + 1 for i, cid in enumerate(sorted(get_all_cards()))}
        self._action_entries = []
        self._last_mask = np.zeros(MAX_ACTIONS, dtype=np.float32)

        self.observation_space = spaces.Box(
            low=0.0, high=1.0, shape=(obs_module.OBS_DIM,), dtype=np.float32
        )
        self.action_space = spaces.Discrete(MAX_ACTIONS)

    def reset(self, *, seed: Optional[int] = None, options: Optional[dict] = None):
        super().reset(seed=seed)
        if seed is not None:
            run_seed = seed
        elif self._randomize_run_seed:
            run_seed = int(self.np_random.integers(0, 2**31 - 1))
        else:
            run_seed = self._seed
        self._seed = run_seed
        self._episode_steps = 0
        self.orchestrator.reset(seed=run_seed, class_id=self._class_id)
        self.battle_engine.state = None
        obs = self._get_obs()
        info = self._build_info()
        info["run_seed"] = run_seed
        return obs, info

    def step(self, action: int):
        reward = reward_module.step_penalty()
        terminated = False
        truncated = False

        payload = decode_action(action, self._action_entries)
        if payload is None:
            mask = self._last_mask
            valid = [i for i, v in enumerate(mask) if v > 0]
            if valid:
                payload = decode_action(valid[0], self._action_entries)
        if payload is None:
            obs = self._get_obs()
            return obs, reward, terminated, truncated, self._build_info()

        if payload[0] == "noop":
            reward += self._handle_noop()
        else:
            reward += self._apply_payload(payload)

        run = self.orchestrator.run
        ctx = self.orchestrator.ctx

        if run.run_completed or run.run_failed:
            terminated = True
            reward += reward_module.compute_terminal_reward(run)

        self._episode_steps += 1
        if self._episode_steps >= self._max_episode_steps and not terminated:
            truncated = True
            reward += reward_module.run_failed_reward() * 0.1

        obs = self._get_obs()
        info = self._build_info()
        info["episode_steps"] = self._episode_steps
        return obs, reward, terminated, truncated, info

    def _handle_noop(self) -> float:
        """Fallback when no valid action exists — avoid zero-progress loops."""
        ctx = self.orchestrator.ctx
        if ctx.phase == RunPhase.Battle:
            s = self.battle_engine.state
            if s and s.player_turn_active and not s.battle_ended:
                return self._apply_payload(("battle", (BattleActionType.EndTurn,)))
        if ctx.phase in (RunPhase.Shop, RunPhase.Campfire):
            self.orchestrator._complete_current_node()
        elif ctx.phase == RunPhase.CardReward:
            self.orchestrator.finalize_battle_reward("", skipped=True)
        return 0.0

    def action_masks(self) -> np.ndarray:
        return self._last_mask.astype(bool)

    def _get_obs(self) -> np.ndarray:
        mask, entries = build_action_mask(self.orchestrator, self.battle_engine)
        self._last_mask = mask
        self._action_entries = entries
        return obs_module.encode_obs(
            self.orchestrator.run,
            self.orchestrator.ctx,
            self.battle_engine.state,
            self._card_id_to_idx,
        )

    def _build_info(self) -> dict[str, Any]:
        ctx = self.orchestrator.ctx
        return {
            "phase": ctx.phase.name,
            "action_mask": self._last_mask.copy(),
            "available_actions": len(self._action_entries),
            "run_completed": self.orchestrator.run.run_completed,
            "run_failed": self.orchestrator.run.run_failed,
        }

    def _resolve_battle_outcome(self, reward: float) -> float:
        """Apply battle-end rewards and orchestrator transitions."""
        orch = self.orchestrator
        ctx = orch.ctx
        s = self.battle_engine.state
        if not s or not s.battle_ended:
            return reward

        won, remaining_hp, gold = self.battle_engine.get_battle_outcome()
        orch.run.sync_hp_from_battle(remaining_hp)
        reward += reward_module.survival_reward(remaining_hp, orch.run.max_hp)

        if won:
            reward += reward_module.battle_win_reward()
            reward += reward_module.combat_node_reward()
            if ctx.pending_battle and ctx.pending_battle.is_boss:
                orch.on_battle_finished(
                    BattleResult(
                        won=True,
                        remaining_hp=remaining_hp,
                        gold_earned=gold,
                        is_boss_victory=True,
                    )
                )
            else:
                orch.stage_battle_reward(gold, orch.run.seed + s.current_round)
        else:
            reward += reward_module.battle_loss_reward()
            orch.on_battle_finished(BattleResult(won=False, remaining_hp=remaining_hp))
        return reward

    def _apply_payload(self, payload: tuple) -> float:
        kind = payload[0]
        reward = 0.0
        orch = self.orchestrator
        ctx = orch.ctx

        if kind == "map":
            node_id = payload[1]
            node = orch.run.map.get_node(node_id)
            if node:
                reward += reward_module.map_node_reward(node.type)
            orch.select_map_node(node_id)
            if ctx.phase == RunPhase.Battle and ctx.pending_battle:
                setup = ctx.pending_battle
                self.battle_engine.start_battle(
                    deck_ids=list(orch.run.deck_ids),
                    player_hp=orch.run.current_hp,
                    player_max_hp=orch.run.max_hp,
                    setup=setup,
                    seed=orch.run.seed + node_id,
                    relic_ids=list(orch.run.relic_ids),
                )

        elif kind == "battle":
            battle_action = payload[1]
            if battle_action[0] == BattleActionType.EndTurn:
                reward += self.battle_engine.step_player_action(battle_action)
                self.battle_engine.run_until_player_turn()
            else:
                reward += self.battle_engine.step_player_action(battle_action)
            reward = self._resolve_battle_outcome(reward)

        elif kind == "reward":
            idx = payload[1]
            if idx < 0:
                orch.finalize_battle_reward("", skipped=True)
            else:
                orch.finalize_battle_reward(payload[2], skipped=False)
                reward += reward_module.card_pick_reward()

        elif kind == "shop":
            before_gold = orch.run.gold
            before_deck = len(orch.run.deck_ids)
            orch.shop_action(payload[1])
            if orch.run.gold < before_gold or len(orch.run.deck_ids) > before_deck:
                reward += reward_module.shop_purchase_reward()

        elif kind == "shop_remove":
            orch.shop_action(5)
            unique = orch._unique_deck_cards()
            if payload[1] < len(unique):
                orch.shop_action(payload[1])

        elif kind == "event":
            orch.event_action(payload[1])

        elif kind == "campfire":
            orch.campfire_action(payload[1])

        return reward
