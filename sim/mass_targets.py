"""Exact per-link mass / CG / inertia (ride frame, SI) for RC-SIM, combined from the source Part Studios' REST mass properties.
Writes sim/mass_targets.json: Onshape gets mass via lumped density (CG there is geometric); the USD MassAPI should take these values."""
import os, sys, json, re, numpy as np
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); sys.path[:0] = [os.path.join(ROOT, "lib"), os.path.join(ROOT, "sim")]
import rc
from build_sim import manikins
I = rc.IDS; D = f"d/{rc.DID}/w/{rc.WID}"
TG = np.array(json.load(open(f"{ROOT}/movie/T_gondola_in_kuka.json"))); TG[2, 3] += 1.2
UP = np.eye(4); UP[2, 3] = 1.2
RIDER = 136.078
def props(eid):
    parts = {p["partId"]: p["name"] for p in rc.get(f"/parts/{D}/e/{eid}").json()}
    m = rc.get(f"/partstudios/{D}/e/{eid}/massproperties?massAsGroup=false").json()["bodies"]
    return [(parts.get(pid, pid), v["mass"][0], np.array(v["centroid"][:3]), np.array(v["inertia"][:9]).reshape(3, 3)) for pid, v in m.items() if v.get("hasMass")]
def xf(items, T):
    R, t = T[:3, :3], T[:3, 3]
    return [(n, m, R @ c + t, R @ Ic @ R.T) for n, m, c, Ic in items]
def combine(items):
    M = sum(m for _, m, _, _ in items); C = sum(m * c for _, m, c, _ in items) / M
    J = np.zeros((3, 3))
    for _, m, c, Ic in items:
        d = c - C; J += Ic + m * (np.dot(d, d) * np.eye(3) - np.outer(d, d))
    return M, C, J
# massproperties "inertia" is the centroidal tensor (verified 2026-11-19 on the RC-010 box: 2157.7 / 2157.7 / 3186.4 kg m2 = m/12 (b2 + c2))
kuka = xf(props("38180a2a9e5facb899a116fb"), UP)
links = {k: [] for k in range(7)}
for it in kuka:
    mm = re.search(r" - A(\d)", it[0]); links[int(mm.group(1)) if mm else 0].append(it)
links[0] += props(I["pedestalPs"]) + props(I["foundationPs"])
gon = xf(props(I["gondolaPs"]) + props(I["seatPs"]), TG)
links[6] += gon
man = manikins()
for s in (0, 1):
    pts = [(x[1], np.array(x[2:5])) for x in man if x[0] == s]; v = sum(p[0] for p in pts)
    c = sum(p[0] * p[1] for p in pts) / v; c = TG[:3, :3] @ c + TG[:3, 3]
    links[6].append((f"rider seat {s+1}", RIDER, c, np.diag([18.0, 18.0, 3.0]) * RIDER / 136.078))   # seated adult, ASSUMED radii of gyration
out = []
for k in range(7):
    M, C, J = combine(links[k]); out.append({"body": "BASE" if k == 0 else f"L{k}", "parts": len(links[k]), "mass_kg": M, "cg_m": C.tolist(), "inertia_kgm2_about_cg": J.tolist()})
    print(f"{out[-1]['body']:5s} parts {len(links[k]):4d} mass {M:9.2f} kg  CG {np.round(C, 3).tolist()}  Ixx,Iyy,Izz {np.round(np.diag(J), 2).tolist()}")
json.dump(out, open(f"{ROOT}/sim/mass_targets.json", "w"), indent=1)
