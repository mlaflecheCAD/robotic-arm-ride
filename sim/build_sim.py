"""RC-SIM: flat rigid-body assembly of the ride for the SimReady Publisher (Isaac Sim).
Stages (python sim/build_sim.py <stage>):
  fs     : create Feature Studio "RC-SIM FS" + Part Studio "RC-SIM Rigid Bodies", push the generated FS, add/update the feature, print simReport
  mass   : per-body mass / CG of the 7 composites (REST massproperties)
  asm    : create assembly "RC-SIM - 6-Axis Robotic Arm Ride (Isaac Sim)", insert 7 bodies (BASE fixed), 6 revolutes J1-J6 with KUKA limits
  verify : drive each joint and compare the L6 flange with fk.py
State in data/ids.json["sim"]."""
import os, sys, json, math, time
from urllib.parse import quote
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path[:0] = [os.path.join(ROOT, "lib")]
import rc, fk
I = rc.IDS; D = f"d/{rc.DID}/w/{rc.WID}"
S = dict(I.get("sim", {}))
def save(): rc.save(sim=S)
KUKA_PS = "38180a2a9e5facb899a116fb"
SRC = {"KUKA": KUKA_PS, "GON": I["gondolaPs"], "SEAT": I["seatPs"], "PED": I["pedestalPs"], "FDN": I["foundationPs"]}
MASTER = fk.MASTER

def un(v):
    if isinstance(v, dict):
        if isinstance(v.get("value"), list): return [un(x) for x in v["value"]]
        return v.get("value")
    return v

def manikins():
    """[seat 0/1, volume m^3, box center x, y, z] of every reference manikin body in the seat Part Studio (gondola frame)."""
    j = rc.fs_eval(I["seatPs"], '''function(context is Context, queries) { var o = [];
      for (var b in evaluateQuery(context, qBodyType(qEverything(EntityType.BODY), BodyType.SOLID))) {
        var n = ""; try silent { n = getProperty(context, {"entity": b, "propertyType": PropertyType.NAME}); }
        if (indexOf(n, "Manikin") != 0) continue;
        const bx = evBox3d(context, {"topology": b, "tight": false}); const c = (bx.minCorner + bx.maxCorner) / 2 / meter;
        o = append(o, [indexOf(n, "seat 2") >= 0 ? 1 : 0, evVolume(context, {"entities": b}) / meter ^ 3, c[0], c[1], c[2]]); }
      return o; }''')
    m = un(j["result"]); print("manikins", len(m), "per seat", [sum(1 for x in m if x[0] == s) for s in (0, 1)])
    return m

