"""Upload movie deliverables to the Onshape doc as tabs (update in place if a tab with that name was uploaded before)."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json, mimetypes, requests; import rc, osapi
ids = rc.IDS; blobs = ids.setdefault("blobs", {})
for path in sys.argv[1:]:
    name = path.split("/")[-1]; mt = mimetypes.guess_type(name)[0] or "application/octet-stream"
    url = osapi.BASE + f"/blobelements/d/{rc.DID}/w/{rc.WID}" + (f"/e/{blobs[name]}" if name in blobs else ""); rc._n()
    r = requests.post(url, auth=osapi.AUTH, headers={"Accept": "application/json"}, files={"file": (name, open(path, "rb"), mt)},
                      data={"encodedFilename": name}, timeout=1800)
    if r.ok and name not in blobs: blobs[name] = r.json()["id"]
    print(name, r.status_code, blobs.get(name), flush=True)
json.dump(ids, open(f"{ROOT}/data/ids.json", "w"), indent=1)
