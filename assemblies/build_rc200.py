"""RC-200 robot assembly with the A0 base-frame PARTS fixed at its root (a fixed sub-assembly instance is ignored by REST)."""
import sys, json, time; import rc, asmlib as al, fk
I = [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]
PS = rc.IDS["kuka"]["KR600_R2830"]; KF = rc.IDS["kukaFid"]
subs = {int(k): v for k, v in rc.IDS["kukaLinkAsm"].items()}; mains = {int(k): v for k, v in rc.IDS["kukaMains"].items()}
a0parts = [i["partId"] for i in rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{subs[0]}").json()["rootAssembly"]["instances"]]
A = al.create("RC-200 KUKA KR 600 R2830 F robot (purchased)")
for s in range(0, len(a0parts), 80): al.insert(A, PS, a0parts[s:s + 80], fixed=set(a0parts))
g = [{"transform": I, "instances": [{"documentId": rc.DID, "workspaceId": rc.WID, "elementId": subs[k], "isAssembly": True, "isWholePartStudio": False}]} for k in range(1, 7)]
rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/transformedinstances", json={"transformGroups": g}); time.sleep(3)
d = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}").json()
root = d["rootAssembly"]["instances"]
p0 = next(i["id"] for i in root if i.get("partId") == mains[0])
al.add(A, al.group(A, "A0 base frame rigid", [[i["id"]] for i in root if i["type"] == "Part"]))
top = {i["elementId"]: i["id"] for i in root if i["type"] == "Assembly"}
subInst = {i["partId"]: i["id"] for sa in d["subAssemblies"] for i in sa["instances"] if i.get("partId") in mains.values()}
path = {0: [p0], **{k: [top[subs[k]], subInst[mains[k]]] for k in range(1, 7)}}
lims = fk.mate_limits(); mates = {}
for k in range(1, 7):
    mates[f"J{k}"] = al.add(A, al.mate(A, f"J{k} (A{k})", "REVOLUTE", al.q(None, None, f"{KF}.mcJ{k}s0", path[k - 1]), al.q(None, None, f"{KF}.mcJ{k}s1", path[k]), (*lims[k - 1], "deg")))[0]
cats, nxt = {}, "/metadatacategory?limit=100"
while nxt:
    j = rc.get(nxt.replace("https://saas.onshape.com/api/v12", "").replace("/api/v12", "")).json()
    for c in j.get("items", []): cats[c["name"]] = c
    nxt = j.get("next")
rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{A}", json={"jsonType": "metadata-element", "properties": [{"propertyId": "57f3fb8efa3416c06701d625", "value": [cats["Purchased (COTS)"] if False else cats["Assembly"]]}]})
old = rc.IDS["kukaAsm"]
rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{old}", json={"jsonType": "metadata-element", "properties": [{"propertyId": "57f3fb8efa3416c06701d60d", "value": "zz delete - KUKA robot asm (floating base)"}]})
M = rc.IDS["mfg"]; M["RC-200"] = A
rc.save(kukaAsm=A, kukaMates=mates, kukaPaths={str(k): v for k, v in path.items()}, mfg=M)
print("RC-200", A)
