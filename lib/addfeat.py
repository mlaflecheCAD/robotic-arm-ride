"""Build a BTMFeature-134 from /featurespecs + explicit values, add or update it in a Part Studio."""
import rc, json, sys
FS = "d278a1a6be086d827db1e495"
def use_studio(eid):
    global FS
    FS = eid
INTS = {"axes", "seats", "nA", "restraintCh", "seatNo"}

def specs():
    s = rc.get(f"/featurestudios/d/{rc.DID}/w/{rc.WID}/e/{FS}/featurespecs").json()["featureSpecs"]
    return {x["featureType"]: x for x in s}

def param(p, val, ns):
    pid = p["parameterId"]; bt = p["btType"]
    if bt.startswith("BTParameterSpecEnum"):
        return {"btType": "BTMParameterEnum-145", "parameterId": pid, "namespace": ns, "enumName": p["enumName"], "value": val}
    if bt.startswith("BTParameterSpecBoolean"):
        return {"btType": "BTMParameterBoolean-144", "parameterId": pid, "value": bool(val)}
    if bt.startswith("BTParameterSpecString"):
        return {"btType": "BTMParameterString-149", "parameterId": pid, "value": val}
    if bt.startswith("BTParameterSpecQuery"):
        return {"btType": "BTMParameterQueryList-148", "parameterId": pid, "queries": val or []}
    return {"btType": "BTMParameterQuantity-147", "parameterId": pid, "expression": str(val), "isInteger": pid in INTS}

def feature(ftype, name, values):
    sp = specs()[ftype]; ns = sp["namespace"]
    ps = []
    for p in sp["parameters"]:
        if p["parameterId"] in values:
            ps.append(param(p, values[p["parameterId"]], ns))
    return {"btType": "BTMFeature-134", "featureType": ftype, "name": name, "namespace": ns, "parameters": ps}, sp

def add(eid, ftype, name, values):
    f, _ = feature(ftype, name, values)
    r = rc.post(f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{eid}/features", json={"feature": f})
    j = r.json(); return j.get("feature", {}).get("featureId"), j.get("featureState")

def update(eid, fid, ftype, name, values):
    f, _ = feature(ftype, name, values); f["featureId"] = fid
    r = rc.post(f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{eid}/features/featureid/{fid}", json={"feature": f})
    j = r.json(); return j.get("featureState")
