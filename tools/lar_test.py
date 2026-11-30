"""Less Annoying Raids adapter for the shared RimWorldDevTests launcher: every command passes through with this mod's config.

  python tools/lar_test.py status
  python tools/lar_test.py run lessannoyingraids-switches --seed 1
  python tools/lar_test.py close-session

The harness is found through RIMWORLD_DEV_TESTS_ROOT, then as a RimWorldDevTests folder next to the mod or next to a parent
of it (which covers a git worktree under .claude/worktrees), then in the Templates checkout.
"""
from pathlib import Path
import os
import runpy
import sys

ROOT = Path(__file__).resolve().parents[1]


def find_harness():
    if os.environ.get("RIMWORLD_DEV_TESTS_ROOT"):
        return Path(os.environ["RIMWORLD_DEV_TESTS_ROOT"])
    for parent in ROOT.parents:
        candidate = parent / "RimWorldDevTests"
        if (candidate / "rimtest.py").is_file():
            return candidate
    return Path("E:/Coding/Templates/tools/rimworld-dev-tests")


HARNESS = find_harness()
LAUNCHER = HARNESS / "rimtest.py"
CONFIG = ROOT / "DevTests" / "devtests.json"

if not LAUNCHER.is_file():
    sys.exit(f"shared harness not found: {LAUNCHER}; set RIMWORLD_DEV_TESTS_ROOT to its checkout")
sys.argv = [str(LAUNCHER), "--config", str(CONFIG)] + sys.argv[1:]
runpy.run_path(str(LAUNCHER), run_name="__main__")
