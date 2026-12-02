"""Camera paths for the movie (per frame eye/target/up in the ride frame) -> movie/cams.json.
main = 6 cut shots; pip = onboard camera on the gondola looking back at the two test dummies."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import json, math, sys, numpy as np
sys.path.insert(0, f"{ROOT}/movie")
import fk, traj
R = f"{ROOT}/movie/"
J = json.load(open(R + "traj.json")); T_GON = np.array(json.load(open(R + "T_gondola_in_kuka.json")))
ts = np.array(J["t"]); N = len(ts)
G = [traj.pose_chain(fk.mate_from_kuka(a))[6] @ T_GON for a in J["kuka"]]
chest = np.array([(g @ [0, 0.4, 0.2, 1])[:3] for g in G])
k = 15; sm = np.array([np.convolve(np.pad(chest[:, i], k, mode="edge"), np.ones(2 * k + 1) / (2 * k + 1), "valid") for i in range(3)]).T
def ss(x): x = min(max(x, 0), 1); return x * x * (3 - 2 * x)
def lerp(a, b, s): return np.asarray(a, float) + (np.asarray(b, float) - a) * s
ROBOT = np.array([0.8, 0, 2.6])
def orbit(r, h, a): return np.array([r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), h])
SHOTS = [  # (t0, t1, name, fn(t, s, i) -> eye, target)
    (0, 6, "station", lambda t, s, i: (lerp([9.5, -6.5, 3.2], [6.8, -3.6, 2.4], ss(s)), sm[i])),
    (6, 15, "orbit", lambda t, s, i: (orbit(11.5, 4.2, lerp(-40, 70, s)), lerp(ROBOT, sm[i], 0.5))),
    (15, 21.5, "hero low", lambda t, s, i: (lerp([4.5, -5.5, 0.5], [3.0, -6.0, 0.7], s), sm[i])),
    (21.5, 30, "inversion", lambda t, s, i: (orbit(5.0, lerp(1.4, 2.0, s), lerp(140, 75, ss(s))), lerp(ROBOT, sm[i], 0.75))),
    (30, 40, "swing right", lambda t, s, i: (orbit(12.5, 5.0, lerp(160, 250, s)), lerp(ROBOT, sm[i], 0.5))),
    (40, 99, "return", lambda t, s, i: (lerp([8.0, 7.5, 3.0], [13.0, -9.0, 6.5], ss(s)), lerp(sm[i], [1.0, 0, 2.0], ss(s)))),
]
main, pip, names = [], [], []
for i, t in enumerate(ts):
    for t0, t1, nm, fn in SHOTS:
        if t0 <= t < t1 or (nm == "return" and t >= t0):
            e, g = fn(t, (t - t0) / (min(t1, ts[-1]) - t0), i); main.append([list(map(float, e)), list(map(float, g)), [0, 0, 1]]); names.append(nm); break
    Gi = G[i]
    e = (Gi @ [0, 1.0, 1.85, 1])[:3]; g = (Gi @ [0, 0.35, 0.2, 1])[:3]; up = Gi[:3, 1]
    pip.append([e.tolist(), g.tolist(), up.tolist()])
json.dump({"fps": J["fps"], "main": main, "pip": pip, "shot": names}, open(R + "cams.json", "w"))
print("frames", N, "shots", sorted(set(names), key=names.index))
