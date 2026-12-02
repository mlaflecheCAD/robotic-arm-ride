"""Clean rebuild of the control system assembly (incl. routing harness composites) and the top ride assembly."""
import sys, json, time, collections
import rc, asmlib as al
I = [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]
def ren(eid, nm): rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"jsonType": "metadata-element", "properties": [{"propertyId": "57f3fb8efa3416c06701d60d", "value": nm}]})
def ins_whole(A, eid, fixed, types=("PARTS", "COMPOSITE_PARTS")):
    inst = {"documentId": rc.DID, "workspaceId": rc.WID, "elementId": eid, "isAssembly": False, "isWholePartStudio": True, "includePartTypes": list(types)}
    if fixed: inst["isFixed"] = True
    return rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/transformedinstances", json={"transformGroups": [{"transform": I, "instances": [inst]}]}).status_code
cats, nxt = {}, "/metadatacategory?limit=100"
while nxt:
    j = rc.get(nxt.replace("https://saas.onshape.com/api/v12", "").replace("/api/v12", "")).json()
    for c in j.get("items", []): cats[c["name"]] = c
    nxt = j.get("next")
def cat(eid, c): rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"jsonType": "metadata-element", "properties": [{"propertyId": "57f3fb8efa3416c06701d625", "value": [cats[c]]}]})

E = rc.IDS["elec"]
oldC, oldR = E["asm"], rc.IDS["rideAsm"]
C = al.create("Ride Control System (wired)")
print("ctl insert", ins_whole(C, E["ps"], True)); time.sleep(3)
ci = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{C}").json()["rootAssembly"]["instances"]
print("ctl instances", len(ci), collections.Counter(i["type"] for i in ci), sum(1 for i in ci if i["name"].startswith("Harness")), "harness")
cat(C, "Assembly")
R = al.create("6-Axis Robotic Arm Ride")
print("ped", ins_whole(R, rc.IDS["pedestalPs"], True), "gon", ins_whole(R, rc.IDS["gondolaPs"], False))
subs = {int(k): v for k, v in rc.IDS["kukaLinkAsm"].items()}; mains = {int(k): v for k, v in rc.IDS["kukaMains"].items()}
g = [{"transform": I, "instances": [{"documentId": rc.DID, "workspaceId": rc.WID, "elementId": subs[k], "isAssembly": True, "isWholePartStudio": False}]} for k in range(7)]
g.append({"transform": I, "instances": [{"documentId": rc.DID, "workspaceId": rc.WID, "elementId": C, "isAssembly": True, "isWholePartStudio": False, "isFixed": True}]})
print("links + controls", rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{R}/transformedinstances", json={"transformGroups": g}).status_code); time.sleep(3)
d = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{R}").json()
root = d["rootAssembly"]["instances"]
byEl = {}
for i in root: byEl.setdefault(i["elementId"], []).append(i)
top = {k: byEl[subs[k]][0]["id"] for k in range(7)}
subInst = {i["partId"]: i["id"] for sa in d["subAssemblies"] for i in sa["instances"] if i.get("partId") in mains.values()}
path = {k: [top[k], subInst[mains[k]]] for k in range(7)}
ped = {i["name"].split(" <")[0]: i["id"] for i in byEl[rc.IDS["pedestalPs"]]}
gon = {i["name"].split(" <")[0]: i["id"] for i in byEl[rc.IDS["gondolaPs"]]}
KF, PF, GF = rc.IDS["kukaFid"], rc.IDS["pedestalFid"], rc.IDS["gondolaFid"]
mates = {}
mates["base"] = al.add(R, al.mate(R, "Robot base to pedestal", "FASTENED", al.q(None, None, f"{KF}.mcBase", path[0]), al.q(None, None, f"{PF}.mcSeat", [ped["Pedestal - Top plate (KUKA machine frame mounting)"]])))[0]
lim = {1: (-185, 185), 2: (-40, 110), 3: (-190, 54), 4: (-350, 350), 5: (-120, 120), 6: (-350, 350)}
for k in range(1, 7):
    mates[f"J{k}"] = al.add(R, al.mate(R, f"J{k} (A{k})", "REVOLUTE", al.q(None, None, f"{KF}.mcJ{k}s0", path[k-1]), al.q(None, None, f"{KF}.mcJ{k}s1", path[k]), (*lim[k], "deg")))[0]
mates["group"] = al.add(R, al.group(R, "Gondola weldment + shell", [[v] for v in gon.values()]))[0]
mates["EE"] = al.add(R, al.mate(R, "Gondola to tool flange", "FASTENED", al.q(None, None, f"{KF}.mcFlange", path[6]), al.q(None, None, f"{GF}.mcEE", [gon["Gondola - Adapter flange ISO 9409-1-200-11-M12 / 8 x M16"]])))[0]
cat(R, "Product Assembly")
ren(oldR, "zz delete - 6-Axis Robotic Arm Ride - realistic (v0.6)"); ren(oldC, "zz delete - Ride Control System (detailed)")
E["asm"] = C; rc.save(elec=E, rideAsm=R, rideMates=mates, ridePaths=path, ridePed=ped, rideGon=gon, rideAsmOld=oldR)
print("ride", R)
