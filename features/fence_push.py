"""Push fs2/60_fence.fs to the RC-500 feature studio and run the feature through a namespace eval (prints errors)."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json; import rc
eid = rc.IDS["fenceFs"]; E = rc.IDS["fencePs"]
mv = rc.get(f"/featurestudios/d/{rc.DID}/w/{rc.WID}/e/{eid}").json()
r = rc.post(f"/featurestudios/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"contents": open(f"{ROOT}/fs2/60_fence.fs").read(), "serializationVersion": mv["serializationVersion"], "sourceMicroversion": mv["sourceMicroversion"], "rejectMicroversionSkew": False})
print("push", r.status_code)
f = rc.get(f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{E}/features").json()
x = next(x for x in f["features"] if x["featureType"] == "rideSafetyFence")
print("feature state", f["featureStates"][x["featureId"]]["featureStatus"])
if len(sys.argv) > 1:
    s = 'function(context is Context, queries) { %s::rideSafetyFence(context, makeId("dbg"), {}); return getVariable(context, "fence"); }' % x["namespace"]
    r = rc.fs_eval(E, s)
    print([(n.get("message"), [(t.get("line"), t.get("column")) for t in n.get("stackTrace", [])][:4]) for n in r.get("notices", [])][:6])
    print(json.dumps(r.get("result"))[:600])
