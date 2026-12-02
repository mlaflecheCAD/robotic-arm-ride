"""2026-10-19: replace the movie / package tabs IN PLACE (same element id, so links keep working) and rename them."""
import os as _os, sys as _sys
import os, tempfile
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json, requests; import rc, osapi
NAME_PID = "57f3fb8efa3416c06701d60d"
OUT = f"{ROOT}/movie/out3/"
PKG = os.environ.get("RAR_TMP", tempfile.gettempdir()) + "/"
JOBS = {  # element id: (new file, new tab name)
    "1bbe68ab96f0d9c698068e0d": (OUT + "6-Axis Robotic Arm Ride cycle - noon (Isaac Sim).mp4", None),
    "a029074baee7fd33571ff6eb": (OUT + "6-Axis Robotic Arm Ride cycle - golden hour (Isaac Sim).mp4", None),
    "0ab42d960021a21ebebf35f8": (OUT + "6-Axis Robotic Arm Ride cycle - vertical 9x16 (Isaac Sim).mp4", None),
    "3802281305829c2999129332": (OUT + "6-Axis Robotic Arm Ride rider POV (Isaac Sim).mp4", None),
    "07281e0da99cf73a6a0b8f0d": (OUT + "6-Axis Robotic Arm Ride inversion 4x slow motion (Isaac Sim).mp4", None),
    "a359b19fe1801a00350399b4": (PKG + "Isaac Sim package.zip", None),
    "a3aac5ba27453e0fb84977e0": (PKG + "MuJoCo package.zip", None),
}
only = sys.argv[1:]
for eid, (path, _) in JOBS.items():
    if only and eid not in only: continue
    name = path.split("/")[-1]; mt = "video/mp4" if name.endswith(".mp4") else "application/zip"
    rc._n(); r = requests.post(osapi.BASE + f"/blobelements/d/{rc.DID}/w/{rc.WID}/e/{eid}", auth=osapi.AUTH, headers={"Accept": "application/json"},
                               files={"file": (name, open(path, "rb"), mt)}, data={"encodedFilename": name}, timeout=1800)
    print("upload", r.status_code, eid, name, flush=True); r.raise_for_status()
    m = rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"properties": [{"propertyId": NAME_PID, "value": name}]})
    got = [p["value"] for p in rc.get(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}").json()["properties"] if p["propertyId"] == NAME_PID][0]
    print("  rename", m.status_code, "->", got, flush=True)
    blobs = rc.IDS.setdefault("blobs", {}); [blobs.pop(k) for k in [k for k, v in blobs.items() if v == eid]]; blobs[name] = eid
json.dump(rc.IDS, open(f"{ROOT}/data/ids.json", "w"), indent=1)
