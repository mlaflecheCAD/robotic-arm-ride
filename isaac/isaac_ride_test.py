"""Robotic Arm Ride in Isaac Sim: import the URDF to a USD articulation, set position drives from the spec,
then run gravity hold, joint-limit sweep and the ride program (same as the MuJoCo check).

  ./python.sh /robotic_arm_ride/isaac_ride_test.py --headless          (Isaac Sim 4.5 / 5.x container)
Outputs next to the URDF: robotic_arm_ride.usd, isaac_report.json.  PASS line printed at the end.
"""
import argparse, json, math, os, sys, pathlib
parser = argparse.ArgumentParser()
parser.add_argument("--headless", action="store_true")
parser.add_argument("--urdf", default=str(pathlib.Path(__file__).parent / "robotic_arm_ride_urdf" / "robotic_arm_ride.urdf"))
parser.add_argument("--no-ride", action="store_true")
args = parser.parse_args()

try:
    from isaacsim import SimulationApp
except ImportError:
    from omni.isaac.kit import SimulationApp
app = SimulationApp({"headless": args.headless})

import numpy as np
import omni.kit.commands, omni.usd
from pxr import Usd, UsdPhysics, PhysxSchema, Gf

URDF = pathlib.Path(args.urdf).resolve()
OUT = URDF.parent
meta = json.loads((OUT / "joint_meta.json").read_text())
JN = [f"J{k}" for k in range(1, 7)]
pose = np.array([meta[j]["pose_deg"] for j in JN]); vmax = np.array([meta[j]["speed_dps"] for j in JN])
tmax = np.array([meta[j]["torque_Nm"] for j in JN])

# ---------------------------------------------------------------- import URDF
try:
    from isaacsim.core.utils.extensions import enable_extension
except ImportError:
    from omni.isaac.core.utils.extensions import enable_extension
for ext in ("isaacsim.asset.importer.urdf", "omni.importer.urdf"):
    try:
        enable_extension(ext); break
    except Exception:
        pass
app.update()
try:
    from isaacsim.asset.importer.urdf import _urdf
except ImportError:
    from omni.importer.urdf import _urdf
_, cfg = omni.kit.commands.execute("URDFCreateImportConfig")
for name, val in (("merge_fixed_joints", False), ("fix_base", True), ("import_inertia_tensor", True), ("distance_scale", 1.0),
                  ("make_default_prim", True), ("create_physics_scene", True), ("self_collision", False),
                  ("convex_decomp", False), ("collision_from_visuals", False),
                  ("default_drive_type", _urdf.UrdfJointTargetType.JOINT_DRIVE_POSITION)):
    try:
        setattr(cfg, name, val)
    except Exception:
        try:
            getattr(cfg, "set_" + name)(val)
        except Exception as e:
            print(f"[rc] import option {name} not set: {e}")
usd_path = str(OUT / "robotic_arm_ride.usd")
ok, root = omni.kit.commands.execute("URDFParseAndImportFile", urdf_path=str(URDF), import_config=cfg, dest_path=usd_path,
                                     get_articulation_root=True)
print(f"[rc] URDF import ok={ok} root={root} usd={usd_path}")
if not ok or not os.path.exists(usd_path):
    print("ROBOTIC ARM RIDE ISAAC TEST FAIL: URDF import did not write", usd_path)
    app.close(); sys.exit(1)
omni.usd.get_context().open_stage(usd_path)
app.update()
stage = omni.usd.get_context().get_stage()

# ---------------------------------------------------------------- drives from the spec (USD angular drive units are per degree)
joints = {}
for prim in stage.Traverse():
    if prim.IsA(UsdPhysics.RevoluteJoint) and prim.GetName() in JN:
        joints[prim.GetName()] = prim
assert len(joints) == 6, f"expected 6 revolute joints, found {sorted(joints)}"
for i, jn in enumerate(JN):
    drv = UsdPhysics.DriveAPI.Apply(joints[jn], "angular")
    kp = 12 * tmax[i] * math.pi / 180           # N m / deg  (= 12 Tmax per rad, same as the MuJoCo servos)
    drv.CreateTypeAttr("force"); drv.CreateStiffnessAttr(kp); drv.CreateDampingAttr(0.08 * kp)
    drv.CreateMaxForceAttr(float(tmax[i])); drv.CreateTargetPositionAttr(0.0)
    PhysxSchema.PhysxJointAPI.Apply(joints[jn]).CreateMaxJointVelocityAttr(float(vmax[i]))
stage.GetRootLayer().Save()
print("[rc] drives set and USD saved")

# ---------------------------------------------------------------- simulation
try:
    from isaacsim.core.api import World
    from isaacsim.core.prims import SingleArticulation as Articulation, SingleXFormPrim as XFormPrim
    from isaacsim.core.utils.types import ArticulationAction
except ImportError:
    from omni.isaac.core import World
    from omni.isaac.core.articulations import Articulation
    from omni.isaac.core.prims import XFormPrim
    from omni.isaac.core.utils.types import ArticulationAction

DT = 1.0 / 240.0
world = World(stage_units_in_meters=1.0, physics_dt=DT, rendering_dt=1.0 / 60.0)
world.scene.add_default_ground_plane()
art_path = root if isinstance(root, str) and root else "/robotic_arm_ride"
arm = world.scene.add(Articulation(prim_path=art_path, name="robotic_arm_ride"))
site_path = next((str(p.GetPath()) for p in stage.Traverse() if p.GetName() == "rider_site"), None)
site = XFormPrim(site_path) if site_path else None
world.reset()
names = list(arm.dof_names)
order = [names.index(j) for j in JN]
print(f"[rc] DOF {arm.num_dof}: {names}; rider site {site_path}")
G = 9.80665

