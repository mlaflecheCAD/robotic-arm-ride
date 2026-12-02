"""Refresh RC-330 (seats, restraints, restraint locks) and add the welded lock brackets to RC-310 after a gondola change."""
import re, sys, time, urllib.parse as up; import rc, osapi, asmlib as al
M = rc.IDS["mfg"]; GP = rc.IDS["gondolaPs"]
parts = {p["partId"]: p["name"] for p in rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{GP}").json()}
def grp(n):
    if "Adapter flange" in n: return "RC-320"
    if "Capsule shell" in n: return "RC-340"
    if "welded to the" in n: return "RC-310"
    if re.search(r"Gondola - (Seat \d|Restraint \d|Seat lock housing)", n) or "restraint" in n.lower(): return "RC-330"
    return "RC-310"
want = {k: sorted(p for p, n in parts.items() if grp(n) == k) for k in ("RC-310", "RC-330", "RC-340")}
for k in ("RC-310", "RC-330", "RC-340"):
    B = f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{M[k]}"
    inst = rc.get(B).json()["rootAssembly"]["instances"]
    have = {i.get("partId"): i["id"] for i in inst}
    stale = [i["id"] for i in inst if i.get("partId") not in parts or grp(parts[i.get("partId")]) != k]
    for f in rc.get(B + "/features").json()["features"]:
        if stale: osapi.delete(B + f"/features/featureid/{up.quote(f['featureId'], safe='')}")
    for nid in stale: osapi.delete(B + f"/instance/nodeid/{up.quote(nid, safe='')}")
    add = [p for p in want[k] if p not in have]
    for s in range(0, len(add), 80): al.insert(M[k], GP, add[s:s + 80], fixed=set(add))
    if stale and k != "RC-340":
        time.sleep(2); inst = rc.get(B).json()["rootAssembly"]["instances"]
        al.add(M[k], al.group(M[k], f"{k} rigid", [[i["id"]] for i in inst]))
    print(k, "removed", len(stale), "added", len(add))
B = f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{M['RC-330']}"
rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{M['RC-330']}", json={"jsonType": "metadata-element", "properties": [{"propertyId": "57f3fb8efa3416c06701d60d", "value": "RC-330 Seats, over-shoulder restraints + restraint locks"}]})
