"""Manufacturing assembly structure (RC-xxx) built from the Part Studios; top RC-000 with 2 fastened mates."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json, time; import rc, asmlib as al
I = [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]
G = json.load(open(f"{ROOT}/data/mfg_groups.json"))
cats, nxt = {}, "/metadatacategory?limit=100"
while nxt:
    j = rc.get(nxt.replace("https://saas.onshape.com/api/v12", "").replace("/api/v12", "")).json()
    for c in j.get("items", []): cats[c["name"]] = c
    nxt = j.get("next")
def meta(eid, name=None, cat=None):
    if name: rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"jsonType": "metadata-element", "properties": [{"propertyId": "57f3fb8efa3416c06701d60d", "value": name}]})
    if cat: rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"jsonType": "metadata-element", "properties": [{"propertyId": "57f3fb8efa3416c06701d625", "value": [cats[cat]]}]})
def sub(name, ps, pids):
    A = al.create(name)
    for s in range(0, len(pids), 80): al.insert(A, ps, pids[s:s + 80], fixed=set(pids))
    meta(A, cat="Assembly"); return A
def nest(name, children, cat="Assembly"):
    A = al.create(name)
    g = [{"transform": I, "instances": [{"documentId": rc.DID, "workspaceId": rc.WID, "elementId": e, "isAssembly": True, "isWholePartStudio": False, "isFixed": True}]} for e in children]
    rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/transformedinstances", json={"transformGroups": g})
    meta(A, cat=cat); return A
E = rc.IDS["elec"]["ps"]; GP = rc.IDS["gondolaPs"]; PP = rc.IDS["pedestalPs"]
CN = {"RC-410": "RC-410 A20 Ride control cabinet (wired)", "RC-420": "RC-420 A30 Operator console + HMI", "RC-430": "RC-430 A41 Platform E-stop station 1",
      "RC-431": "RC-431 A42 Platform E-stop station 2", "RC-440": "RC-440 A10 KUKA KR C5 controller + smartPAD (purchased)", "RC-450": "RC-450 B1 Exit gate + interlock",
      "RC-460": "RC-460 XR Robot base junction box", "RC-470": "RC-470 Cable trench (liner + covers)", "RC-480": "RC-480 Field cables", "RC-490": "RC-490 Site supply disconnect (by others)"}
ctl_subs = [sub(CN[k], E, G["ctl"][k]) for k in sorted(G["ctl"])]
rc400 = nest("RC-400 Ride control system", ctl_subs)
print("RC-400 done", len(ctl_subs))
# gondola
rc310 = sub("RC-310 Gondola weldment (S355)", GP, G["gon"]["RC-310"])
rc330 = sub("RC-330 Seats + over-shoulder restraints", GP, G["gon"]["RC-330"])
rc340 = sub("RC-340 Theme shell - space capsule (FRP)", GP, G["gon"]["RC-340"])
rc300 = nest("RC-300 Ride gondola", [rc310, rc330, rc340])
al.insert(rc300, GP, G["gon"]["RC-320"], fixed=set(G["gon"]["RC-320"]))      # machined adapter flange, own part at this level
# pedestal weldment
pp = [p["partId"] for p in rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{PP}").json()]
rc100 = sub("RC-100 Robot pedestal weldment (S355)", PP, pp)
# robot (purchased): existing KUKA assembly with J1-J6
rc200 = rc.IDS["kukaAsm"]; meta(rc200, name="RC-200 KUKA KR 600 R2830 F robot (purchased)")
# top
T = al.create("RC-000 6-Axis Robotic Arm Ride")
g = [{"transform": I, "instances": [dict({"documentId": rc.DID, "workspaceId": rc.WID, "elementId": e, "isAssembly": True, "isWholePartStudio": False}, **({"isFixed": True} if f else {}))]}
     for e, f in ((rc100, True), (rc200, False), (rc300, False), (rc400, True))]
print("top insert", rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{T}/transformedinstances", json={"transformGroups": g}).status_code); time.sleep(3)
d = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{T}").json()
top = {i["elementId"]: i["id"] for i in d["rootAssembly"]["instances"]}
def occ(parent_el, pred):
    for sa in d["subAssemblies"]:
        if sa["elementId"] == parent_el:
            for i in sa["instances"]:
                if pred(i): return i["id"]
mains = {int(k): v for k, v in rc.IDS["kukaMains"].items()}; subs = {int(k): v for k, v in rc.IDS["kukaLinkAsm"].items()}
r200 = top[rc200]
a0 = occ(rc200, lambda i: i.get("elementId") == subs[0]); a6 = occ(rc200, lambda i: i.get("elementId") == subs[6])
p0 = occ(subs[0], lambda i: i.get("partId") == mains[0]); p6 = occ(subs[6], lambda i: i.get("partId") == mains[6])
pedTop = occ(rc100, lambda i: i["name"].startswith("Pedestal - Top plate"))
adapter = occ(rc300, lambda i: i["name"].startswith("Gondola - Adapter flange"))
KF, PF, GF = rc.IDS["kukaFid"], rc.IDS["pedestalFid"], rc.IDS["gondolaFid"]
m1 = al.add(T, al.mate(T, "RC-200 robot base to RC-100 pedestal (8 x M24, 2 pins)", "FASTENED", al.q(None, None, f"{KF}.mcBase", [r200, a0, p0]), al.q(None, None, f"{PF}.mcSeat", [top[rc100], pedTop])))
m2 = al.add(T, al.mate(T, "RC-300 gondola to robot flange (11 x M12)", "FASTENED", al.q(None, None, f"{KF}.mcFlange", [r200, a6, p6]), al.q(None, None, f"{GF}.mcEE", [top[rc300], adapter])))
meta(T, cat="Product Assembly")
for old, nm in ((rc.IDS["rideAsm"], "zz delete - 6-Axis Robotic Arm Ride (v0.8 flat)"), (rc.IDS["elec"]["asm"], "zz delete - Ride Control System (wired, flat)")):
    meta(old, name=nm)
rc.save(mfg={"RC-000": T, "RC-100": rc100, "RC-200": rc200, "RC-300": rc300, "RC-310": rc310, "RC-330": rc330, "RC-340": rc340, "RC-400": rc400,
             **{k: e for k, e in zip(sorted(G["ctl"]), ctl_subs)}}, rideAsm=T)
print("RC-000", T)
