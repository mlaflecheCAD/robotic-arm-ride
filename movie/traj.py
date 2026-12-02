"""Ride trajectory for the movie + what the test dummies feel.
Program points = ride_program.json (KUKA axis angles); segment times = share/make_program.py SEG_T; C_PTP blending is
modelled as a C2 spline through the fly-by points, standstill at the station and at the inversion hold.
Writes movie/traj.json: t, KUKA angles, rider g (Gx eyeballs-in, Gy right, Gz eyeballs-down) per seat, speed, height."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import json, sys, numpy as np
from scipy.interpolate import CubicSpline
import fk
R = f"{ROOT}/"
P = {s["name"]: s for s in json.load(open(R + "ride_program.json"))}
VMAX = np.array([80, 75, 70, 70, 70, 110.0])
SEG_T = {"LIFT": 4, "SWING LEFT": 4, "DIVE": 3.5, "INVERSION": 4, "SIDE ROLL": 3, "SWING RIGHT": 4, "UNLOAD": 6}
FPS = 30; DT = 1 / 240
LOAD_PRE, END_POST = 4.0, 3.0           # station dwell shown before dispatch / after return
T_GON = np.array(json.load(open(R + "movie/T_gondola_in_kuka.json")))    # gondola studio -> KUKA studio (mastering)
# dummy chest point in the gondola studio frame (x seat, y forward, z up) - measured off the seat cushions/headrest
SEATS = {1: np.array([-0.33, 0.36, 0.22]), 2: np.array([0.33, 0.36, 0.22])}

# ---- knots: standstill groups (station, inversion hold) joined by splines through the fly-by points
def knots():
    t = [0.0]; q = [P["LOAD"]["kuka"]]; stops = [(0.0, LOAD_PRE)]
    t.append(LOAD_PRE); q.append(P["LOAD"]["kuka"])
    for nm in ["LIFT", "SWING LEFT", "DIVE", "INVERSION", "SIDE ROLL", "SWING RIGHT", "UNLOAD"]:
        t.append(t[-1] + SEG_T[nm]); q.append(P[nm]["kuka"])
        if nm == "INVERSION":
            stops.append((t[-1], t[-1] + P[nm]["hold"])); t.append(t[-1] + P[nm]["hold"]); q.append(P[nm]["kuka"])
    stops.append((t[-1], t[-1] + END_POST)); t.append(t[-1] + END_POST); q.append(P["UNLOAD"]["kuka"])
    return np.array(t), np.array(q, float), stops
def build():
    t, q, stops = knots()
    # piecewise: each moving run is a clamped (zero velocity) spline between two standstills
    runs, i = [], 0
    edges = sorted({0} | {k for k in range(len(t)) if any(abs(t[k] - a) < 1e-9 or abs(t[k] - b) < 1e-9 for a, b in stops)} | {len(t) - 1})
    for a, b in zip(edges[:-1], edges[1:]):
        if np.allclose(q[a], q[b]) and b == a + 1: runs.append(("hold", t[a], t[b], q[a]))
        else: runs.append(("move", t[a], t[b], CubicSpline(t[a:b + 1], q[a:b + 1], bc_type="clamped")))
    def Q(tt):
        for kind, a, b, f in runs:
            if a - 1e-9 <= tt <= b + 1e-9: return np.array(f) if kind == "hold" else f(tt)
        return q[-1]
    return Q, t[-1], t
def pose_chain(mate):
    """4x4 world transforms of link k (k=0..6) frames: maps KUKA studio coords (mastering) -> ride frame."""
    T = np.eye(4); T[2, 3] = fk.H; out = [T.copy()]
    M = np.eye(4)
    for k in range(6):
        p = np.array(fk.AX[k][0], float) + [0, 0, fk.H]
        Rk = fk.rot(fk.AX[k][1], np.radians(fk.SIGN[k] * mate[k]))
        A = np.eye(4); A[:3, :3] = Rk; A[:3, 3] = p - Rk @ p
        M = M @ A; W = M.copy(); W[2, 3] += 0; out.append(W @ out[0])
    return out
def main():
    Q, T_end, kt = build()
    ts = np.arange(0, T_end + 1e-9, DT)
    ang = np.array([Q(x) for x in ts])
    vel = np.gradient(ang, DT, axis=0)
    over = np.max(np.abs(vel) / VMAX, axis=0)
    print("peak axis speed % of KUKA max:", np.round(over * 100).astype(int).tolist())
    pos = {s: [] for s in SEATS}; ax = {s: [] for s in SEATS}
    for a in ang:
        G = pose_chain(fk.mate_from_kuka(a))[6] @ T_GON
        for s, p in SEATS.items():
            pos[s].append((G @ np.append(p, 1))[:3]); ax[s].append(G[:3, :3].copy())
    out = {"fps": FPS, "T": T_end, "knots": kt.tolist(), "seats": {}}
    for s in SEATS:
        X = np.array(pos[s]); Rm = np.array(ax[s])
        # smooth 2nd derivative (central differences on a 240 Hz sample, then 0.1 s moving average)
        acc = np.gradient(np.gradient(X, DT, axis=0), DT, axis=0)
        k = int(0.1 / DT); acc = np.apply_along_axis(lambda c: np.convolve(c, np.ones(k) / k, "same"), 0, acc)
        f = (acc + [0, 0, 9.80665]) / 9.80665                          # specific force in g, world frame
        loc = np.einsum("nji,nj->ni", Rm, f)                            # -> gondola frame (x right, y fwd, z up)
        spd = np.linalg.norm(np.gradient(X, DT, axis=0), axis=1)
        out["seats"][s] = {"Gx": loc[:, 1], "Gy": loc[:, 0], "Gz": loc[:, 2], "g": np.linalg.norm(f, axis=1), "v": spd, "z": X[:, 2]}
        print(f"seat {s}: Gz {loc[:,2].min():+.2f}..{loc[:,2].max():+.2f}  Gx {loc[:,1].min():+.2f}..{loc[:,1].max():+.2f}  "
              f"Gy {loc[:,0].min():+.2f}..{loc[:,0].max():+.2f}  |g| max {np.linalg.norm(f,axis=1).max():.2f}  v max {spd.max():.2f} m/s  z {X[:,2].min():.2f}..{X[:,2].max():.2f}")
    step = int(round(1 / (FPS * DT)))
    sl = slice(0, len(ts), step)
    js = {"fps": FPS, "T": T_end, "t": ts[sl].round(4).tolist(), "kuka": ang[sl].round(4).tolist(),
          "events": [[0, "STATION - restraints lock"], [kt[1], "DISPATCH - LIFT"], [kt[2], "SWING LEFT"], [kt[3], "DIVE"], [kt[4], "INVERSION"],
                     [kt[5], "INVERSION HOLD"], [kt[6], "SIDE ROLL"], [kt[7], "SWING RIGHT"], [kt[8], "RETURN - UNLOAD"], [kt[9], "STATION - restraints unlock"]],
          "seats": {s: {k: np.asarray(v)[sl].round(4).tolist() for k, v in d.items()} for s, d in out["seats"].items()}}
    json.dump(js, open(R + "movie/traj.json", "w"))
    print("frames", len(js["t"]), "T", T_end)
if __name__ == "__main__": main()
