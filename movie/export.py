"""Export the ride WITHOUT wiring for the Isaac movie: whole-studio / part-filtered glTF per studio."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json, re, requests; import rc, osapi
OUT = f"{ROOT}/movie/gltf/"
def gltf(eid, name, pids=None, lod="medium"):
    url = osapi.BASE + f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{eid}/gltf?precomputedLevelOfDetail={lod}"
    if pids: url += "".join("&partId=" + requests.utils.quote(p, safe="") for p in pids)
    rc._n(); h = {"Accept": "model/gltf+json, application/json"}
    r = requests.get(url, auth=osapi.AUTH, headers=h, allow_redirects=False, timeout=600)
    if r.status_code in (301, 302, 307): r = requests.get(r.headers["Location"], auth=osapi.AUTH, headers=h, timeout=600)
    open(OUT + name + ".gltf", "wb").write(r.content); print(name, r.status_code, len(r.content) // 1024, "kB", flush=True)
def parts(eid): return rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{eid}").json()
def solids(eid, keep=lambda n: True):
    return [p["partId"] for p in parts(eid) if p.get("bodyType", "solid") == "solid" and keep(p["name"])]
WIRE = re.compile(r"^(Wiring|Curve|Cable(?! trench)|Wire|Harness|W\d+ -|Composite|DIN|Gland|Terminal)", re.I)
JOBS = sys.argv[1:] or ["kuka", "foundation", "pedestal", "gondola", "seats", "fence", "controls"]
for j in JOBS:
    if j == "kuka": gltf(rc.IDS["kuka"]["KR600_R2830"], "kuka_all")
    if j == "foundation": gltf("d77fbf9bb78a23265d68f1e8", "foundation")
    if j == "pedestal": gltf("cb9421b9b04f621bc00e9d9b", "pedestal")
    if j == "gondola": gltf("d2d27423110b288a95d8be42", "gondola", solids("d2d27423110b288a95d8be42"), "fine")
    if j in ("seats", "fence", "controls"):
        eid = {"seats": "d40fb1e26bf56e48139a5622", "fence": "ea15e482ca0372d4fba22f5d", "controls": "981b18d76e71237c42fa879e"}[j]
        ids = solids(eid, lambda n: not WIRE.match(n)); print(j, len(ids), "solid parts")
        for i in range(0, len(ids), 60): gltf(eid, f"{j}_{i // 60:02d}", ids[i:i + 60], "coarse" if j != "seats" else "medium")
