"""Isaac Sim 5.1, headless: RC-SIM (SimReady Publisher export, patched by sim/patch_usd.py) under gravity.
  1. HOLD  : 3 s at the mastering pose (all targets 0) -> sag per joint
  2. RIDE  : ride_program.json waypoints in joint space (half KUKA speed, holds capped at 2 s) -> tracking error, flange vs FK, drive saturation
Joint convention (export_v1): Isaac joint position = -(Onshape RC-SIM value) = mastering - KUKA angle; the script converts.
Adds only a physics scene (gravity -Z 9.81, TGS, GPU dynamics because the Publisher's colliders are SDF) and a ground plane at z = 0
(foundation top). Writes /work/out/ride_<hz>Hz.csv and /work/out/ride_summary.json.
  /isaac-sim/python.sh -u ride_isaac.py --headless [--hz 240]"""
import argparse, json, math, os, time, traceback
ap = argparse.ArgumentParser(); ap.add_argument("--headless", action="store_true"); ap.add_argument("--hz", type=int, default=240)
ap.add_argument("--hold_cap", type=float, default=2.0); ap.add_argument("--speed", type=float, default=0.5)
args = ap.parse_args()
from isaacsim import SimulationApp
app = SimulationApp({"headless": True})
import numpy as np, omni.usd
from pxr import Gf, PhysxSchema, Usd, UsdGeom, UsdPhysics
W = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(W, "out"); os.makedirs(OUT, exist_ok=True)
USD = os.path.join(W, "export_v1", "robot_isaac.usda")
PROG = json.load(open(os.path.join(W, "ride_program.json")))
MASTER = [0, -90, 90, 0, 0, 0]; VMAX = [80, 75, 70, 70, 70, 110]
AX = [((0, 0, 0.55), (0, 0, 1)), ((0.5, 0, 1.045), (0, 1, 0)), ((0.5, 0, 2.345), (0, 1, 0)), ((0.75, 0, 2.29), (1, 0, 0)), ((1.525, 0, 2.29), (0, 1, 0)), ((1.70, 0, 2.29), (1, 0, 0))]
H = 1.2; FLANGE = np.array([1.815, 0, 2.29 + H])
def rot(a, t):
    a = np.asarray(a, float); a /= np.linalg.norm(a); c, s = math.cos(t), math.sin(t); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + s * K + (1 - c) * K @ K
def fk(q_onshape_deg):                    # RC-SIM convention: positive = right-hand about the drawn axis
    R, t = np.eye(3), np.zeros(3)
    for k in range(6):
        p = np.array(AX[k][0], float) + [0, 0, H]; Rk = rot(AX[k][1], math.radians(q_onshape_deg[k])); R, t = R @ Rk, R @ (p - Rk @ p) + t
    return R @ FLANGE + t
def qR(q):
    w, x, y, z = q
    return np.array([[1-2*(y*y+z*z), 2*(x*y-w*z), 2*(x*z+w*y)], [2*(x*y+w*z), 1-2*(x*x+z*z), 2*(y*z-w*x)], [2*(x*z-w*y), 2*(y*z+w*x), 1-2*(x*x+y*y)]])
print("[ride] app up", flush=True)

ctx = omni.usd.get_context(); ctx.open_stage(USD); app.update(); stage = ctx.get_stage()
stage.SetEditTarget(stage.GetSessionLayer())
names = {}; root = None; l6 = None; maxf = {}
for p in stage.Traverse():
    dn = p.GetMetadata("displayName") or p.GetName()
    if p.HasAPI(UsdPhysics.ArticulationRootAPI): root = p
    if p.IsA(UsdPhysics.RevoluteJoint):
        names[p.GetName()] = dn.split(" ")[0]; maxf[dn.split(" ")[0]] = p.GetAttribute("drive:angular:physics:maxForce").Get()
    if p.HasAPI(UsdPhysics.RigidBodyAPI) and "L6" in dn: l6 = p
print("[ride] root", root.GetPath() if root else None, "L6", l6.GetPath() if l6 else None, "joints", names, flush=True)
sc = UsdPhysics.Scene.Define(stage, "/physicsScene"); sc.CreateGravityDirectionAttr(Gf.Vec3f(0, 0, -1)); sc.CreateGravityMagnitudeAttr(9.81)
px = PhysxSchema.PhysxSceneAPI.Apply(sc.GetPrim()); px.CreateTimeStepsPerSecondAttr(args.hz); px.CreateSolverTypeAttr("TGS")
px.CreateEnableGPUDynamicsAttr(True); px.CreateBroadphaseTypeAttr("GPU")
gp = UsdGeom.Plane.Define(stage, "/ground"); gp.CreateAxisAttr("Z"); gp.CreateWidthAttr(40.0); gp.CreateLengthAttr(40.0)
UsdPhysics.CollisionAPI.Apply(gp.GetPrim())
app.update()

