from oh import *
d = ids(); wid = W()
src = open(os.path.join(HERE, "OnboardHarness.fs")).read()
st = get(f"/featurestudios/d/{DID}/w/{wid}/e/{d['fs']}").json()
r = post(f"/featurestudios/d/{DID}/w/{wid}/e/{d['fs']}", json={"contents": src, "serializationVersion": st["serializationVersion"], "sourceMicroversion": st["sourceMicroversion"], "rejectMicroversionSkew": False})
print("fs", r.status_code)
emv = get(f"/documents/d/{DID}/w/{wid}/elements?elementId={d['fs']}").json()[0]["microversionId"]
base = f"/partstudios/d/{DID}/w/{wid}/e/{d['ps']}/features"
for key, ft, name in [("fid", "rideOnboardHarness", "Onboard Harness (Artifact bridge)"), ("fidParts", "rideOnboardHarnessParts", "Onboard Harness parts (for assemblies)")]:
    feat = {"btType": "BTMFeature-134", "featureType": ft, "name": name, "namespace": f"e{d['fs']}::m{emv}",
            "parameters": [{"btType": "BTMParameterString-149", "parameterId": "prompt", "value": "see feature studio"}]}
    k = f"{key}@{wid}"
    fid = d.get(k) or (d.get(key) if key == "fid" else None)
    if fid:
        feat["featureId"] = fid; r = post(base + "/featureid/" + fid, json={"feature": feat})
    else:
        r = post(base, json={"feature": feat})
    j = r.json(); print(name, r.status_code, j.get("featureState", {}).get("featureStatus"))
    if r.ok and not fid: d = save(**{k: j["feature"]["featureId"]})
