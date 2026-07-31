---
name: SB3 Full Run RL
overview: 在仓库根目录新建 `rl/` Python 子项目，复用 Unity 现有 JSON 配置，分阶段把爬塔 Run 层与战斗层移植为 headless 模拟器，再封装 Gymnasium 环境供 Stable-Baselines3 训练。这比重构 Unity C# 去掉 MonoBehaviour/协程/场景切换更容易落地。
todos:
  - id: setup-rl-folder
    content: 创建 rl/ 目录、requirements.txt（gymnasium, stable-baselines3, sb3-contrib, numpy），并 symlink Assets/Resources JSON 到 rl/data/
    status: completed
  - id: port-run-layer
    content: 移植 RunState/MapGenerator/MapGraph/节点处理器/奖励逻辑，实现 RunOrchestrator 状态机（无 UI）
    status: completed
  - id: port-battle-core
    content: 移植 Board/Unit/Card/CombatResolver/PlayerInputAPI 等价逻辑与敌人 AI，实现 headless BattleEngine
    status: completed
  - id: implement-gym-env
    content: 实现 CardFightRunEnv：分阶段 action/mask、obs 编码、reward shaping、reset/step 接口
    status: completed
  - id: sb3-train-eval
    content: 编写 train.py / eval.py，用 MaskablePPO 或 PPO 训练简易 baseline，对比随机策略 win rate
    status: completed
  - id: consistency-tests
    content: 添加 pytest：固定 seed 下地图生成、商店库存、战斗初始状态与 C# 行为对齐
    status: completed
isProject: false
---

# SB3 完整爬塔 Run 训练方案

## 结论：你的方向对，但建议调整实现方式


| 你的设想                       | 建议                                                    |
| -------------------------- | ----------------------------------------------------- |
| 新建独立文件夹                    | **是** — 建议 `[rl/](rl/)` 与 Unity 并列，不混在 `Assets/` 里    |
| 把爬塔+战斗从 C# 完整抄成 Python     | **部分对** — 应**分模块、分阶段**移植，而不是一次性 1:1 重写全部 ~100 个 C# 文件 |
| 写 observation / reward 再训练 | **是** — 在 Gymnasium `Env` 里实现，SB3 只消费标准接口             |


**为什么不优先改 C#？**  
`[RunManager.cs](Assets/Scripts/Run/Core/RunManager.cs)` 依赖 `SceneManager.LoadScene`；`[BattleManager](Assets/Scripts/Battle/BattleManager.cs)` 是 MonoBehaviour + 协程 + UI 同步。要做 headless 需大规模重构，且 SB3 仍需要 Python 侧的 Gym 包装。**对「完整 run + SB3 + 最快跑通」而言，Python 镜像 + 共享 JSON 是阻力最小的路径。**

```mermaid
flowchart TB
  subgraph unity [Unity 游戏 - 保持不变]
    JSON["Assets/Resources/*.json"]
    CSharp["C# Run + Battle"]
    UI["UI 层"]
    CSharp --> UI
    JSON --> CSharp
  end

  subgraph rl [rl/ Python 子项目 - 新建]
    Data["data_loader 读同一份 JSON"]
    RunSim["run_sim: MapGraph/节点处理器"]
    BattleSim["battle_sim: 战斗引擎"]
    GymEnv["gym_env: CardFightRunEnv"]
    SB3["stable-baselines3 训练脚本"]
    Data --> RunSim
    Data --> BattleSim
    RunSim --> GymEnv
    BattleSim --> GymEnv
    GymEnv --> SB3
  end

  JSON -.->|"符号链接或复制"| Data
```



---

## 推荐目录结构

```
CardFightTest/
├── Assets/                    # Unity 不动（或后续加一致性测试）
└── rl/
    ├── pyproject.toml         # gymnasium, stable-baselines3, numpy
    ├── requirements.txt
    ├── data/                  # 指向 ../Assets/Resources 的 symlink（Windows junction）
    ├── cardfight/
    │   ├── data_loader.py     # 加载 cards/chapter/events/relics/maps
    │   ├── run/               # RunState, MapGenerator, MapGraph, 节点逻辑
    │   ├── battle/            # Board, Unit, Card, 回合循环, 敌人 AI
    │   └── env/
    │       ├── run_env.py     # Gymnasium Env（完整 run）
    │       ├── obs.py         # 观察编码
    │       ├── rewards.py     # 奖励 shaping
    │       └── action_space.py# 分阶段动作 + mask
    ├── train.py               # SB3 PPO/DQN 入口
    └── eval.py                # 评估 win rate / 平均节点数
```

---

## 分阶段移植顺序（由易到难）

完整 run 涉及地图、战斗、奖励、商店、事件、营火；**按依赖顺序移植**，每完成一层就能跑通一部分 env。

