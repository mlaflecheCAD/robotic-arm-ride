"""RC-330 from the seat-station detail Part Studio: RC-331 / RC-332 (seat, restraint, lock 1, lock 2 sub-assemblies),
shared lock cover; parts welded to the backbone (FRAME) go into the RC-310 weldment. Re-runnable: stale instances are removed."""
import re, sys, time, urllib.parse as up; import rc, osapi, asmlib as al
I = [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]
M = rc.IDS["mfg"]; SP = rc.IDS["seatPs"]; GP = rc.IDS["gondolaPs"]
cats, nxt = {}, "/metadatacategory?limit=100"
while nxt:
    j = rc.get(nxt.replace("https://saas.onshape.com/api/v12", "").replace("/api/v12", "")).json()
    for c in j.get("items", []): cats[c["name"]] = c
    nxt = j.get("next")
def meta(eid, name=None, cat=None):
    props = []
    if name: props.append({"propertyId": "57f3fb8efa3416c06701d60d", "value": name})
    if cat: props.append({"propertyId": "57f3fb8efa3416c06701d625", "value": [cats[cat]]})
    rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"jsonType": "metadata-element", "properties": props})
def B(e): return f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{e}"
def clear(e):
    for f in rc.get(B(e) + "/features").json()["features"]: osapi.delete(B(e) + f"/features/featureid/{up.quote(f['featureId'], safe='')}")
    for i in rc.get(B(e)).json()["rootAssembly"]["instances"]: osapi.delete(B(e) + f"/instance/nodeid/{up.quote(i['id'], safe='')}")
def group(name):
    if name.startswith("Manikin"): return "MANIKIN"            # rider-fit reference geometry, never in the assemblies
    if "welded to the" in name: return "FRAME"
    if name.startswith("Seat lock housing cover"): return "COVER"
    m = re.match(r"(Seat|Restraint) (\d) - ", name)
    if m: return ("SEAT" if m.group(1) == "Seat" else "RESTRAINT"), int(m.group(2))
    m = re.match(r"Lock (\d) \(seat (\d)\) - ", name)
    if m: return "LOCK" + m.group(1), int(m.group(2))
    return "?"
parts = rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{SP}").json()
bins = {}
for p in parts:
    g = group(p["name"]); bins.setdefault(g if isinstance(g, str) else g, []).append(p["partId"])
print({str(k): len(v) for k, v in bins.items()})
bins.pop("MANIKIN", None)
assert "?" not in bins, [p["name"] for p in parts if group(p["name"]) == "?"]
subs = rc.IDS.get("rc330subs", {})
LABEL = {"SEAT": "Seat (molded FRP bucket + cushions)", "RESTRAINT": "Over-shoulder restraint (torque tube weldment, bearings, belt)",
         "LOCK1": "Lock 1 hydraulic lock cylinder unit", "LOCK2": "Lock 2 ratchet pawl unit"}
for n in (1, 2):
    for k, code in (("SEAT", 1), ("RESTRAINT", 2), ("LOCK1", 3), ("LOCK2", 4)):
        key = f"{n}{k}"; name = f"RC-33{n}-{code} {LABEL[k]}, seat {n}"
        if key not in subs: subs[key] = al.create(name)
        else: clear(subs[key])
        pids = bins.get((k, n), [])
        for s in range(0, len(pids), 80): al.insert(subs[key], SP, pids[s:s + 80], fixed=set(pids))
        meta(subs[key], name=name, cat="Assembly")
    key = f"{n}"; name = f"RC-33{n} Seat station {n} ({'left' if n == 1 else 'right'})"
    if key not in subs: subs[key] = al.create(name)
    else: clear(subs[key])
    g = [{"transform": I, "instances": [{"documentId": rc.DID, "workspaceId": rc.WID, "elementId": subs[f"{n}{k}"], "isAssembly": True, "isWholePartStudio": False, "isFixed": True}]} for k in ("SEAT", "RESTRAINT", "LOCK1", "LOCK2")]
    rc.post(B(subs[key]) + "/transformedinstances", json={"transformGroups": g}); meta(subs[key], name=name, cat="Assembly")
rc.save(rc330subs=subs)
# RC-330 = two stations + the shared cover
clear(M["RC-330"])
g = [{"transform": I, "instances": [{"documentId": rc.DID, "workspaceId": rc.WID, "elementId": subs[str(n)], "isAssembly": True, "isWholePartStudio": False, "isFixed": True}]} for n in (1, 2)]
rc.post(B(M["RC-330"]) + "/transformedinstances", json={"transformGroups": g})
al.insert(M["RC-330"], SP, bins.get("COVER", []), fixed=set(bins.get("COVER", [])))
meta(M["RC-330"], name="RC-330 Seats, over-shoulder restraints + restraint locks")
# RC-310: drop instances whose part no longer exists (old lock brackets), add the FRAME parts from the seat studio
gp = {p["partId"] for p in rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{GP}").json()}
inst = rc.get(B(M["RC-310"])).json()["rootAssembly"]["instances"]
stale = [i["id"] for i in inst if (i.get("elementId") == GP and i.get("partId") not in gp)]
have = {i.get("partId") for i in inst if i.get("elementId") == SP}
for nid in stale: osapi.delete(B(M["RC-310"]) + f"/instance/nodeid/{up.quote(nid, safe='')}")
add = [p for p in bins.get("FRAME", []) if p not in have]
if add: al.insert(M["RC-310"], SP, add, fixed=set(add))
print("RC-310 removed", len(stale), "added", len(add))
time.sleep(2)
for k in ("RC-000", "RC-300", "RC-310", "RC-330"):
    f = rc.get(B(M[k]) + "/features").json(); st = [f["featureStates"][x["featureId"]]["featureStatus"] for x in f["features"]]
    print(k, len(rc.get(B(M[k])).json()["rootAssembly"]["instances"]), "instances", {s: st.count(s) for s in set(st)})
