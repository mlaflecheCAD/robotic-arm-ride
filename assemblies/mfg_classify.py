"""Sort gondola and control-system parts into manufacturing subassemblies (by name + body centroid)."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import re, sys, json, collections; import rc
def un(v):
    if isinstance(v, dict):
        if isinstance(v.get("value"), list): return [un(x) for x in v["value"]]
        return v.get("value")
    return v
def bodies(ps):
    j = rc.fs_eval(ps, '''function(context, queries) { var o = [];
      for (var b in evaluateQuery(context, qBodyType(qEverything(EntityType.BODY), BodyType.SOLID))) {
        var n = ""; try silent { n = getProperty(context, {"entity": b, "propertyType": PropertyType.NAME}); }
        const bx = evBox3d(context, {"topology": b, "tight": false});
        const c = (bx.minCorner + bx.maxCorner) / 2 / meter;
        o = append(o, [transientQueriesToStrings(b), n, c[0], c[1], c[2]]); }
      return o; }''')
    return un(j["result"])
parts = {p["partId"]: p["name"] for p in rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{rc.IDS['elec']['ps']}").json()}
inbox = lambda c, lo, hi, m=0.05: all(lo[i] - m <= c[i] <= hi[i] + m for i in range(3))
BOX = {"RC-410": ((-6.5, -4.5, 0.0), (-5.3, -4.0, 2.15)), "RC-420": ((-5.81, 2.79, 0.92), (-5.6, 3.3, 1.55)),
       "RC-430": ((4.49, -2.51, 0.85), (4.65, -2.20, 1.27)), "RC-431": ((4.49, 2.49, 0.85), (4.65, 2.80, 1.27))}
ctl = collections.defaultdict(list)
for pid, n, x, y, z in bodies(rc.IDS["elec"]["ps"]):
    if pid not in parts: continue          # constituents of composites etc.
    n = parts[pid]; c = (x, y, z)
    if n.startswith("Control room wall"): g = None
    elif n.startswith(("A10", "A11")): g = "RC-440"
    elif n.startswith("B1"): g = "RC-450"
    elif n.startswith("XR"): g = "RC-460"
    elif n.startswith("Cable trench"): g = "RC-470"
    elif n.startswith("SITE"): g = "RC-490"
    elif n.startswith(("A30.", "A31")): g = "RC-420"
    elif n.startswith("ES1."): g = "RC-430"
    elif n.startswith("ES2."): g = "RC-431"
    elif n.startswith("A20.1"): g = "RC-410"
    else:
        g = next((k for k, (lo, hi) in BOX.items() if inbox(c, lo, hi)), "RC-480")
    if g: ctl[g].append(pid)
print({k: len(v) for k, v in sorted(ctl.items())})
gparts = {p["partId"]: p["name"] for p in rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{rc.IDS['gondolaPs']}").json()}
gon = collections.defaultdict(list)
for pid, n in gparts.items():
    if "Adapter flange" in n: g = "RC-320"
    elif "welded to the" in n: g = "RC-310"                                     # lock brackets welded to the backbone
    elif re.search(r"Gondola - (Seat \d|Restraint \d|Seat lock housing)", n) or "restraint" in n.lower(): g = "RC-330"
    elif "Capsule shell" in n: g = "RC-340"
    else: g = "RC-310"
    gon[g].append(pid)
print({k: [gparts[p][10:40] for p in v][:4] for k, v in gon.items()})
json.dump({"ctl": ctl, "gon": gon}, open(f"{ROOT}/data/mfg_groups.json", "w"), indent=1)