### Phase 1 — Run 骨架（1–2 天，可先跑「只选路」）

直接对照这些**已是纯 C#、无 UI** 的文件移植：

- `[RunState.cs](Assets/Scripts/Run/Core/RunState.cs)` — HP/金币/deck/relics/seed
- `[MapGenerator.cs](Assets/Scripts/Run/Map/MapGenerator.cs)` + `[MapGraph.cs](Assets/Scripts/Run/Map/MapGraph.cs)`
- `[BattleEncounterRegistry.cs](Assets/Scripts/Run/Nodes/Battle/BattleEncounterRegistry.cs)` — 战斗节点 → encounter 配置
- 节点处理器（逻辑小、UI 可剥离）：
  - `[ShopNodeHandler.cs](Assets/Scripts/Run/Nodes/Shop/ShopNodeHandler.cs)` + `[ShopInventory.cs](Assets/Scripts/Run/Nodes/Shop/ShopInventory.cs)`
  - `[EventNodeHandler.cs](Assets/Scripts/Run/Nodes/Event/EventNodeHandler.cs)` + `[EventEffectFactory.cs](Assets/Scripts/Run/Nodes/Event/EventEffectFactory.cs)`
  - `[CampfireNodeHandler.cs](Assets/Scripts/Run/Nodes/Campfire/CampfireNodeHandler.cs)`
- 奖励：`[CardRewardPool.cs](Assets/Scripts/Run/Rewards/CardRewardPool.cs)`、`[GoldRewardCalculator.cs](Assets/Scripts/Run/Rewards/GoldRewardCalculator.cs)`

JSON 数据源（直接复用，保证数值一致）：

- `[Assets/Resources/Cards/cards.json](Assets/Resources/Cards/cards.json)`
- `[Assets/Resources/Run/Chapter1/chapter.json](Assets/Resources/Run/Chapter1/chapter.json)`
- `[Assets/Resources/Run/Chapter1/events.json](Assets/Resources/Run/Chapter1/events.json)`
- `[Assets/Resources/Run/Chapter1/relics.json](Assets/Resources/Run/Chapter1/relics.json)`
- `[Assets/Resources/Run/Chapter1/card_pool.json](Assets/Resources/Run/Chapter1/card_pool.json)`
- `[Assets/Resources/Battle/maps.json](Assets/Resources/Battle/maps.json)`

此阶段 env 可先用**占位战斗**（随机胜负或固定脚本 AI）验证「选路 → 非战斗节点 → 奖励选卡 → 通关/死亡」状态机。

### Phase 2 — 战斗引擎（主要工作量，3–7 天）

以 `[PlayerInputAPI.cs](Assets/Scripts/Battle/PlayerInputAPI.cs)` 为**动作 API 规格**，以 `[BattleManager](Assets/Scripts/Battle/BattleManager.cs)` 各 partial 为**回合流程规格**：

```
RunBattleLoop:
  for round in 1..30:
    player_phase: 重置 AP → 抽牌 → 等待 agent 动作直到 EndTurn
    enemy_phase: EnemySummonerAI + EnemyUnitAI
    check win/loss (bossHp / playerHp)
```

优先移植核心域对象（无 Unity 依赖）：

- `[Board.cs](Assets/Scripts/Battle/Board.cs)`、`[Unit.cs](Assets/Scripts/Battle/Unit.cs)`、`[Card.cs](Assets/Scripts/Battle/Card.cs)`
- `[CombatResolver.cs](Assets/Scripts/Battle/CombatResolver.cs)`、`[CardActions.cs](Assets/Scripts/Battle/CardActions.cs)`
- `[Graveyard.cs](Assets/Scripts/Battle/Graveyard.cs)`、`[DiscardPile.cs](Assets/Scripts/Battle/DiscardPile.cs)`
- `[EnemySummonerAI.cs](Assets/Scripts/Battle/AI/EnemySummonerAI.cs)`、`[EnemyUnitAI.cs](Assets/Scripts/Battle/AI/EnemyUnitAI.cs)`
- 效果系统：`[EffectFactory.cs](Assets/Scripts/Battle/Cards/EffectFactory.cs)` 及各类 `*Effect.cs`

**第一版可裁剪**：复杂被动/地形/多目标法术可以后补；先保证「随从放置、移动、攻击、结束回合、Boss 战」闭环。

### Phase 3 — Gymnasium 环境 + SB3（1–2 天）

实现 `CardFightRunEnv(gymnasium.Env)`，核心是**分阶段 MDP + action mask**（完整 run 不能用一个扁平 Discrete 硬塞所有动作）。

**Run 阶段（phase）枚举：**