def stage_fs():
    els = {e["id"]: e for e in rc.get(f"/documents/{D}/elements").json()}
    src = open(f"{ROOT}/sim/rc_sim.fs.in").read()
    for k, e in SRC.items():
        src = src.replace(f"__{k}_MV__", els[e]["microversionId"]).replace(f"__{k}__", e)
    src = src.replace("__T_GON__", json.dumps(json.load(open(f"{ROOT}/movie/T_gondola_in_kuka.json"))))
    src = src.replace("__MANIKINS__", json.dumps(manikins()))
    mt = json.load(open(f"{ROOT}/sim/mass_targets.json"))
    src = src.replace("__MASS__", json.dumps([round(b["mass_kg"] - (2 * 136.078 if b["body"] == "L6" else 0), 4) for b in mt]))
    open(f"{ROOT}/sim/rc_sim.fs", "w").write(src)
    if "fs" not in S:
        S["fs"] = rc.post(f"/featurestudios/{D}", json={"name": "RC-SIM FS"}).json()["id"]; save()
    if "ps" not in S:
        S["ps"] = rc.post(f"/partstudios/{D}", json={"name": "RC-SIM Rigid Bodies"}).json()["id"]; save()
    r = rc.post(f"/featurestudios/{D}/e/{S['fs']}", json={"contents": src, "serializationVersion": "1.2.19", "sourceMicroversion": "", "rejectMicroversionSkew": False})
    print("FS push", r.status_code)
    sp = rc.get(f"/featurestudios/{D}/e/{S['fs']}/featurespecs").json().get("featureSpecs", [])
    print("specs", [s["featureType"] for s in sp])
    if not sp:
        j = rc.fs_eval(S["ps"], "function(context is Context, queries){ return 1; }")
        sys.exit("compile error (no featurespecs)")
    spec = {s["featureType"]: s for s in sp}
    def prompt_of(t):
        dv = spec[t]["parameters"][0].get("defaultValue", ""); return dv.get("value", "") if isinstance(dv, dict) else dv
    def upsert(key, t, name, extra):
        f = {"btType": "BTMFeature-134", "featureType": t, "name": name, "namespace": spec[t]["namespace"],
             "parameters": [{"btType": "BTMParameterString-149", "parameterId": "prompt", "value": prompt_of(t)}] + extra}
        fid = S.get(key)
        if fid:
            r = rc.post(f"/partstudios/{D}/e/{S['ps']}/features/featureid/{quote(fid, safe='')}", json={"feature": dict(f, featureId=fid)})
        else:
            r = rc.post(f"/partstudios/{D}/e/{S['ps']}/features", json={"feature": f})
        j = r.json(); S[key] = j.get("feature", {}).get("featureId") or fid; save()
        print(name, r.status_code, j.get("featureState"), r.text[:300] if not r.ok else "")
    upsert("fid_imp", "rcSimImport", "RC-SIM Import", [])
    upsert("fid", "rcSimBodies", "RC-SIM Rigid Bodies",
           [{"btType": "BTMParameterQuantity-147", "parameterId": "riderMass", "expression": "136.078", "isInteger": False}])
    rep = rc.fs_eval(S["ps"], 'function(context is Context, queries){ return getVariable(context, "simReport"); }')
    print(json.dumps(rep.get("result"))[:2500]); print([n["message"] for n in rep.get("notices", [])][:5])

def stage_mass():
    parts = rc.get(f"/parts/{D}/e/{S['ps']}?includeNonSolids=true").json()
    comps = {p["partId"]: p["name"] for p in parts if p.get("bodyType") == "composite"}
    m = rc.get(f"/partstudios/{D}/e/{S['ps']}/massproperties?massAsGroup=false&partId=" + "&partId=".join(comps)).json()
    S["bodies"] = {}
    tot = 0
    for pid, v in m.get("bodies", {}).items():
        nm = comps.get(pid, pid); S["bodies"][nm[:10].strip()] = pid
        print(f"{nm[:52]:52s} {pid:6s} mass {v['mass'][0]:9.2f} kg  CG {[round(x, 3) for x in v['centroid'][:3]]}  hasMass {v.get('hasMass')}")
        tot += v["mass"][0]
    print("total", round(tot, 1), "kg"); save()

def mate(name, child, parent, j, lim):
    lo, hi = lim
    def bq(inst, mc): return {"btType": "BTMPartStudioMateConnectorQuery-1324", "queryData": "", "path": [inst], "featureId": f"{S['fid']}.{mc}"}
    num = lambda pid, v: {"btType": "BTMParameterNullableQuantity-807", "parameterId": pid, "expression": f"{v} deg", "value": math.radians(v), "units": "rad", "isNull": False}
    return {"btType": "BTMMate-64", "featureType": "mate", "name": name, "suppressed": False, "parameters": [
        {"btType": "BTMParameterEnum-145", "namespace": "", "enumName": "Mate type", "value": "REVOLUTE", "parameterId": "mateType"},
        {"btType": "BTMParameterQueryWithOccurrenceList-67", "parameterId": "mateConnectorsQuery", "queries": [bq(child, f"mcC{j}"), bq(parent, f"mcP{j}")]},
        {"btType": "BTMParameterBoolean-144", "parameterId": "primaryAxisAlignment", "value": False},
        {"btType": "BTMParameterBoolean-144", "parameterId": "limitsEnabled", "value": True},
        num("limitAxialZMin", lo), num("limitAxialZMax", hi)]}

