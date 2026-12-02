"""Concatenate fs2 sources -> push the Purchased & Fabricated studio; optional: update the Ride Gondola feature; 'dbg' runs it via namespace eval."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json; import rc, addfeat
D = f"{ROOT}/fs2/"
src = "".join(open(D + f).read() for f in ("10_kuka.fs", "20_gondola.fs", "30_pedestal.fs", "40_controls.fs", "50_foundation.fs"))
open(D + "arm_ride2.fs", "w").write(src)
eid = rc.IDS["fs2"]; E = rc.IDS["gondolaPs"]
mv = rc.get(f"/featurestudios/d/{rc.DID}/w/{rc.WID}/e/{eid}").json()
r = rc.post(f"/featurestudios/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"contents": src, "serializationVersion": mv["serializationVersion"], "sourceMicroversion": mv["sourceMicroversion"], "rejectMicroversionSkew": False})
print("push", r.status_code, len(src))
if "dbg" in sys.argv:
    f = rc.get(f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{E}/features").json()
    ns = next(x["namespace"] for x in f["features"] if x["featureType"] == "rideGondola")
    r = rc.fs_eval(E, 'function(context is Context, queries) { %s::rideGondola(context, makeId("dbg"), {}); return getVariable(context, "gondola").mass; }' % ns)
    print([(n.get("message"), [(t.get("line"), t.get("column")) for t in n.get("stackTrace", [])][:4]) for n in r.get("notices", []) if "not used" not in n.get("message", "")][:6])
    print(json.dumps(r.get("result"))[:200])
if "update" in sys.argv:
    import gondola_values as gv
    V = dict(gv.V); V["promptV2"] = "Greatly improve the seats (best comfort options); the shoulder bars need a latching mechanism - ensure they lock so a person cannot fall out."
    addfeat.use_studio(eid)
    print("update", addfeat.update(E, rc.IDS["gondolaFid"], "rideGondola", "Ride Gondola", V))
