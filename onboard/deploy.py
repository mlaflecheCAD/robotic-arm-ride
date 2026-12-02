from oh import *
import time
d = ids(); wid = W()
src = open(os.path.join(HERE, "OnboardHarness.fs")).read()
if "fs" not in d:
    r = post(f"/featurestudios/d/{DID}/w/{wid}", json={"name": "Onboard Harness FS"}); r.raise_for_status(); d = save(fs=r.json()["id"])
st = get(f"/featurestudios/d/{DID}/w/{wid}/e/{d['fs']}").json()
r = post(f"/featurestudios/d/{DID}/w/{wid}/e/{d['fs']}", json={"contents": src, "serializationVersion": st["serializationVersion"], "sourceMicroversion": st["sourceMicroversion"], "rejectMicroversionSkew": False})
print("fs update", r.status_code)
sp = get(f"/featurestudios/d/{DID}/w/{wid}/e/{d['fs']}/featurespecs").json()
specs = [s["featureType"] for s in sp.get("featureSpecs", [])]
print("specs", specs)
mv = sp.get("sourceMicroversion") or get(f"/documents/d/{DID}/w/{wid}/elements?elementId={d['fs']}").json()[0]["microversionId"]
if "ps" not in d:
    r = post(f"/partstudios/d/{DID}/w/{wid}", json={"name": "Onboard Harness (Artifact bridge)"}); r.raise_for_status(); d = save(ps=r.json()["id"])
emv = get(f"/documents/d/{DID}/w/{wid}/elements?elementId={d['fs']}").json()[0]["microversionId"]
feat = {"btType": "BTMFeature-134", "featureType": "rideOnboardHarness", "name": "Onboard Harness (Artifact bridge)",
        "namespace": f"e{d['fs']}::m{emv}",
        "parameters": [{"btType": "BTMParameterString-149", "parameterId": "prompt", "value": "see feature studio"}]}
base = f"/partstudios/d/{DID}/w/{wid}/e/{d['ps']}/features"
if "fid" in d:
    feat["featureId"] = d["fid"]; r = post(base + "/featureid/" + d["fid"], json={"feature": feat})
else:
    r = post(base, json={"feature": feat})
j = r.json(); print("feature", r.status_code, j.get("featureState"))
if r.ok and "fid" not in d: save(fid=j["feature"]["featureId"])
