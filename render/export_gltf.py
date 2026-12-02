"""Export glTF meshes for the Blender render: static scene, gondola, and one file per KUKA link (robot frame, mastering pose)."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json, requests; import rc, osapi
OUT = f"{ROOT}/render/gltf/"
def gltf(eid, name, pids=None, tol="precomputedLevelOfDetail=medium"):
    url = osapi.BASE + f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{eid}/gltf?{tol}"
    if pids: url += "".join(f"&partId={p}" for p in pids)
    rc._n()
    r = requests.get(url, auth=osapi.AUTH, headers={"Accept": "model/gltf+json, application/json"}, allow_redirects=False)
    if r.status_code in (301, 302, 307):
        r = requests.get(r.headers["Location"], auth=osapi.AUTH, headers={"Accept": "model/gltf+json, application/json"})
    open(OUT + name + ".gltf", "wb").write(r.content); print(name, r.status_code, len(r.content) // 1024, "kB")
ONLY = sys.argv[1:]
ctl = [p["partId"] for p in rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{rc.IDS['elec']['ps']}").json() if not p["name"].startswith("Control room wall")]
if not ONLY or "controls" in ONLY:
    for i in range(0, len(ctl), 40): gltf(rc.IDS["elec"]["ps"], f"controls_{i // 40:02d}", ctl[i:i + 40])
subs = {int(k): v for k, v in rc.IDS["kukaLinkAsm"].items()}
KPS = rc.IDS["kuka"]["KR600_R2830"]
for k in range(7):
    if ONLY and f"link{k}" not in ONLY: continue
    src = rc.IDS["kukaAsm"] if k == 0 else subs[k]
    pids = [i["partId"] for i in rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{src}").json()["rootAssembly"]["instances"] if i["type"] == "Part"]
    for i in range(0, len(pids), 40): gltf(KPS, f"link{k}_{i // 40}", pids[i:i + 40])
