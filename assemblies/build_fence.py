"""RC-500 safety fence: required space from the ride program (gondola box swept through ride_program.json) -> Ride Safety Fence feature."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json, numpy as np
import rc, addfeat, fk
sys.path.insert(0, f"{ROOT}/elec"); import field

def envelope():
    """Plan extents of the gondola bounding box (in the EE connector frame) over the ride program, joint-interpolated."""
    P = json.load(open(f"{ROOT}/data/ride_program.json"))
    seq = [s["kuka"] for s in P] + [P[0]["kuka"]]
    Mc = np.column_stack([(0, 0, -1), (0, 1, 0), (1, 0, 0)])              # EE connector axes in the mastering pose
    lo, hi = np.array(GBOX[0]), np.array(GBOX[1])
    C = np.array([[(lo, hi)[i][0], (lo, hi)[j][1], (lo, hi)[k][2]] for i in (0, 1) for j in (0, 1) for k in (0, 1)])
    pts = []
    for a, b in zip(seq, seq[1:]):
        for t in np.linspace(0, 1, 80):
            m = fk.mate_from_kuka([(1 - t) * x + t * y for x, y in zip(a, b)]); R, tr = np.eye(3), np.zeros(3)
            for j in range(6):
                p = np.array(fk.AX[j][0], float) + [0, 0, fk.H]; Rk = fk.rot(fk.AX[j][1], np.radians(fk.SIGN[j] * m[j])); R, tr = R @ Rk, R @ (p - Rk @ p) + tr
            f = R @ np.array([1.815, 0, 2.29 + fk.H]) + tr
            pts += [f + R @ (Mc @ c) for c in C]
    A = np.array(pts)
    return A[:, 0].min(), A[:, 0].max(), A[:, 1].min(), A[:, 1].max(), A[:, 2].max()

def gondola_box():
    s = '''function(context is Context, queries){ const cs=evMateConnector(context,{"mateConnector":qCreatedBy(makeId("%s")+"mcEE", EntityType.BODY)});
      const b=evBox3d(context,{"topology":qAllModifiableSolidBodies(),"cSys":cs,"tight":true}); return [b.minCorner/meter, b.maxCorner/meter]; }''' % rc.IDS["gondolaFid"]
    v = rc.fs_eval(rc.IDS["gondolaPs"], s)["result"]["value"]
    return [[c["value"] for c in corner["value"]] for corner in v]

SIDE = {"KRC5": "S", "CAB": "S", "CON": "W", "ES1": "E", "ES2": "E"}     # side the operator stands on
GROUPS = {"KRC5": ("A10.",), "CAB": ("Enclosure 78.74",), "CON": ("Enclosure 24x20", "A30.", "A31"), "ES1": ("ES1.",), "ES2": ("ES2.",)}   # gate interlocks sit on the fence by design

def footprints():
    """Plan footprint of each control station from the detailed control-system Part Studio (union of its part boxes)."""
    import urllib.parse as up
    ps = rc.IDS["elec"]["ps"]; out = {}
    for p in rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{ps}").json():
        for k, pre in GROUPS.items():
            if not p["name"].startswith(pre): continue
            if k == "ES1" or k == "ES2" or p["name"].startswith("Enclosure 16x12"): pass
            b = rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{ps}/partid/{up.quote(p['partId'], safe='')}/boundingboxes").json()
            o = out.get(k, [9, 9, -9, -9]); out[k] = [min(o[0], b["lowX"]), min(o[1], b["lowY"]), max(o[2], b["highX"]), max(o[3], b["highY"])]
        if p["name"].startswith("Enclosure 16x12"):          # E-stop boxes: assign by side of the ride
            b = rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{ps}/partid/{up.quote(p['partId'], safe='')}/boundingboxes").json()
            k = "ES1" if b["lowY"] < 0 else "ES2"; o = out.get(k, [9, 9, -9, -9])
            out[k] = [min(o[0], b["lowX"]), min(o[1], b["lowY"]), max(o[2], b["highX"]), max(o[3], b["highY"])]
    return out

if __name__ == "__main__":
    infill = sys.argv[1] if len(sys.argv) > 1 else "MESH"
    GBOX = gondola_box()
    x0, x1, y0, y1, ztop = envelope()
    print("gondola box", np.round(GBOX, 3).tolist(), "-> required space X %.2f..%.2f Y %.2f..%.2f top %.2f" % (x0, x1, y0, y1, ztop))
    ctl = "; ".join(f"{k} {fp[0]:.3f} {fp[1]:.3f} {fp[2]:.3f} {fp[3]:.3f} {SIDE[k]}" for k, fp in footprints().items())
    addfeat.use_studio(rc.IDS["fenceFs"])
    V = {"envXmin": f"{x0:.3f} m", "envXmax": f"{x1:.3f} m", "envYmin": f"{y0:.3f} m", "envYmax": f"{y1:.3f} m", "envTop": f"{ztop:.3f} m", "riderReach": "0.8 m",
         "infill": infill, "meshDisplay": "CURVES", "meshOpening": "40 mm", "wireDia": "3 mm", "sheetThk": "6 mm",
         "fenceHeight": "2 m", "floorGap": "150 mm", "reachOver": "0.6 m", "maxPanel": "1.5 m", "sizeStep": "0.1 m",
         "postSize": "60 mm", "postWall": "2.5 mm", "basePlate": "150 mm", "baseThk": "10 mm", "anchorHole": "14 mm",
         "frameTube": "20 mm", "frameWall": "1.5 mm", "postGap": "10 mm",
         "gate1Side": "NORTH", "gate1Pos": "3.3 m", "gate1Width": "1 m", "gate2": True, "gate2Side": "SOUTH", "gate2Pos": "3.3 m", "gate2Width": "1 m",
         "controls": ctl, "stationMargin": "0.4 m", "workClear": "0.9 m", "doMbd": True,
         "promptSummary": "RC-500 perimeter safety fence per ISO 10218-2 / ISO 13857 / ISO 14120, auto-sized from the ride's required space, mesh (wires as curves) or plexiglass / polycarbonate, interlocked gates, control stations checked for access.",
         "promptV1": "Add safety fencing around the design per standard; the wires can just be curves if that makes performance better; there should be a plexiglass option too; it should auto size based on the space required and ensure a door is available and controls are accessible."}
    E = rc.IDS["fencePs"]
    if "fenceFid" in rc.IDS:
        st = addfeat.update(E, rc.IDS["fenceFid"], "rideSafetyFence", "RC-500 Safety Fence", V); print("update", st)
    else:
        fid, st = addfeat.add(E, "rideSafetyFence", "RC-500 Safety Fence", V); rc.save(fenceFid=fid); print("add", fid, st)
    # publish the fence line + gate latch posts for the control-system layout (elec/field.py keeps every station outside)
    r = rc.fs_eval(E, 'function(context is Context, queries){ const f=getVariable(context,"fence"); return [f.x0, f.x1, f.y0, f.y1, f.gates]; }')
    def val(x):
        if isinstance(x, dict) and "value" in x: return val(x["value"])
        if isinstance(x, list): return [val(i) for i in x]
        return x
    x0, x1, y0, y1, gates = val(r["result"])
    G = []
    for g in gates:                                  # [label, side, cx, cy, leaf]: latch post = leaf end (north: -x side, south: +x side)
        side = 1 if g[1] == "North" else -1
        G.append({"label": g[0], "side": g[1], "cx": g[2], "cy": g[3], "latch": [g[2] - side * (g[4] / 2 + 0.01 + 0.03), g[3]]})
    json.dump({"x0": x0, "x1": x1, "y0": y0, "y1": y1, "gates": G}, open(f"{ROOT}/data/fence_extents.json", "w"), indent=1)
    print("fence extents", round(x0, 2), round(x1, 2), round(y0, 2), round(y1, 2), [(x["label"], [round(v, 2) for v in x["latch"]]) for x in G])
