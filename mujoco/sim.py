"""Quick MuJoCo checks: gravity hold, per-joint limit sweep, ride program with rider g + video."""
import json, math, pathlib, sys
import numpy as np, mujoco
HERE = pathlib.Path(__file__).parent
m = mujoco.MjModel.from_xml_path(str(HERE / "robotic_arm_ride.xml"))
d = mujoco.MjData(m)
meta = json.loads((HERE / "joint_meta.json").read_text())
JN = [f"J{k}" for k in range(1, 7)]
pose = np.array([meta[j]["pose_deg"] for j in JN])
lo = np.array([meta[j]["min_deg"] for j in JN]); hi = np.array([meta[j]["max_deg"] for j in JN])
vmax = np.array([meta[j]["speed_dps"] for j in JN]); tmax = np.array([meta[j]["torque_Nm"] for j in JN])
act = [m.actuator(f"{j}_servo").id for j in JN]
qadr = [m.jnt_qposadr[m.joint(j).id] for j in JN]
acc_adr = m.sensor_adr[m.sensor("rider_acc").id]
G = 9.80665

def angles():                     # absolute joint angles (deg, feature convention)
    return np.degrees([d.qpos[a] for a in qadr]) + pose

def set_target(abs_deg):
    for i, a in enumerate(act):
        d.ctrl[a] = math.radians(abs_deg[i] - pose[i])

def segment(a0, a1, speed_scale=1.0):
    """Min-jerk joint move limited by each joint's speed (peak min-jerk speed = 1.875 x mean)."""
    T = max(0.5, float(np.max(1.875 * np.abs(a1 - a0) / (vmax * speed_scale))))
    n = int(T / m.opt.timestep)
    for k in range(n):
        s = (k + 1) / n
        yield a0 + (a1 - a0) * (10 * s**3 - 15 * s**4 + 6 * s**5)

class Log:
    def __init__(s): s.tq = np.zeros(6); s.sat = np.zeros(6); s.g = []; s.n = 0
    def step(s):
        f = np.array([d.actuator_force[a] for a in act])
        s.tq = np.maximum(s.tq, np.abs(f)); s.sat += np.abs(f) >= 0.999 * tmax; s.n += 1
        s.g.append(d.sensordata[acc_adr:acc_adr + 3] / G)

def run(targets, log, frames=None, renderer=None, cam=None, fps=30):
    every = int(1 / (fps * m.opt.timestep))
    for k, t in enumerate(targets):
        set_target(t); mujoco.mj_step(m, d); log.step()
        if renderer is not None and k % every == 0:
            renderer.update_scene(d, camera=cam); frames.append(renderer.render())

def settle(target, seconds, log):
    run([target] * int(seconds / m.opt.timestep), log)

home = pose.copy()
d.qpos[:] = 0; mujoco.mj_forward(m, d)
report = {}

# A. gravity hold
lg = Log(); settle(home, 2.0, lg)
f = np.array([d.actuator_force[a] for a in act])
report["hold"] = {"err_deg": np.round(angles() - home, 3).tolist(), "torque_kNm": np.round(f / 1000, 2).tolist()}

# B. per-joint sweep to both limits (others at home), J4/J6 limited to +/-180 for the sweep
sweep = {}
for i, j in enumerate(JN):
    lgj = Log()
    lim_lo, lim_hi = (max(lo[i], -180), min(hi[i], 180))
    seq, cur = [], home.copy()
    for tgt in (lim_lo, lim_hi, home[i]):
        nxt = cur.copy(); nxt[i] = tgt
        seq += list(segment(cur, nxt)); cur = nxt
    reached = []
    for k, t in enumerate(seq):
        set_target(t); mujoco.mj_step(m, d); lgj.step()
        reached.append(angles()[i])
    settle(home, 0.5, lgj)
    sweep[j] = {"range_deg": [round(min(reached), 1), round(max(reached), 1)], "limit_deg": [lim_lo, lim_hi],
                "peak_torque_kNm": round(lgj.tq[i] / 1000, 2), "cap_kNm": round(tmax[i] / 1000, 2),
                "saturated_pct": round(100 * lgj.sat[i] / lgj.n, 1)}
report["sweep"] = sweep

# C. ride program (absolute joint angles, deg)
W = [(home, 0),
     ([0, -20, 80, 0, 0, 0], 0.5),          # lift riders up and back
     ([0, 30, 30, 0, 60, 0], 0.5),          # reach out, pitch seats down
     ([90, 30, 30, 0, 60, 0], 0),           # swing
     ([90, 10, 80, 0, 0, 0], 0.5),          # level the forearm
     ([90, 10, 80, 180, 0, 0], 2.0),        # roll over: riders upside down, hold 2 s (spec lift hold)
     ([-90, 10, 80, 180, 0, 0], 0),         # swing 180 deg inverted
     ([-90, 10, 80, 0, 0, 0], 0.5),         # roll back upright
     (home, 1.0)]
W = [(np.array(w, float), dw) for w, dw in W]
renderer, frames, cam = None, [], None
try:
    renderer = mujoco.Renderer(m, 720, 1280)
    cam = mujoco.MjvCamera(); cam.lookat[:] = [0.8, 0, 2.2]; cam.distance = 9.5; cam.azimuth = 135; cam.elevation = -15
except Exception as e:
    print("renderer unavailable:", e)
lr = Log(); seq = []
for (a, _), (b, dwell) in zip(W[:-1], W[1:]):
    seq += list(segment(a, b)) + [b] * int(dwell / m.opt.timestep)
run(seq, lr, frames, renderer, cam)
g = np.array(lr.g)
gn = np.linalg.norm(g, axis=1)
lift = -g[:, 2]
inv = lift > 0.7
# longest continuous lift beyond 0.7 g (Class 5 restraint region)
best = cur = 0
for x in inv:
    cur = cur + 1 if x else 0; best = max(best, cur)
report["ride"] = {"duration_s": round(len(seq) * m.opt.timestep, 1), "peak_net_g": round(float(gn.max()), 2),
                  "max_eyes_down_g": round(float(g[:, 2].max()), 2), "max_lift_g": round(float(lift.max()), 2),
                  "longest_lift_over_0p7g_s": round(best * m.opt.timestep, 2),
                  "max_lateral_g": round(float(np.abs(g[:, 1]).max()), 2), "max_fore_aft_g": round(float(np.abs(g[:, 0]).max()), 2),
                  "peak_torque_kNm": np.round(lr.tq / 1000, 2).tolist(), "cap_kNm": np.round(tmax / 1000, 2).tolist(),
                  "saturated_pct": np.round(100 * lr.sat / lr.n, 1).tolist(), "spec_peak_g": meta["_spec"]["gPeak"]}
(HERE / "sim_report.json").write_text(json.dumps(report, indent=1))
print(json.dumps(report, indent=1))
if frames:
    import imageio.v2 as iio
    iio.mimwrite(str(HERE / "ride_program.mp4"), frames, fps=30, quality=8)
    print("video:", HERE / "ride_program.mp4", len(frames), "frames")
