"""Isaac Sim smoke test: load a stock 6-axis arm from NVIDIA's sample assets,
sweep every joint, print joint readback. No Onshape/USD export needed.

Run on the Isaac Sim machine:
  Linux:   ./python.sh isaac_smoke_test.py            (add --headless for no GUI)
  Windows: python.bat isaac_smoke_test.py
PASS = "SMOKE TEST PASS" printed at the end.
"""
import argparse
import math
import sys

parser = argparse.ArgumentParser()
parser.add_argument("--headless", action="store_true")
parser.add_argument("--steps", type=int, default=600)
args = parser.parse_args()

try:  # Isaac Sim 4.5 / 5.x
    from isaacsim import SimulationApp
except ImportError:  # 4.0 / 2023.1
    from omni.isaac.kit import SimulationApp

app = SimulationApp({"headless": args.headless})

import numpy as np

try:
    from isaacsim.core.api import World
    from isaacsim.core.prims import SingleArticulation as Articulation
    from isaacsim.core.utils.stage import add_reference_to_stage
    from isaacsim.storage.native import get_assets_root_path
    from isaacsim.core.utils.types import ArticulationAction
except ImportError:
    from omni.isaac.core import World
    from omni.isaac.core.articulations import Articulation
    from omni.isaac.core.utils.stage import add_reference_to_stage
    from omni.isaac.core.utils.nucleus import get_assets_root_path
    from omni.isaac.core.utils.types import ArticulationAction

root = get_assets_root_path()
if root is None:
    print("SMOKE TEST FAIL: can't reach the Isaac sample assets (Nucleus/S3). Check the network or asset settings.")
    app.close()
    sys.exit(1)
print(f"[smoke] assets root: {root}")

# The industrial arm is closest to a 6-Axis Robotic Arm Ride; Franka is the fallback
CANDIDATES = [
    "/Isaac/Robots/UniversalRobots/ur10/ur10.usd",
    "/Isaac/Robots/UR10/ur10.usd",
    "/Isaac/Robots/Franka/franka.usd",
    "/Isaac/Robots/FrankaRobotics/FrankaPanda/franka.usd",
]

world = World(stage_units_in_meters=1.0)
world.scene.add_default_ground_plane()

import omni.usd
stage = omni.usd.get_context().get_stage()
loaded = None
for rel in CANDIDATES:
    add_reference_to_stage(usd_path=root + rel, prim_path="/World/Arm")
    prim = stage.GetPrimAtPath("/World/Arm")
    if prim.IsValid() and len(prim.GetChildren()) > 0:
        loaded = rel
        break
    stage.RemovePrim("/World/Arm")
if loaded is None:
    print("SMOKE TEST FAIL: none of the sample robot USDs loaded.")
    app.close()
    sys.exit(1)
print(f"[smoke] loaded {loaded}")

arm = world.scene.add(Articulation(prim_path="/World/Arm", name="arm"))
world.reset()

n = arm.num_dof
print(f"[smoke] DOF={n} joints={arm.dof_names}")

max_err = 0.0
for i in range(args.steps):
    t = i / 60.0
    target = np.array([0.6 * math.sin(t + k) for k in range(n)])
    arm.apply_action(ArticulationAction(joint_positions=target))
    world.step(render=not args.headless)
    if i % 120 == 0:
        q = arm.get_joint_positions()
        print(f"[smoke] step {i:4d} q={np.round(q, 3)}")
    if i > 300:
        max_err = max(max_err, float(np.max(np.abs(arm.get_joint_positions() - target))))

print(f"[smoke] max tracking error after settle: {max_err:.3f} rad")
ok = n > 0 and np.all(np.isfinite(arm.get_joint_positions()))
print("SMOKE TEST PASS" if ok else "SMOKE TEST FAIL: bad joint state")

if not args.headless:
    print("[smoke] GUI left open. Close the window to exit.")
    while app.is_running():
        world.step(render=True)
app.close()
