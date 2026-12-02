"""Camera sets for the golden-hour cuts -> movie/camsets/{golden,vertical,pov,slowmo}.json (read by isaac_movie2.py + hud2.py)."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import json, math, os, sys, numpy as np
sys.path.insert(0, f"{ROOT}/movie")
import fk, traj
R = f"{ROOT}/movie/"; os.makedirs(R + "camsets", exist_ok=True)
T_GON = np.array(json.load(open(R + "T_gondola_in_kuka.json"))); Q, T_END, _ = traj.build()
SKY = {"sky": "Clear/venice_sunset_4k.hdr", "domeRotZ": 0, "domeIntensity": 1000,
       "sun": {"az": 144.2, "el": 3.5, "intensity": 4200, "color": [1.0, 0.62, 0.36]}}   # sun azimuth measured off the HDRI (calib)
def G(t): return traj.pose_chain(fk.mate_from_kuka(Q(t)))[6] @ T_GON
def P(g, p): return (g @ np.append(p, 1))[:3]
def ss(x): x = min(max(x, 0), 1); return x * x * (3 - 2 * x)
def lerp(a, b, s): return np.asarray(a, float) + (np.asarray(b, float) - np.asarray(a, float)) * s
def orbit(r, h, a): return np.array([r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), h])
ROBOT = np.array([0.8, 0, 2.6])
def smooth_chest(ts, k):
    c = np.array([P(G(t), [0, 0.4, 0.2]) for t in ts])
    return np.array([np.convolve(np.pad(c[:, i], k, mode="edge"), np.ones(2 * k + 1) / (2 * k + 1), "valid") for i in range(3)]).T
def onboard(g): return [P(g, [0, 1.0, 1.85]).tolist(), P(g, [0, 0.35, 0.2]).tolist(), g[:3, 1].tolist()]
def L(v): return [list(map(float, x)) for x in v]
def dump(name, frames, **kw):
    json.dump(dict(name=name, frames=frames, **SKY, **kw), open(R + f"camsets/{name}.json", "w")); print(name, len(frames), "frames")
# ---- 16:9 golden hour: same shots as the noon movie ----
C = json.load(open(R + "cams.json"))
dump("golden", [{"tc": i, "t": i / 30, "main": m, "pip": p} for i, (m, p) in enumerate(zip(C["main"], C["pip"]))],
     res=[1920, 1080], aperture=[36.0, 20.25], focal=28.0, pip=True)
# ---- 9:16 vertical: tighter shots framed for portrait (onboard PIP reused from the golden run) ----
ts = np.arange(0, T_END + 1e-9, 1 / 30); sm = smooth_chest(ts, 15)
SH = [(0, 6, lambda s, i: (lerp([7.5, -4.5, 2.2], [5.6, -3.0, 1.9], ss(s)), sm[i])),
      (6, 15, lambda s, i: (orbit(8.5, 3.0, lerp(-40, 70, s)), lerp(ROBOT, sm[i], 0.6))),
      (15, 21.5, lambda s, i: (lerp([3.2, -4.4, 0.4], [2.4, -4.8, 0.6], s), sm[i])),
      (21.5, 30, lambda s, i: (orbit(4.8, lerp(1.6, 2.2, s), lerp(140, 75, ss(s))), lerp(ROBOT, sm[i], 0.75))),
      (30, 40, lambda s, i: (orbit(9.0, 3.5, lerp(160, 250, s)), lerp(ROBOT, sm[i], 0.55))),
      (40, 99, lambda s, i: (lerp([6.0, 6.0, 2.5], [10.0, -7.0, 5.0], ss(s)), lerp(sm[i], [1.0, 0, 2.0], ss(s))))]
fr = []
for i, t in enumerate(ts):
    for t0, t1, fn in SH:
        if t0 <= t < t1 or t1 == 99 and t >= t0:
            e, g = fn((t - t0) / (min(t1, T_END) - t0), i); fr.append({"tc": i, "t": float(t), "main": L([e, g, [0, 0, 1]])}); break
dump("vertical", fr, res=[1080, 1920], aperture=[20.25, 36.0], focal=24.0, pip=False)
# ---- rider POV: dummy 1's eyes, looking forward and up out of the open cockpit ----
fr = []
for i, t in enumerate(ts):
    g = G(t); eye = P(g, [-0.30, 0.18, 0.88]); tgt = P(g, [-0.30, 1.60, 1.40])
    fr.append({"tc": i, "t": float(t), "main": L([eye, tgt, g[:3, 2]])})
dump("pov", fr, res=[1920, 1080], aperture=[36.0, 20.25], focal=16.0, pip=False)
# ---- slow motion inversion, 4x: dive -> roll over, 120 Hz time codes ----
tcs = np.arange(14.0 * 30, 21.5 * 30, 0.25); tt = tcs / 30; sm2 = smooth_chest(tt, 40)
fr = []
for i, (tc, t) in enumerate(zip(tcs, tt)):
    c = sm2[i]; b = math.atan2(c[1], c[0]); off = math.radians(lerp(-55, 55, ss(i / (len(tt) - 1))))
    r = 6.5; e = c + [r * math.cos(b + off), r * math.sin(b + off), 0]; e[2] = max(c[2] + 0.4, 2.6)   # above the fence rail
    fr.append({"tc": float(tc), "t": float(t), "main": L([e, c, [0, 0, 1]]), "pip": onboard(G(t))})
dump("slowmo", fr, res=[1920, 1080], aperture=[36.0, 20.25], focal=40.0, pip=True, slow=4)