LIM = [(lo - MASTER[k], hi - MASTER[k]) for k, (lo, hi) in enumerate(fk.KUKA_LIM)]   # sim angle = KUKA - mastering

def stage_asm():
    if "asm" not in S:
        S["asm"] = rc.post(f"/assemblies/{D}", json={"name": "RC-SIM - 6-Axis Robotic Arm Ride (Isaac Sim)"}).json()["id"]; save()
    A = f"/assemblies/{D}/e/{S['asm']}"
    pids = S["bodies"]
    order = ["RC-SIM BAS", "RC-SIM L1", "RC-SIM L2", "RC-SIM L3", "RC-SIM L4", "RC-SIM L5", "RC-SIM L6"]
    if not S.get("inst"):
        ID = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]
        g = [{"transform": ID, "instances": [{"documentId": rc.DID, "workspaceId": rc.WID, "elementId": S["ps"], "partId": pids[k],
              "isAssembly": False, "isWholePartStudio": False, "isFixed": k == order[0]}]} for k in order]
        print("insert", rc.post(A + "/transformedinstances", json={"transformGroups": g}).status_code); time.sleep(2)
        ra = rc.get(A + "?includeNonSolids=true").json()["rootAssembly"]
        by = {i["partId"]: i["id"] for i in ra["instances"]}
        S["inst"] = [by[pids[k]] for k in order]; save()
        print("instances", len(ra["instances"]), "fixed", [o.get("fixed") for o in ra["occurrences"]])
    S.setdefault("mates", {})
    for j in range(1, 7):
        n = f"J{j} (A{j})"
        if n in S["mates"]: continue
        r = rc.post(A + "/features", json={"feature": mate(n, S["inst"][j], S["inst"][j - 1], j, LIM[j - 1])})
        jj = r.json(); S["mates"][n] = jj.get("feature", {}).get("featureId"); save()
        print(n, r.status_code, jj.get("featureState"), "limits", LIM[j - 1])

def stage_verify():
    import numpy as np
    A = f"/assemblies/{D}/e/{S['asm']}"
    def flange():
        ra = rc.get(A + "?includeNonSolids=true").json()["rootAssembly"]
        T = next(np.array(o["transform"]).reshape(4, 4) for o in ra["occurrences"] if o["path"][0] == S["inst"][6])
        return (T @ np.array([1.815, 0, 2.29 + 1.2, 1]))[:3]
    tests = [[0, 0, 0, 0, 0, 0], [30, 0, 0, 0, 0, 0], [0, -20, 0, 0, 0, 0], [0, 0, 25, 0, 0, 0], [0, 0, 0, 0, 40, 0], [20, -15, 30, 45, -30, 60]]
    out = []
    for q in tests:
        cur = rc.get(A + "/matevalues").json()
        for m in cur["mateValues"]:
            k = int(m["mateName"][1]) - 1; m["rotationZ"] = math.radians(q[k])
        rc.post(A + "/matevalues", json={"mateValues": cur["mateValues"]})
        got = flange()
        # expected: positive sim angle = right-hand about AX; fk.fk uses mate angle with SIGN, so pass sign=+1
        exp, _, _ = fk.fk(q, sign=[1] * 6)
        err = float(np.linalg.norm(got - exp)) * 1000
        out.append({"q": q, "flange": got.round(4).tolist(), "fk": np.round(exp, 4).tolist(), "err_mm": round(err, 2)}); print(out[-1])
    cur = rc.get(A + "/matevalues").json()
    for m in cur["mateValues"]: m["rotationZ"] = 0.0
    rc.post(A + "/matevalues", json={"mateValues": cur["mateValues"]})
    S["verify"] = out; save()
    st = rc.get(A + "/features").json()
    print("feature states", {f["name"]: st["featureStates"][f["featureId"]]["featureStatus"] for f in st["features"]})

if __name__ == "__main__":
    globals()["stage_" + sys.argv[1]]()
