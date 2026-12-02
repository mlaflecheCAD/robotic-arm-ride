"""2026-10-13: the RC-33n detail sub-assemblies had EVERY part fixed (no REST call can unfix an occurrence).
Keep the stationary parts fixed (the reference) and re-insert only the moving parts, unfixed, at the same
(identity) transform; then build_seat_mates.py re-points the groups and mates.  usage: reinsert_moving.py 1|2 [--dry]"""
import re, sys, time
import rc
from build_seat_mates import eid, insts

MOVING = {"2": r"restraint weldment|Shoulder yoke pad|Lap bar pad|crotch belt|Belt buckle",
          "3": r"^(?!.*(x 48, base|Split pin ISO 1234 3\.2 x 32, base|Sensor B|Hex lock nut))",
          "4": r"Ratchet sector|Pawl [AB], 42CrMo4|plunger rod|Link pin"}
n = sys.argv[1]; DRY = "--dry" in sys.argv
for k, pat in MOVING.items():
    A = eid(f"RC-33{n}-{k}")
    d = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}").json()
    old = [i for i in d["rootAssembly"]["instances"] if re.search(pat, i["name"])]
    fixed = {o["path"][0] for o in d["rootAssembly"]["occurrences"] if o["fixed"]}
    old = [i for i in old if i["id"] in fixed]          # already re-inserted ones are unfixed: skip
    print(f"RC-33{n}-{k}: {len(old)} moving parts to re-insert unfixed")
    for i in old:
        print("   ", i["name"][:90])
    if DRY or not old:
        continue
    I = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]
    groups = [{"transform": I, "instances": [{"documentId": rc.DID, "workspaceId": rc.WID, "elementId": i["elementId"],
               "partId": i["partId"], "isAssembly": False, "isWholePartStudio": False}]} for i in old]
    r = rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/transformedinstances", json={"transformGroups": groups})
    time.sleep(2)
    after = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}").json()["rootAssembly"]["instances"]
    new = [i for i in after if i["id"] not in {x["id"] for x in d["rootAssembly"]["instances"]}]
    print(f"   insert {r.status_code}: {len(new)} new instances")
    if len(new) != len(old) or sorted(i["partId"] for i in new) != sorted(i["partId"] for i in old):
        raise SystemExit("   new instances don't match the old set - NOT deleting the old ones")
    m = rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/modify", json={"deleteInstances": [i["id"] for i in old], "editDescription": "unfix moving parts"})
    print(f"   delete old fixed copies {m.status_code}")
