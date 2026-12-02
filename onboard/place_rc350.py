from oh import *
import time, json, urllib.parse as up
MW = "7a0045c4fa1c9b73bff65e36"; PS = ids()["ps"]; A = ids()["rc350"]; RC300 = "28f777723435983ff1bf3186"
R2G = [0, -1, 0, 0,   1, 0, 0, -1.815,   0, 0, 1, -3.49,   0, 0, 0, 1]
parts = {p["name"]: p["partId"] for p in get(f"/parts/d/{DID}/w/{MW}/e/{PS}").json() if p["bodyType"] == "solid"}
want = [pid for n, pid in parts.items() if n.startswith(("W4", "W5", "XG-", "P-"))]
print(len(want), "parts")
inst = get(f"/assemblies/d/{DID}/w/{MW}/e/{A}").json()["rootAssembly"]["instances"]
if not inst:
    g = [{"transform": R2G, "instances": [{"documentId": DID, "workspaceId": MW, "elementId": PS, "partId": p, "isAssembly": False, "isWholePartStudio": False, "isFixed": True} for p in want]}]
    print("insert", post(f"/assemblies/d/{DID}/w/{MW}/e/{A}/transformedinstances", json={"transformGroups": g}).status_code)
    time.sleep(3)
ra = get(f"/assemblies/d/{DID}/w/{MW}/e/{A}").json()["rootAssembly"]
print("RC-350 instances", len(ra["instances"]), "fixed", sum(1 for o in ra["occurrences"] if o.get("fixed")))
# RC-350 into RC-300's rigid group
B = f"/assemblies/d/{DID}/w/{MW}/e/{RC300}"
top = get(B).json()["rootAssembly"]
occ = next(i["id"] for i in top["instances"] if i.get("elementId") == A)
feats = get(B + "/features").json()
g = next(f for f in feats["features"] if f["featureType"] == "mateGroup")
qs = g["parameters"][0]["queries"]
if not any(q.get("path") == [occ] for q in qs):
    qs.append({"btType": "BTMIndividualOccurrenceQuery-626", "path": [occ]})
    r = post(B + "/features/featureid/" + up.quote(g["featureId"], safe=""), json={"feature": g, "serializationVersion": feats["serializationVersion"], "sourceMicroversion": feats["sourceMicroversion"]})
    print("group", r.status_code, r.text[:300] if not r.ok else r.json().get("featureState"))
