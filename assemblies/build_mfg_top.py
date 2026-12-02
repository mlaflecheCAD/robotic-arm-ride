"""Rebuild RC-400 (control subassemblies) and RC-000 top with the fixed foundation; keeps RC-100 / RC-200 / RC-300."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json, time; import rc, asmlib as al
exec(open(f"{ROOT}/assemblies/build_mfg_asm.py").read().split("E = rc.IDS")[0])   # helpers: I, G, meta, sub, nest
M = rc.IDS["mfg"]; E = rc.IDS["elec"]["ps"]
old = {k: v for k, v in M.items() if k.startswith("RC-4") or k == "RC-000"}
CN = {"RC-410": "RC-410 A20 Ride control cabinet (wired)", "RC-420": "RC-420 A30 Operator console + HMI", "RC-430": "RC-430 A41 Platform E-stop station 1",
      "RC-431": "RC-431 A42 Platform E-stop station 2", "RC-440": "RC-440 A10 KUKA KR C5 controller + smartPAD (purchased)", "RC-450": "RC-450 B1 Exit gate + interlock",
      "RC-460": "RC-460 XR Robot base junction box", "RC-470": "RC-470 Cable trench (liner + covers)", "RC-480": "RC-480 Field cables", "RC-490": "RC-490 Site supply disconnect (by others)"}
for k, e in old.items(): meta(e, name=f"zz delete - {k} (stale part ids)")
ctl = {k: sub(CN[k], E, G["ctl"][k]) for k in sorted(G["ctl"])}
rc400 = nest("RC-400 Ride control system", list(ctl.values()))
T = al.create("RC-000 6-Axis Robotic Arm Ride")
FP = rc.IDS["foundationPs"]
fpid = rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{FP}").json()[0]["partId"]
al.insert(T, FP, [fpid], fixed={fpid})
g = [{"transform": I, "instances": [{"documentId": rc.DID, "workspaceId": rc.WID, "elementId": e, "isAssembly": True, "isWholePartStudio": False}]}
     for e in (M["RC-100"], M["RC-200"], M["RC-300"], rc400)]
print("top insert", rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{T}/transformedinstances", json={"transformGroups": g}).status_code); time.sleep(3)
d = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{T}").json()
top = {i["elementId"]: i["id"] for i in d["rootAssembly"]["instances"]}
def occ(parent_el, pred):
    for sa in d["subAssemblies"]:
        if sa["elementId"] == parent_el:
            for i in sa["instances"]:
                if pred(i): return i["id"]
mains = {int(k): v for k, v in rc.IDS["kukaMains"].items()}; subs = {int(k): v for k, v in rc.IDS["kukaLinkAsm"].items()}
rc200, rc100, rc300 = M["RC-200"], M["RC-100"], M["RC-300"]
a0 = occ(rc200, lambda i: i.get("elementId") == subs[0]); a6 = occ(rc200, lambda i: i.get("elementId") == subs[6])
p0 = occ(subs[0], lambda i: i.get("partId") == mains[0]); p6 = occ(subs[6], lambda i: i.get("partId") == mains[6])
pedTop = occ(rc100, lambda i: i["name"].startswith("Pedestal - Top plate")); pedBase = occ(rc100, lambda i: i["name"].startswith("Pedestal - Base plate"))
adapter = occ(rc300, lambda i: i["name"].startswith("Gondola - Adapter flange"))
trench = occ(ctl["RC-470"], lambda i: i["name"].startswith("Cable trench liner"))
# which liner part owns RC400_ORIGIN: try each liner instance until the mate solves
liners = [i["id"] for sa in d["subAssemblies"] if sa["elementId"] == ctl["RC-470"] for i in sa["instances"] if i["name"].startswith("Cable trench liner")]
r470 = occ(rc400, lambda i: i.get("elementId") == ctl["RC-470"])
KF, PF, GF, FF = rc.IDS["kukaFid"], rc.IDS["pedestalFid"], rc.IDS["gondolaFid"], rc.IDS["foundationFid"]
fnd = top[FP] if FP in top else next(i["id"] for i in d["rootAssembly"]["instances"] if i["type"] == "Part")
o = al.q(None, None, f"{FF}.mc", [fnd])
al.add(T, al.mate(T, "RC-100 pedestal on RC-010 foundation (8 x M36 anchors)", "FASTENED", al.q(None, None, f"{PF}.mcFloor", [top[rc100], pedBase]), o))
CF = rc.IDS["elec"]["panelsFid"]
for lid in liners:
    fid, stt = al.add(T, al.mate(T, "RC-400 control system to site origin", "FASTENED", al.q(None, None, f"{CF}.field.mcOrigin", [top[rc400], r470, lid]), o))
    if stt == "OK": break
al.add(T, al.mate(T, "RC-200 robot base to RC-100 pedestal (8 x M24, 2 pins)", "FASTENED", al.q(None, None, f"{KF}.mcBase", [top[rc200], a0, p0]), al.q(None, None, f"{PF}.mcSeat", [top[rc100], pedTop])))
al.add(T, al.mate(T, "RC-300 gondola to robot flange (11 x M12)", "FASTENED", al.q(None, None, f"{KF}.mcFlange", [top[rc200], a6, p6]), al.q(None, None, f"{GF}.mcEE", [top[rc300], adapter])))
meta(T, cat="Product Assembly")
M.update({"RC-000": T, "RC-400": rc400, **ctl}); rc.save(mfg=M, rideAsm=T)
print("RC-000", T)