| Phase        | Agent 决策                  | 参考 C#                      |
| ------------ | ------------------------- | -------------------------- |
| `MapSelect`  | 选一个可用节点 id                | `RunManager.SelectMapNode` |
| `Battle`     | 选手牌/放置/移动/攻击/法术目标/EndTurn | `PlayerInputAPI`           |
| `CardReward` | 选 1 张奖励卡或 skip            | `FinalizeBattleReward`     |
| `Shop`       | 买卡/买遗物/删卡/离开              | `ShopNodeHandler`          |
| `Event`      | 选一个 choice                | `EventNodeHandler`         |
| `Campfire`   | 休息/升级等                    | `CampfireNodeHandler`      |


**推荐动作设计（简易版）：**

- 使用 `gymnasium.spaces.Dict`：`{"phase": Discrete(6), "action": Discrete(N_max), "action_mask": MultiBinary(N_max)}`
- 或在 `step()` 内根据 `info["phase"]` 解析不同形状的 action（SB3 的 `MaskablePPO` 支持 action mask）
- Battle 子动作可先做**宏动作**：`(action_type, param1, param2)`，例如：
  - `0=EndTurn`
  - `1=PlayUnit(hand_idx, x, y)`
  - `2=MoveUnit(unit_idx, x, y)`
  - `3=Attack(unit_idx, target_col)`
  - `4=CastSpell(...)` — 法术可第二迭代再加

**观察（obs）建议（第一版固定长度向量，便于 MlpPolicy）：**

- Run 全局：`hp/max_hp, gold, deck_size, relic_one_hot, completed_combat_count`
- Map：`available_nodes` 的 multi-hot（图大小固定上限，如 40 节点）
- Battle（仅在 battle phase 有效，其他 phase 填 0）：
  - 棋盘：`H×W×channels`（己方/敌方单位 HP/ATK/是否已攻击/地形）
  - 手牌：固定 `max_hand` 槽 × card embedding id
  - 资源：`action_points, move_points, round, player_hp, boss_hp`
  - 合法动作 mask（可选，也可只在 info 里给）

**奖励（reward）建议（shaping，避免稀疏）：**

```python
# 稀疏终点
+100  run_completed
-100  run_failed

# 战斗
+10   battle_won
-5    battle_lost
+0.1 * (boss_hp_damage)   # 每回合对 boss 伤害
-0.2 * (player_hp_lost)   # 每回合掉血

# Run 进度
+1    每通过一个 combat 节点
-0.01 每 step（鼓励效率，可调）

# 非战斗节点（可选）
+0.5  商店买到有用卡 / 事件正面效果
```

**SB3 训练入口（Phase 3 完成后）：**

```python
from stable_baselines3 import PPO
from sb3_contrib import MaskablePPO  # 若用 action mask

env = CardFightRunEnv(seed=42)
model = MaskablePPO("MlpPolicy", env, verbose=1)
model.learn(total_timesteps=500_000)
```

简易 agent 先用 **PPO + MlpPolicy** 即可；战斗动作空间大时再考虑 **MaskablePPO** 或分层 policy（上层选路/下层战斗）。

---

## 与 Unity 的一致性策略

Python 镜像** inevitably 会漂移**。建议：

1. **JSON 为唯一数据源** — Python 只读 `[Assets/Resources/](Assets/Resources/)`，改数值只改一处
2. **关键路径对照测试** — 在 `rl/tests/` 写 pytest：相同 seed 下地图结构、商店库存、第一场战斗初始局面与 C# 一致
3. **不在 Unity 里再维护一套逻辑** — Unity 继续是「可玩前端」；`rl/` 是「可训练后端」
4. 若日后发现大量不一致，再考虑 C# headless DLL + Python.NET（**第二迭代**，不是 MVP）

---

## 不建议的做法

- **不要**先把全部 C# 机械翻译成 Python 再写 env — 会卡在战斗效果链上数周无训练结果
- **不要**第一版就接 Unity 实时通信做 RL — 搭建 socket/批处理 Unity 比 Python 镜像更慢
- **不要**在 `Assets/Scripts` 里混放 Python — 保持 `rl/` 独立，避免 Unity 导入干扰

---

## 预期工作量与里程碑


| 里程碑            | 可验证目标                                 |
| -------------- | ------------------------------------- |
| M1: Run + 占位战斗 | agent 能在地图上选路到 Boss，随机战斗决定胜负          |
| M2: 真实战斗       | 单局战斗可打赢固定敌人；obs/mask 正确               |
| M3: 完整 run env | 商店/事件/营火/选卡奖励全部可交互                    |
| M4: SB3 训练     | 500k steps 后 win rate 明显高于随机 baseline |


完整 run + 可玩战斗镜像，** realistic 估计 1–2 周**（取决于效果/被动系统完整度）；M1 可在 **2–3 天**内看到第一个可训练的 env。