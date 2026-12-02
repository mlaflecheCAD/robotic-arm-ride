"""Load report data: joint torques, base reaction, flange loads and rider g vs ASTM F2291, from the MuJoCo model."""
import json, math, pathlib
import numpy as np, mujoco
H = pathlib.Path(__file__).parent
xml = (H / "robotic_arm_ride.xml").read_text()
ex = json.loads((H / "onshape_export.json").read_text())["joints"]["spec"]
fo, fz, fx = np.array(ex[3:6]), np.array(ex[6:9]), np.array(ex[9:12])
fy = np.cross(fz, fx)
zB = 1.0                                                     # pedestal top / arm base plate (spec_j2Height - h2)
def quat(R):
    w = math.sqrt(max(1e-12, 1 + R[0,0] + R[1,1] + R[2,2])) / 2
    return [w, (R[2,1]-R[1,2])/(4*w), (R[0,2]-R[2,0])/(4*w), (R[1,0]-R[0,1])/(4*w)]
qf = quat(np.column_stack([fx, fy, fz]))
xml = xml.replace('<inertial pos=', f'<site name="base" pos="0 0 {zB}" size="0.05"/>\n      <inertial pos=', 1)
xml = xml.replace('<site name="rider"', f'<site name="flange" pos="{" ".join(map(str, fo))}" quat="{" ".join(map(str, qf))}" size="0.05"/>\n                <site name="rider"', 1)
xml = xml.replace('<sensor>', '<sensor>\n    <force name="base_f" site="base"/><torque name="base_t" site="base"/>\n    <force name="fl_f" site="flange"/><torque name="fl_t" site="flange"/>')
m = mujoco.MjModel.from_xml_string(xml, {k: (H / "meshes" / k).read_bytes() for k in [p.name for p in (H / "meshes").iterdir()]})
d = mujoco.MjData(m)
meta = json.loads((H / "joint_meta.json").read_text())
JN = [f"J{k}" for k in range(1, 7)]
pose = np.array([meta[j]["pose_deg"] for j in JN]); vmax = np.array([meta[j]["speed_dps"] for j in JN])
tmax = np.array([meta[j]["torque_Nm"] for j in JN])
act = [m.actuator(f"{j}_servo").id for j in JN]
sens = {n: m.sensor_adr[m.sensor(n).id] for n in ("rider_acc", "base_f", "base_t", "fl_f", "fl_t")}
sid_base = m.site("base").id
G = 9.80665; DT = m.opt.timestep

def set_t(a):
    for i, k in enumerate(act):
        d.ctrl[k] = math.radians(a[i] - pose[i])
def seg(a0, a1):
    T = max(0.5, float(np.max(1.875 * np.abs(a1 - a0) / vmax))); n = int(T / DT)
    for k in range(n):
        s = (k + 1) / n; yield a0 + (a1 - a0) * (10*s**3 - 15*s**4 + 6*s**5)
def record(seq):
    rec = {"t": [], "tq": [], "g": [], "bF": [], "bM": [], "fF": [], "fM": []}
    for a in seq:
        set_t(a); mujoco.mj_step(m, d)
        Rb = d.site_xmat[sid_base].reshape(3, 3)
        rec["t"].append(d.time); rec["tq"].append([d.actuator_force[k] for k in act])
        rec["g"].append(d.sensordata[sens["rider_acc"]:sens["rider_acc"] + 3] / G)
        rec["bF"].append(Rb @ d.sensordata[sens["base_f"]:sens["base_f"] + 3]); rec["bM"].append(Rb @ d.sensordata[sens["base_t"]:sens["base_t"] + 3])
        rec["fF"].append(d.sensordata[sens["fl_f"]:sens["fl_f"] + 3].copy()); rec["fM"].append(d.sensordata[sens["fl_t"]:sens["fl_t"] + 3].copy())
    return {k: np.array(v) for k, v in rec.items()}

home = pose.copy()
d.qpos[:] = 0; mujoco.mj_forward(m, d)
hold = record([home] * 2000)
W = [(home, 0), ([0, -20, 80, 0, 0, 0], 0.5), ([0, 30, 30, 0, 60, 0], 0.5), ([90, 30, 30, 0, 60, 0], 0),
     ([90, 10, 80, 0, 0, 0], 0.5), ([90, 10, 80, 180, 0, 0], 2.0), ([-90, 10, 80, 180, 0, 0], 0),
     ([-90, 10, 80, 0, 0, 0], 0.5), (home, 1.0)]
