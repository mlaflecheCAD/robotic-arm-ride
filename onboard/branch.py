from oh import *
if "wid" not in ids():
    r = post(f"/documents/d/{DID}/workspaces", json={"name": "v0.18 Onboard harness (Artifact bridge) - work", "versionId": V17, "isPublic": False})
    r.raise_for_status(); save(wid=r.json()["id"])
print(ids())
