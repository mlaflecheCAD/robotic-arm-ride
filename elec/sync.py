"""Push the library copy + generated panels wrapper to the 6-Axis Robotic Arm Ride doc, (re)build the Ride Control Panels feature, render."""
import os as _os, sys as _sys
import os, tempfile
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json, base64, subprocess
import rc, addfeat
E = f"{ROOT}/elec/"
SP = os.environ.get("RAR_TMP", tempfile.gettempdir()) + "/"
ids = rc.IDS.setdefault("elec", {})
def push(eid, path):
    mv = rc.get(f"/featurestudios/d/{rc.DID}/w/{rc.WID}/e/{eid}").json()
    r = rc.post(f"/featurestudios/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"contents": open(path).read(), "serializationVersion": mv["serializationVersion"],
                "sourceMicroversion": mv["sourceMicroversion"], "rejectMicroversionSkew": False})
    return r.status_code
def elmv(eid): return rc.get(f"/documents/d/{rc.DID}/w/{rc.WID}/elements?elementId={eid}").json()[0]["microversionId"]
for key, name in (("libFs", "Electrical Panel Library (6-Axis Robotic Arm Ride copy)"), ("panelsFs", "Ride Control Panels (generated)")):
    if key not in ids:
        ids[key] = rc.post(f"/featurestudios/d/{rc.DID}/w/{rc.WID}", json={"name": name}).json()["id"]; rc.save(elec=ids)
print("lib push", push(ids["libFs"], E + "fs/ElectricalPanel.fs"))
mv = elmv(ids["libFs"])
subprocess.run([sys.executable, E + "gen_panels.py", ids["libFs"], mv], check=True, cwd=E)
print("panels push", push(ids["panelsFs"], E + "fs/RideControlPanels.fs"))
j = rc.fs_eval(rc.IDS["controlsPs"], 'function(context, queries) { return "ok"; }')
if "ps" not in ids:
    ids["ps"] = rc.post(f"/partstudios/d/{rc.DID}/w/{rc.WID}", json={"name": "Ride Control System (detailed)"}).json()["id"]; rc.save(elec=ids)
addfeat.use_studio(ids["panelsFs"])
sp = addfeat.specs(); print("specs", list(sp))
door = sys.argv[1] if len(sys.argv) > 1 else "0"
only = sys.argv[2] if len(sys.argv) > 2 else "ALL"
V = {"only": only, "covers": True, "showDoor": True, "doorOpen": f"{door} deg",
     "promptSummary": "Detailed electrical control boxes for the ride control system, wired like earlier panel projects (public wire-routing custom features), with a complete schematic package.",
     "promptV1": "The control system each need details; wire it up like earlier panel projects; detailed electrical control box with wires like a previous project; PDF of the control box schematic, a complete package, terminals and all."}
if "panelsFid" in ids:
    print(addfeat.update(ids["ps"], ids["panelsFid"], "rideControlPanels", "Ride Control Panels", V))
else:
    fid, st = addfeat.add(ids["ps"], "rideControlPanels", "Ride Control Panels", V); ids["panelsFid"] = fid; rc.save(elec=ids); print(st)
if len(sys.argv) > 3:
    for n, vm in (("iso", "isometric"), ("front", "front")):
        r = rc.get(f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{ids['ps']}/shadedviews?viewMatrix={vm}&outputHeight=900&outputWidth=900&pixelSize=0")
        open(SP + f"{sys.argv[3]}_{n}.png", "wb").write(base64.b64decode(r.json()["images"][0]))
parts = rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{ids['ps']}").json(); print(len(parts), "parts")
if "guidesFid" not in ids:
    fid, st = addfeat.add(ids["ps"], "rideWiringGuides", "Ride Wiring Guides", {"only": "", "prompt": "Wire it up like earlier panel projects: guide curves for the routing library's Wire route in every enclosure"})
    ids["guidesFid"] = fid; rc.save(elec=ids); print("guides", st)
else:
    print("guides", addfeat.update(ids["ps"], ids["guidesFid"], "rideWiringGuides", "Ride Wiring Guides", {"only": "", "prompt": "Wire it up like earlier panel projects: guide curves for the routing library's Wire route in every enclosure"}))
g = rc.fs_eval(ids["ps"], 'function(context, queries) { const g = getVariable(context, "rcWiringGuides"); return [size(g.made), g.bad]; }')
print("guides result", json.dumps(g.get("result"))[:800])

if len(sys.argv) > 4 and sys.argv[4] == "export":
    V2 = {"prompt": "Show the wiring in the assemblies (routing harness composites cannot be inserted by REST)"}
    if "exportFid" in ids:
        print("export", addfeat.update(ids["ps"], ids["exportFid"], "rideWiringExport", "Ride Wiring Export", V2))
    else:
        fid, st = addfeat.add(ids["ps"], "rideWiringExport", "Ride Wiring Export", V2); ids["exportFid"] = fid; rc.save(elec=ids); print("export", st)
    e = rc.fs_eval(ids["ps"], 'function(context, queries) { const v = getVariable(context, "rcWiringExport"); return [v.harnesses, v.parts]; }')
    print("export result", json.dumps(e.get("result"))[:300])
