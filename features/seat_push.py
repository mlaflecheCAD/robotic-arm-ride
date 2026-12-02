"""Push fs2/70_seat_station.fs to the RC-330 seat-station feature studio; 'dbg' runs station 1 through a namespace eval in the seat PS."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json; import rc
eid = rc.IDS["seatFs"]; E = rc.IDS["seatPs"]
mv = rc.get(f"/featurestudios/d/{rc.DID}/w/{rc.WID}/e/{eid}").json()
r = rc.post(f"/featurestudios/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"contents": open(f"{ROOT}/fs2/70_seat_station.fs").read(), "serializationVersion": mv["serializationVersion"], "sourceMicroversion": mv["sourceMicroversion"], "rejectMicroversionSkew": False})
sp = rc.get(f"/featurestudios/d/{rc.DID}/w/{rc.WID}/e/{eid}/featurespecs").json().get("featureSpecs", [])
print("push", r.status_code, [x["featureType"] for x in sp])
if "dbg" in sys.argv:
    f = rc.get(f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{E}/features").json()
    ns = next(x["namespace"] for x in f["features"] if x["featureType"] == "rideSeatStation")
    seat = sys.argv[sys.argv.index("dbg") + 1] if len(sys.argv) > sys.argv.index("dbg") + 1 else "1"
    s = 'function(context is Context, queries) { %s::rideSeatStation(context, makeId("dbg"), {"seatNo": %s}); const v = getVariable(context, "seatStation%s"); return [v.mass, v.parts, v.fails, v.notes]; }' % (ns, seat, seat)
    r = rc.fs_eval(E, s)
    print([(n.get("message"), [(t.get("line"), t.get("column")) for t in n.get("stackTrace", [])][:4]) for n in r.get("notices", []) if "not used" not in n.get("message", "")][:6])
    def val(x):
        if isinstance(x, dict) and "value" in x: return val(x["value"])
        if isinstance(x, list): return [val(i) for i in x]
        return x
    print(val(r.get("result")))