def set_abs(a_deg):
    q = np.zeros(arm.num_dof); q[order] = np.radians(np.asarray(a_deg) - pose)
    arm.apply_action(ArticulationAction(joint_positions=q))
def abs_angles():
    return np.degrees(arm.get_joint_positions()[order]) + pose
def efforts():
    try:
        e = arm.get_measured_joint_efforts()
    except Exception:
        e = arm.get_applied_joint_efforts()
    return np.abs(np.asarray(e)[order])
def segment(a0, a1):
    T = max(0.5, float(np.max(1.875 * np.abs(a1 - a0) / vmax)))
    n = int(T / DT)
    for k in range(n):
        s = (k + 1) / n
        yield a0 + (a1 - a0) * (10 * s**3 - 15 * s**4 + 6 * s**5)

class Log:
    def __init__(s): s.tq = np.zeros(6); s.p = []; s.R = []
    def step(s):
        s.tq = np.maximum(s.tq, efforts())
        if site is not None:
            pos, quat = site.get_world_pose(); s.p.append(np.asarray(pos)); s.R.append(np.asarray(quat))
def run(seq, log):
    for t in seq:
        set_abs(t); world.step(render=not args.headless); log.step()

def quat_to_R(q):          # (w, x, y, z)
    w, x, y, z = q
    return np.array([[1-2*(y*y+z*z), 2*(x*y-w*z), 2*(x*z+w*y)], [2*(x*y+w*z), 1-2*(x*x+z*z), 2*(y*z-w*x)], [2*(x*z-w*y), 2*(y*z+w*x), 1-2*(x*x+y*y)]])
def rider_g(log):
    """Specific force at the rider site in seat axes (x fwd, z up), from finite-differenced position."""
    p = np.array(log.p)
    if len(p) < 5:
        return None
    a = (p[2:] - 2 * p[1:-1] + p[:-2]) / DT**2
    k = 9                                  # smooth over ~37 ms
    a = np.array([np.convolve(a[:, i], np.ones(k) / k, mode="same") for i in range(3)]).T
    sf = a - np.array([0, 0, -G])
    loc = np.array([quat_to_R(q).T @ v for q, v in zip(log.R[1:-1], sf)]) / G
    return loc

home = pose.copy()
report = {}
lg = Log(); run([home] * int(2.0 / DT), lg)
report["hold"] = {"err_deg": np.round(abs_angles() - home, 3).tolist(), "torque_kNm": np.round(efforts() / 1000, 2).tolist()}
lo = np.array([meta[j]["min_deg"] for j in JN]); hi = np.array([meta[j]["max_deg"] for j in JN])
sweep = {}
for i, jn in enumerate(JN):
    lj = Log(); cur = home.copy(); seq = []
    lim = (max(lo[i], -180), min(hi[i], 180))
    for tgt in (lim[0], lim[1], home[i]):
        nxt = cur.copy(); nxt[i] = tgt; seq += list(segment(cur, nxt)); cur = nxt
    reached = []
    for t in seq:
        set_abs(t); world.step(render=not args.headless); lj.step(); reached.append(abs_angles()[i])
    run([home] * int(0.5 / DT), lj)
    sweep[jn] = {"range_deg": [round(min(reached), 1), round(max(reached), 1)], "limit_deg": list(lim),
                 "peak_torque_kNm": round(lj.tq[i] / 1000, 2), "cap_kNm": round(tmax[i] / 1000, 2)}
report["sweep"] = sweep
if not args.no_ride:
    W = [(home, 0), ([0, -20, 80, 0, 0, 0], 0.5), ([0, 30, 30, 0, 60, 0], 0.5), ([90, 30, 30, 0, 60, 0], 0),
         ([90, 10, 80, 0, 0, 0], 0.5), ([90, 10, 80, 180, 0, 0], 2.0), ([-90, 10, 80, 180, 0, 0], 0),
         ([-90, 10, 80, 0, 0, 0], 0.5), (home, 1.0)]
    W = [(np.array(w, float), dw) for w, dw in W]
    lr = Log(); seq = []
    for (a, _), (b, dwell) in zip(W[:-1], W[1:]):
        seq += list(segment(a, b)) + [b] * int(dwell / DT)
    run(seq, lr)
    g = rider_g(lr)
    report["ride"] = {"duration_s": round(len(seq) * DT, 1), "peak_torque_kNm": np.round(lr.tq / 1000, 2).tolist(),
                      "cap_kNm": np.round(tmax / 1000, 2).tolist()}
    if g is not None:
        report["ride"].update({"peak_net_g": round(float(np.linalg.norm(g, axis=1).max()), 2),
                               "max_eyes_down_g": round(float(g[:, 2].max()), 2), "max_lift_g": round(float(-g[:, 2].min()), 2),
                               "max_lateral_g": round(float(np.abs(g[:, 1]).max()), 2)})
(OUT / "isaac_report.json").write_text(json.dumps(report, indent=1))
print(json.dumps(report, indent=1))
reach_ok = all(abs(v["range_deg"][0] - v["limit_deg"][0]) < 2 and abs(v["range_deg"][1] - v["limit_deg"][1]) < 2 for v in sweep.values())
torque_ok = all(v["peak_torque_kNm"] <= v["cap_kNm"] * 1.001 for v in sweep.values())
print("ROBOTIC ARM RIDE ISAAC TEST", "PASS" if reach_ok and torque_ok else "CHECK REPORT", "| limits reached:", reach_ok, "| torques within caps:", torque_ok)
if not args.headless:
    print("[rc] GUI left open; close the window to exit.")
    while app.is_running():
        world.step(render=True)
app.close()
