"""Shared assembly helpers (saas REST): insert parts, mates with numeric limits, groups, featurespec defaults."""
import math, time, urllib.parse as up
import rc
_SPECS = {}

def specs(A):
    if A not in _SPECS:
        _SPECS[A] = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/featurespecs").json()["featureSpecs"]
    return _SPECS[A]

def spec_params(A, ftype, ov):
    spec = next(s for s in specs(A) if s["featureType"] == ftype)
    out, seen = [], set()
    for p in spec["parameters"]:
        pid = p["parameterId"]
        if pid in seen: continue
        seen.add(pid)
        if pid in ov: out.append(ov[pid]); continue
        dv = dict(p.get("defaultValue") or {}); dv.pop("nodeId", None)
        if dv: out.append(dv)
    return out

def create(name):
    r = rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}", json={"name": name}); return r.json()["id"]

def insert(A, eid, part_ids, fixed=(), did=None, vid=None, wid=None, transform=None):
    I = transform or [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]
    groups = []
    for pid in part_ids:
        inst = {"documentId": did or rc.DID, "elementId": eid, "partId": pid, "isAssembly": False, "isWholePartStudio": False}
        if vid: inst["versionId"] = vid
        else: inst["workspaceId"] = wid or rc.WID
        if pid in fixed: inst["isFixed"] = True
        groups.append({"transform": I, "instances": [inst]})
    return rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/transformedinstances", json={"transformGroups": groups}).status_code

def insert_assembly(A, sub_eid, transform=None):
    I = transform or [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]
    g = [{"transform": I, "instances": [{"documentId": rc.DID, "workspaceId": rc.WID, "elementId": sub_eid, "isAssembly": True, "isWholePartStudio": False}]}]
    return rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/transformedinstances", json={"transformGroups": g}).status_code

def instances(A):
    d = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}").json()
    return {i["name"].split(" <")[0]: i["id"] for i in d["rootAssembly"]["instances"]}, d

def q(inst, part, fid, path=None):
    return {"btType": "BTMPartStudioMateConnectorQuery-1324", "path": path or [inst[part]], "featureId": fid, "queryData": ""}

def enum(pid, name, val):
    return {"btType": "BTMParameterEnum-145", "namespace": "", "enumName": name, "value": val, "parameterId": pid}

def mate(A, name, mtype, qa, qb, limits=None):
    ov = {"mateType": enum("mateType", "Mate type", mtype),
          "primaryAxisAlignment": {"btType": "BTMParameterBoolean-144", "parameterId": "primaryAxisAlignment", "value": False},
          "mateConnectorsQuery": {"btType": "BTMParameterQueryWithOccurrenceList-67", "parameterId": "mateConnectorsQuery", "queries": [qa, qb]}}
    if limits:
        lo, hi, unit = limits
        si = (lambda v: math.radians(v)) if unit == "deg" else (lambda v: v)
        su = "rad" if unit == "deg" else "m"
        key = "limitAxialZ" if mtype == "REVOLUTE" else "limitZ"
        ov["limitsEnabled"] = {"btType": "BTMParameterBoolean-144", "parameterId": "limitsEnabled", "value": True}
        for k, v in (("Min", lo), ("Max", hi)):
            ov[key + k] = {"btType": "BTMParameterNullableQuantity-807", "parameterId": key + k, "expression": f"{v} {unit}", "value": si(v), "units": su, "isNull": False}
    return {"btType": "BTMMate-64", "featureType": "mate", "name": name, "suppressed": False, "parameters": spec_params(A, "mate", ov)}

def group(A, name, paths):
    qs = [{"btType": "BTMIndividualOccurrenceQuery-626", "path": p} for p in paths]
    ov = {"occurrencesQuery": {"btType": "BTMParameterQueryWithOccurrenceList-67", "parameterId": "occurrencesQuery", "queries": qs}}
    return {"btType": "BTMMateGroup-65", "featureType": "mateGroup", "name": name, "suppressed": False, "parameters": spec_params(A, "mateGroup", ov)}

def add(A, f):
    r = rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/features", json={"feature": f})
    j = r.json(); st = j.get("featureState", {}).get("featureStatus")
    print(f"  {f['name']:18s} {r.status_code} {st}")
    return j.get("feature", {}).get("featureId"), st

def drive(A, fid, deg):
    rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/matevalues",
            json={"mateValues": [{"featureId": fid, "jsonType": "Revolute", "ownerOccurrencePath": [], "rotationZ": math.radians(deg)}]})

def matevalues(A):
    mv = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/matevalues").json()
    return {m["mateName"]: round(math.degrees(m.get("rotationZ", 0)), 2) for m in mv.get("mateValues", []) if "rotationZ" in m}
