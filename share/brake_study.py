"""Rider acceleration under an emergency stop, from KUKA data (Spez KR 600 FORTEC V5, 4.11.3, STOP 0 at 100 % extension,
100 % override, max load). Ride program run PTP with smooth (cycloidal) segment profiles at the programmed segment times,
and at 100 % axis speed (worst case). At every instant a STOP 0 is applied: each moving axis decelerates at its KUKA rate.
Rider acceleration = second derivative of the rider point + gravity (reported in g as the load factor the seat sees)."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import json, sys, math, numpy as np
import fk
VMAX = np.array([80, 75, 70, 70, 70, 110.0])                   # deg/s, Spez axis data
STOP0 = {0: (39.21, 0.88), 1: (24.16, 0.75), 2: (17.84, 0.46)} # A1-A3: stopping distance deg, time s (Spez 4.11.3.1)
SEG_T = {"LOAD": 6, "LIFT": 4, "SWING LEFT": 4, "DIVE": 3.5, "INVERSION": 4, "SIDE ROLL": 3, "SWING RIGHT": 4, "UNLOAD": 6}
def alpha_from_table(k):
    s, t = STOP0[k]; w = VMAX[k]
    tr = max(0.0, 2 * s / w - t)                               # reaction time consistent with s = w (t + tr) / 2
    return w / (t - tr), tr
ALPHA = np.zeros(6); TREACT = 0.0
for k in range(3):
    ALPHA[k], tr = alpha_from_table(k); TREACT = max(TREACT, tr)
ALPHA[3:] = VMAX[3:] / 0.35                                    # wrist axes: not tabulated - assume 0.35 s braking (verify with KUKA)
def pose(m):
    R, t = np.eye(3), np.zeros(3)
    for j in range(6):
        p = np.array(fk.AX[j][0], float) + [0, 0, fk.H]; Rk = fk.rot(fk.AX[j][1], np.radians(fk.SIGN[j] * m[j])); R, t = R @ Rk, R @ (p - Rk @ p) + t
    return R, t
FL = np.array([1.815, 0, 2.29 + fk.H])
def world(q_kuka, g):                                          # gondola-frame point -> world
    R, t = pose(fk.mate_from_kuka(q_kuka))
    return R @ (FL + np.array([g[1], -g[0], g[2]])) + t
yF = 0.106; zS = -0.30
RIDER = {"seat 1 hip": (-0.33, yF + 0.20, zS + 0.15), "seat 2 hip": (0.33, yF + 0.20, zS + 0.15), "seat 1 head": (-0.33, yF + 0.18, zS + 0.85), "seat 2 head": (0.33, yF + 0.18, zS + 0.85)}
P = json.load(open(f"{ROOT}/data/ride_program.json"))
seq = [s for s in P if s["name"] not in ("HOME",)]
def run(speed_mode):
    out = []
    for a, b in zip(seq, seq[1:]):
        qa, qb = np.array(a["kuka"], float), np.array(b["kuka"], float)
        d = qb - qa
        T = max(np.abs(d) / VMAX).max() * 2 if speed_mode == "max" else SEG_T.get(b["name"], 4)   # cycloid peak speed = 2 x mean
        if T <= 0: continue
        for tau in np.linspace(0.02, 0.98, 49) * T:
            u = tau / T
            q = qa + d * (u - math.sin(2 * math.pi * u) / (2 * math.pi))
            qd = d / T * (1 - math.cos(2 * math.pi * u))
            qdd = d / T ** 2 * 2 * math.pi * math.sin(2 * math.pi * u)
            for case, acc in (("run", qdd), ("STOP0", -np.sign(qd) * ALPHA)):
                h = 0.01
                for nm, g in RIDER.items():
                    p = [world(q + qd * s * h + 0.5 * acc * (s * h) ** 2, g) for s in (-1, 0, 1)]
                    a_kin = (p[2] - 2 * p[1] + p[0]) / h ** 2
                    a_tot = a_kin + np.array([0, 0, 9.80665])           # specific force the rider feels (load on the seat)
                    out.append((b["name"], case, nm, np.linalg.norm(a_tot) / 9.80665, np.linalg.norm(a_kin) / 9.80665))
    return out
res = {}
for mode in ("program", "max"):
    r = run(mode)
    pk = {}
    for case in ("run", "STOP0"):
        rows = [x for x in r if x[1] == case]
        top = max(rows, key=lambda x: x[3])
        pk[case] = {"peak_g": round(top[3], 2), "where": f"{top[0]} / {top[2]}", "dyn_g": round(max(x[4] for x in rows), 2)}
    res[mode] = pk
res["alpha_deg_s2"] = [round(x, 1) for x in ALPHA]; res["reaction_s"] = round(TREACT, 3)
print(json.dumps(res, indent=1))
json.dump(res, open(f"{ROOT}/share/brake_study.json", "w"), indent=1)