from isaacsim.core.api import SimulationContext
from isaacsim.core.simulation_manager import SimulationManager
SimulationContext.clear_instance()
sim = SimulationContext(physics_dt=1.0 / args.hz, rendering_dt=1.0 / 60.0, stage_units_in_meters=1.0, backend="numpy", set_defaults=False)
sim.initialize_physics(); sim.play()
view = SimulationManager.get_physics_sim_view()
av = view.create_articulation_view(str(root.GetPath())); rv = view.create_rigid_body_view(str(l6.GetPath()))
dof = list(av.shared_metatype.dof_names); print("[ride] dofs", dof, flush=True)
order = [dof.index(next(k for k, v in names.items() if v == f"J{j}")) for j in range(1, 7)]   # J1..J6 -> dof index
def set_targets(isaac_deg):
    t = np.zeros((1, len(dof)), np.float32)
    for j in range(6): t[0, order[j]] = math.radians(isaac_deg[j])
    av.set_dof_position_targets(t, np.array([0], np.int32))
def joints():
    q = np.asarray(av.get_dof_positions()).reshape(-1); return [math.degrees(q[order[j]]) for j in range(6)]
def flange():
    T = np.asarray(rv.get_transforms()).reshape(7); return qR([T[6], T[3], T[4], T[5]]) @ FLANGE + T[:3]
def forces():
    try:
        f = np.asarray(av.get_dof_projected_joint_forces()).reshape(-1); return [float(f[order[j]]) for j in range(6)]
    except Exception:
        return [float("nan")] * 6

# schedule: (time, isaac target deg) knots, joint-space linear moves at args.speed x KUKA speed
knots = [(0.0, [0.0] * 6), (3.0, [0.0] * 6)]; tags = [(3.0, "HOME")]
cur = [0.0] * 6; t = 3.0
for wp in PROG[1:] + PROG[:1]:
    tgt = [MASTER[k] - wp["kuka"][k] for k in range(6)]
    dt = max(abs(tgt[k] - cur[k]) / (args.speed * VMAX[k]) for k in range(6)); dt = max(dt, 0.5)
    t += dt; knots.append((t, tgt)); t += min(wp.get("hold", 0), args.hold_cap) + 1.0; knots.append((t, tgt)); tags.append((t, wp["name"])); cur = tgt
T_END = t
def target_at(s):
    for (t0, a), (t1, b) in zip(knots, knots[1:]):
        if s <= t1:
            u = 0.0 if t1 == t0 else (s - t0) / (t1 - t0); u = u * u * (3 - 2 * u)      # smoothstep
            return [a[k] + (b[k] - a[k]) * u for k in range(6)]
    return knots[-1][1]
print(f"[ride] schedule {T_END:.1f} s, {len(tags)} stations", flush=True)
rows = []; n = int(T_END * args.hz); tag_i = 0; stations = []
t0 = time.time()
try:
    for s in range(n + 1):
        ts = s / args.hz; tgt = target_at(ts); set_targets(tgt)
        sim.step(render=False)
        if s % max(1, args.hz // 60) == 0 or s == n:
            q = joints(); f = forces(); fl = flange(); fk_fl = fk([-x for x in q])
            rows.append([ts, *tgt, *q, *f, *fl, float(np.linalg.norm(fl - fk_fl))])
        while tag_i < len(tags) and ts >= tags[tag_i][0]:
            q = joints(); fl = flange(); want = fk([-x for x in tgt])
            stations.append({"name": tags[tag_i][1], "t_s": ts, "joint_err_deg": [q[k] - tgt[k] for k in range(6)], "flange_m": fl.tolist(),
                             "flange_err_vs_target_mm": float(np.linalg.norm(fl - want) * 1000)})
            print("[ride] station", json.dumps(stations[-1]), flush=True); tag_i += 1
    ok = True
except Exception:
    traceback.print_exc(); ok = False
sim.stop()
A = np.array(rows)
hdr = "t_s," + ",".join(f"tgt_J{j}" for j in range(1, 7)) + "," + ",".join(f"q_J{j}" for j in range(1, 7)) + "," + ",".join(f"tau_J{j}" for j in range(1, 7)) + ",flange_x,flange_y,flange_z,fk_consistency_m"
np.savetxt(os.path.join(OUT, f"ride_{args.hz}Hz.csv"), A, delimiter=",", header=hdr, comments="", fmt="%.7g")
err = A[:, 7:13] - A[:, 1:7]; tau = A[:, 13:19]
hold = A[(A[:, 0] > 2.0) & (A[:, 0] <= 3.0)]
summary = {"ok": ok, "hz": args.hz, "t_end_s": T_END, "wall_s": round(time.time() - t0, 1),
           "hold_sag_deg": (hold[:, 7:13] - hold[:, 1:7]).mean(0).tolist() if len(hold) else None,
           "max_tracking_err_deg": np.abs(err).max(0).tolist(), "max_abs_torque_Nm": np.nanmax(np.abs(tau), 0).tolist(),
           "maxForce_Nm": [maxf.get(f"J{j}") for j in range(1, 7)], "max_fk_consistency_mm": float(A[:, 22].max() * 1000), "stations": stations}
json.dump(summary, open(os.path.join(OUT, "ride_summary.json"), "w"), indent=1, default=float)
print("[ride] summary", json.dumps({k: summary[k] for k in ("hold_sag_deg", "max_tracking_err_deg", "max_abs_torque_Nm", "max_fk_consistency_mm")}), flush=True)
print("RIDE RUN COMPLETE" if ok else "RIDE RUN FAILED", flush=True)
app.close()
