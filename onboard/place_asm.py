"""Put the routed onboard harness into the product structure (Main):
RC-350 = seat-cable harness composite in the gondola frame, inserted fixed in RC-300 (moves with the gondola)."""
from oh import *
import time
MW = "7a0045c4fa1c9b73bff65e36"
PS = ids()["ps"]
RC300 = "28f777723435983ff1bf3186"
parts = {p["name"]: p["partId"] for p in get(f"/parts/d/{DID}/w/{MW}/e/{PS}").json() if p["bodyType"] == "composite"}
print(parts)
HARN = next(v for k, v in parts.items() if k.startswith("Harness:"))
R2G = [0, -1, 0, 0,   1, 0, 0, -1.815,   0, 0, 1, -3.49,   0, 0, 0, 1]   # ride frame (HOME) -> gondola studio frame
d = ids()
if "rc350" not in d:
    r = post(f"/assemblies/d/{DID}/w/{MW}", json={"name": "RC-350 Gondola onboard harness (XG + seat cables W41-W54)"}); r.raise_for_status()
    d = save(rc350=r.json()["id"])
    g = [{"transform": R2G, "instances": [{"documentId": DID, "workspaceId": MW, "elementId": PS, "partId": HARN, "isAssembly": False, "isWholePartStudio": False, "isFixed": True}]}]
    print("insert harness", post(f"/assemblies/d/{DID}/w/{MW}/e/{d['rc350']}/transformedinstances", json={"transformGroups": g}).status_code)
    time.sleep(2)
    g = [{"transform": [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1], "instances": [{"documentId": DID, "workspaceId": MW, "elementId": d["rc350"], "isAssembly": True, "isWholePartStudio": False, "isFixed": True}]}]
    print("insert RC-350 in RC-300", post(f"/assemblies/d/{DID}/w/{MW}/e/{RC300}/transformedinstances", json={"transformGroups": g}).status_code)
a = get(f"/assemblies/d/{DID}/w/{MW}/e/{RC300}").json()["rootAssembly"]
for o in a["occurrences"]:
    if len(o["path"]) == 1: print(o["path"], o.get("fixed"))
for i in a["instances"]: print(i["name"][:60])