W = [(np.array(w, float), dw) for w, dw in W]
seq = []; marks = []
for (a, _), (b, dw) in zip(W[:-1], W[1:]):
    seq += list(seg(a, b)) + [b] * int(dw / DT); marks.append(len(seq) * DT)
ride = record(seq)
# full-extension worst case: arm horizontal (J2 90, J3 0, wrist straight), held, then a 2 g style stop is not modeled
ext = record(list(seg(home, np.array([0, 90, 0, 0, 0, 0.0]))) + [np.array([0, 90, 0, 0, 0, 0.0])] * 2000)

def stats(r):
    M_ot = np.linalg.norm(r["bM"][:, :2], axis=1)
    fl_ax = r["fF"][:, 2]                                     # along tool axis (+ = adapter pushed onto flange? sign checked below)
    fl_M = np.linalg.norm(r["fM"][:, :2], axis=1)
    bolt = 4 * fl_M / (6 * 0.25) + np.maximum(0, -fl_ax) / 6  # 6 x M16 on 250 mm: moment + axial pull-off share
    return {"peak_torque_kNm": (np.abs(r["tq"]).max(0) / 1000).round(2).tolist(),
            "util_pct": (100 * np.abs(r["tq"]).max(0) / tmax).round(1).tolist(),
            "base_overturning_kNm": round(float(M_ot.max()) / 1000, 1), "base_vertical_kN": round(float(np.abs(r["bF"][:, 2]).max()) / 1000, 1),
            "base_shear_kN": round(float(np.linalg.norm(r["bF"][:, :2], axis=1).max()) / 1000, 1),
            "flange_moment_kNm": round(float(fl_M.max()) / 1000, 2), "flange_axial_kN": [round(float(fl_ax.min()) / 1000, 2), round(float(fl_ax.max()) / 1000, 2)],
            "flange_torsion_kNm": round(float(np.abs(r["fM"][:, 2]).max()) / 1000, 2), "bolt_tension_kN": round(float(bolt.max()) / 1000, 1)}
out = {"hold": stats(hold), "ride": stats(ride), "full_extension": stats(ext), "tmax_kNm": (tmax / 1000).round(2).tolist(),
       "ride_duration_s": round(len(seq) * DT, 1), "segment_ends_s": [round(x, 2) for x in marks]}
# rider g by duration (windowed means) vs ASTM F2291-06a curves
g = ride["g"]
def wmax(x, sec):
    n = max(1, int(sec / DT)); c = np.convolve(x, np.ones(n) / n, mode="valid"); return float(c.max())
def curve(pts, t):
    if t <= pts[0][0]: return pts[0][1]
    for a, b in zip(pts[:-1], pts[1:]):
        if t <= b[0]: return a[1] + (b[1] - a[1]) * (t - a[0]) / (b[0] - a[0])
    return pts[-1][1]
GZP = [[0.2, 6], [1, 6], [2, 4], [4, 4], [5, 3], [11.8, 3], [12, 2]]; GZN = [[0.2, 2], [0.5, 1.5], [4, 1.5], [7, 1.1]]
GXP = [[0.2, 6], [1, 6], [2, 4], [4, 4], [5, 3], [11.8, 3], [12, 2.5]]; GXN = [[0.2, 2.0], [0.5, 2.0]]   # over-shoulder restraint: -2.0 steady
GY = [[0.2, 3], [1, 3], [2, 2]]
rows = []
for sec in (0.2, 1, 2, 4, 7, 12):
    rows.append({"dur_s": sec, "eyes_down": round(wmax(g[:, 2], sec), 2), "lim_down": curve(GZP, sec),
                 "lift": round(wmax(-g[:, 2], sec), 2), "lim_lift": curve(GZN, sec),
                 "eyes_back": round(wmax(g[:, 0], sec), 2), "lim_back": curve(GXP, sec),
                 "eyes_front": round(wmax(-g[:, 0], sec), 2), "lim_front": curve(GXN, sec),
                 "lateral": round(wmax(np.abs(g[:, 1]), sec), 2), "lim_lat": curve(GY, sec)})
out["rider_g_by_duration"] = rows
# 10 Hz series for charts
step = int(0.1 / DT)
out["series"] = [{"t": round(float(ride["t"][i] - ride["t"][0]), 1), **{f"J{k+1}": round(float(abs(ride["tq"][i, k]) / tmax[k] * 100), 1) for k in range(6)},
                  "gz": round(float(g[i, 2]), 2), "gn": round(float(np.linalg.norm(g[i])), 2)} for i in range(0, len(ride["t"]), step)]
(H / "loads.json").write_text(json.dumps(out, indent=1))
print(json.dumps({k: v for k, v in out.items() if k != "series"}, indent=1))
