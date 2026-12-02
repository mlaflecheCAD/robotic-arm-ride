"""RC-000 top: fixed RC-010 foundation part + RC-100 / RC-200 / RC-300 / RC-400 sub-assemblies, 4 fastened mates."""
import sys, time; import rc, asmlib as al
I = [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]
M = rc.IDS["mfg"]
def meta(eid, **kw):
    for pid, v in kw.items(): rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"jsonType": "metadata-element", "properties": [{"propertyId": pid, "value": v}]})
meta(M["RC-000"], **{"57f3fb8efa3416c06701d60d": "zz delete - RC-000 (floating robot base)"})
T = al.create("RC-000 6-Axis Robotic Arm Ride")
FP = rc.IDS["foundationPs"]; fpid = rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{FP}").json()[0]["partId"]
al.insert(T, FP, [fpid], fixed={fpid})
g = [{"transform": I, "instances": [{"documentId": rc.DID, "workspaceId": rc.WID, "elementId": M[k], "isAssembly": True, "isWholePartStudio": False}]} for k in ("RC-100", "RC-200", "RC-300", "RC-400")]
rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{T}/transformedinstances", json={"transformGroups": g}); time.sleep(3)
d = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{T}").json()
root = d["rootAssembly"]["instances"]; top = {i["elementId"]: i["id"] for i in root}
def occ(parent_el, pred):
    for sa in d["subAssemblies"]:
        if sa["elementId"] == parent_el:
            for i in sa["instances"]:
                if pred(i): return i["id"]
mains = {int(k): v for k, v in rc.IDS["kukaMains"].items()}; subs = {int(k): v for k, v in rc.IDS["kukaLinkAsm"].items()}
p0 = occ(M["RC-200"], lambda i: i.get("partId") == mains[0])
a6 = occ(M["RC-200"], lambda i: i.get("elementId") == subs[6]); p6 = occ(subs[6], lambda i: i.get("partId") == mains[6])
pedTop = occ(M["RC-100"], lambda i: i["name"].startswith("Pedestal - Top plate")); pedBase = occ(M["RC-100"], lambda i: i["name"].startswith("Pedestal - Base plate"))
adapter = occ(M["RC-300"], lambda i: i["name"].startswith("Gondola - Adapter flange"))
r470 = occ(M["RC-400"], lambda i: i.get("elementId") == M["RC-470"])
liners = [i["id"] for sa in d["subAssemblies"] if sa["elementId"] == M["RC-470"] for i in sa["instances"] if i["name"].startswith("Cable trench liner")]
fnd = next(i["id"] for i in root if i["type"] == "Part")
KF, PF, GF, FF, CF = rc.IDS["kukaFid"], rc.IDS["pedestalFid"], rc.IDS["gondolaFid"], rc.IDS["foundationFid"], rc.IDS["elec"]["panelsFid"]
o = al.q(None, None, f"{FF}.mc", [fnd])
al.add(T, al.mate(T, "RC-100 pedestal on RC-010 foundation (8 x M36 anchors)", "FASTENED", al.q(None, None, f"{PF}.mcFloor", [top[M["RC-100"]], pedBase]), o))
for lid in liners:
    fid, st = al.add(T, al.mate(T, "RC-400 control system to site origin", "FASTENED", al.q(None, None, f"{CF}.field.mcOrigin", [top[M["RC-400"]], r470, lid]), o))
    if st == "OK": break
al.add(T, al.mate(T, "RC-200 robot base to RC-100 pedestal (8 x M24, 2 pins)", "FASTENED", al.q(None, None, f"{KF}.mcBase", [top[M["RC-200"]], p0]), al.q(None, None, f"{PF}.mcSeat", [top[M["RC-100"]], pedTop])))
al.add(T, al.mate(T, "RC-300 gondola to robot flange (11 x M12)", "FASTENED", al.q(None, None, f"{KF}.mcFlange", [top[M["RC-200"]], a6, p6]), al.q(None, None, f"{GF}.mcEE", [top[M["RC-300"]], adapter])))
cats, nxt = {}, "/metadatacategory?limit=100"
while nxt:
    j = rc.get(nxt.replace("https://saas.onshape.com/api/v12", "").replace("/api/v12", "")).json()
    for c in j.get("items", []): cats[c["name"]] = c
    nxt = j.get("next")
meta(T, **{"57f3fb8efa3416c06701d625": [cats["Product Assembly"]]})
M["RC-000"] = T; rc.save(mfg=M, rideAsm=T); print("RC-000", T)
