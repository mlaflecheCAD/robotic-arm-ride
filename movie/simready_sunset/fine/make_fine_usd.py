"""Write fine-tessellation visual USDs per RC-SIM link (world/ride frame = link rest frame, rest transforms are identity).
Fixes for the sunset movie: the stray ring in BASE (a KUKA cable ring on the A3 axis, grouped into the fixed body in RC-SIM) moves to L2;
L6 splits into 'shell' (gondola outer skin, made translucent in the stage) and 'body'."""
import numpy as np
from pxr import Usd, UsdGeom, Sdf, Vt, Gf
LID = {"BASE": "_M2B77Icx0sXtqCiu2", "L1": "_MAOG461DA_ORkWs_H", "L2": "_MjYQfGwkfNAnojh5a", "L3": "_MlthDLMRoKlI_UMqA",
       "L4": "_M93iLl1d0V_6DyixK", "L5": "_M5h7IDmsrFKJHxawc", "L6": "_MsMhgga_e2X7lwbjK"}
D = {k: dict(np.load(f"link_{k}.npz")) for k in LID}
def sub(d, keep):                              # keep = per-vertex bool; faces whose first vertex is kept
    fk = keep[d["F"][:, 0]]; F = d["F"][fk]; used = np.unique(F); remap = -np.ones(len(d["V"]), np.int64); remap[used] = np.arange(len(used))
    return {"V": d["V"][used], "N": d["N"][used], "F": remap[F]}
def ring_mask(d): return d["comp"] == [r for r in np.unique(d["comp"]) if d["V"][d["comp"] == r][:, 2].min() > 3.0][0]
rm = ring_mask(D["BASE"]); RING = sub(D["BASE"], rm)
PARTS = {"BASE": {"body": sub(D["BASE"], ~rm)}, "L2": {"body": sub(D["L2"], np.ones(len(D["L2"]["V"]), bool)), "ring": RING}}
sizes = {r: np.ptp(D["L6"]["V"][D["L6"]["comp"] == r], 0).max() for r in np.unique(D["L6"]["comp"])}
shell = max(sizes, key=sizes.get); sm = D["L6"]["comp"] == shell
PARTS["L6"] = {"body": sub(D["L6"], ~sm), "shell": sub(D["L6"], sm)}
for k in ("L1", "L3", "L4", "L5"): PARTS[k] = {"body": sub(D[k], np.ones(len(D[k]["V"]), bool))}
for k, parts in PARTS.items():
    st = Usd.Stage.CreateNew(f"fine_{k}.usdc"); UsdGeom.SetStageUpAxis(st, "Z"); UsdGeom.SetStageMetersPerUnit(st, 1.0)
    root = UsdGeom.Xform.Define(st, "/fine"); st.SetDefaultPrim(root.GetPrim())
    for nm, p in parts.items():
        m = UsdGeom.Mesh.Define(st, f"/fine/{nm}")
        m.CreatePointsAttr(Vt.Vec3fArray.FromNumpy(p["V"].astype(np.float32)))
        m.CreateFaceVertexCountsAttr(Vt.IntArray.FromNumpy(np.full(len(p["F"]), 3, np.int32)))
        m.CreateFaceVertexIndicesAttr(Vt.IntArray.FromNumpy(p["F"].ravel().astype(np.int32)))
        m.CreateNormalsAttr(Vt.Vec3fArray.FromNumpy(p["N"].astype(np.float32))); m.SetNormalsInterpolation(UsdGeom.Tokens.vertex)
        m.CreateSubdivisionSchemeAttr(UsdGeom.Tokens.none); m.CreateDoubleSidedAttr(nm == "shell")
        lo, hi = p["V"].min(0), p["V"].max(0); m.CreateExtentAttr([Gf.Vec3f(*map(float, lo)), Gf.Vec3f(*map(float, hi))])
        print(k, nm, "tris", len(p["F"]))
    st.GetRootLayer().Save()
