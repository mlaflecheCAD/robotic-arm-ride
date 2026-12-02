"""6-Axis Robotic Arm Ride assembly mates: fastened mount/base, revolute J1-J6 with limits, fastened flange/EE, group the seat parts."""
import rc, json, sys
A = rc.IDS["asm"]
SPECS = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/featurespecs").json()["featureSpecs"]

def spec_params(ftype, ov):
    spec = next(s for s in SPECS if s["featureType"] == ftype)
    out, seen = [], set()
    for p in spec["parameters"]:
        pid = p["parameterId"]
        if pid in seen: continue
        seen.add(pid)
        if pid in ov: out.append(ov[pid]); continue
        dv = dict(p.get("defaultValue") or {}); dv.pop("nodeId", None)
        if dv: out.append(dv)
    return out

d = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}").json()
INST = {i["name"].split(" <")[0]: i["id"] for i in d["rootAssembly"]["instances"]}

def q(part, fid):
    return {"btType": "BTMPartStudioMateConnectorQuery-1324", "path": [INST[part]], "featureId": fid, "queryData": ""}

def enum(pid, name, val):
    return {"btType": "BTMParameterEnum-145", "namespace": "", "enumName": name, "value": val, "parameterId": pid}

def mate(name, mtype, a, b, limits=None):
    ov = {"mateType": enum("mateType", "Mate type", mtype),
          "primaryAxisAlignment": {"btType": "BTMParameterBoolean-144", "parameterId": "primaryAxisAlignment", "value": False},
          "mateConnectorsQuery": {"btType": "BTMParameterQueryWithOccurrenceList-67", "parameterId": "mateConnectorsQuery", "queries": [q(*a), q(*b)]}}
    if limits:
        lo, hi, unit = limits
        ov["limitsEnabled"] = {"btType": "BTMParameterBoolean-144", "parameterId": "limitsEnabled", "value": True}
        key = "limitAxialZ" if mtype == "REVOLUTE" else "limitZ"
        # the numeric value (SI: rad or m) must be sent with the expression - expression alone stores value 0 and locks the joint
        import math
        si = (lambda v: math.radians(v)) if unit == "deg" else (lambda v: v)
        su = "rad" if unit == "deg" else "m"
        ov[key + "Min"] = {"btType": "BTMParameterNullableQuantity-807", "parameterId": key + "Min", "expression": f"{lo} {unit}", "value": si(lo), "units": su, "isNull": False}
        ov[key + "Max"] = {"btType": "BTMParameterNullableQuantity-807", "parameterId": key + "Max", "expression": f"{hi} {unit}", "value": si(hi), "units": su, "isNull": False}
    return {"btType": "BTMMate-64", "featureType": "mate", "name": name, "suppressed": False, "parameters": spec_params("mate", ov)}

def group(name, parts):
    qs = [{"btType": "BTMIndividualOccurrenceQuery-626", "path": [INST[p]]} for p in parts]
    ov = {"occurrencesQuery": {"btType": "BTMParameterQueryWithOccurrenceList-67", "parameterId": "occurrencesQuery", "queries": qs}}
    return {"btType": "BTMMateGroup-65", "featureType": "mateGroup", "name": name, "suppressed": False, "parameters": spec_params("mateGroup", ov)}

def add(f):
    r = rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/features", json={"feature": f})
    j = r.json()
    st = j.get("featureState", {}).get("featureStatus")
    print(f"{f['name']:14s} {r.status_code} {st}")
    return j.get("feature", {}).get("featureId"), st

if __name__ == "__main__":
    arm, seat, mnt = rc.IDS["armFid"], rc.IDS["seatFid"], rc.IDS["mountFid"]
    LINKS = ["Link_0_Base", "Link_1_Shoulder", "Link_2_UpperArm", "Link_3_Elbow", "Link_4_Forearm", "Link_5_Wrist", "Link_6_Flange"]
    # joint limits from the rcJoint attributes on J1-J6
    PS = rc.IDS["ps"]
    j = rc.fs_eval(PS, '''function(context, queries) {
      var o = {};
      for (var a in getAttributes(context, {"entities": qHasAttribute("rcJoint"), "name": "rcJoint"}))
          o[a.joint] = [a.min == undefined ? a.minDeg : a.min, a.max == undefined ? a.maxDeg : a.max];
      return o; }''')
    lim = {e["key"]["value"]: [x["value"] for x in e["value"]["value"]] for e in j["result"]["value"]}
    print("limits:", lim)
    out = {}
    mtop = "MOUNT_TOP"
    # mount: pedestal is fixed at insert; track = SLIDER J0, turntable = REVOLUTE J0 (fixed part is the rail / base)
    top = next(n for n in ("Mount_Pedestal", "Track_Carriage", "Turntable_Top") if n in INST)
    out["Mount_Base"] = add(mate("Mount_Base", "FASTENED", (top, f"{mnt}.mcTop"), ("Link_0_Base", f"{arm}.mcBase")))
    if "Track_Rails" in INST:
        lo, hi = lim["J0"]
        out["J0"] = add(mate("J0", "SLIDER", ("Track_Rails", f"{mnt}.mcJ0b"), ("Track_Carriage", f"{mnt}.mcJ0"), (round(lo, 4), round(hi, 4), "m")))
    elif "Turntable_Base" in INST:
        lo, hi = lim["J0"]
        out["J0"] = add(mate("J0", "REVOLUTE", ("Turntable_Base", f"{mnt}.mcJ0b"), ("Turntable_Top", f"{mnt}.mcJ0"), (lo, hi, "deg")))
    for k in range(1, 7):
        lo, hi = lim[f"J{k}"]
        out[f"J{k}"] = add(mate(f"J{k}", "REVOLUTE", (LINKS[k - 1], f"{arm}.mc{k}s0"), (LINKS[k], f"{arm}.mc{k}s1"), (round(lo, 3), round(hi, 3), "deg")))
    out["EE_Mount"] = add(mate("EE_Mount", "FASTENED", ("Link_6_Flange", f"{arm}.mcFlange"), ("Flange_Adapter", f"{seat}.mcEE")))
    ee = [n for n in INST if n.startswith(("Flange_Adapter", "Seat_Shell", "Restraint", "Footrest", "Payload"))]
    # NOTE: a Group freezes CURRENT relative positions - the group members must already sit on the adapter
    # (insert them with the adapter's occurrence transform, or move them with /occurrencetransforms first).
    out["EE_Group"] = add(group("EE_Group", ee))
    rc.save(mates={k: v[0] for k, v in out.items()})
