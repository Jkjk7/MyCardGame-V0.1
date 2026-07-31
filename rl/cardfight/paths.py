from pathlib import Path

RL_ROOT = Path(__file__).resolve().parents[1]
PROJECT_ROOT = RL_ROOT.parent
DATA_ROOT = RL_ROOT / "data"
if not DATA_ROOT.exists():
    DATA_ROOT = PROJECT_ROOT / "Assets" / "Resources"
