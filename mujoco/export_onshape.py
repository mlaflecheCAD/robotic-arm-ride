"""Pull meshes, mass properties and joint frames from the 6-Axis Robotic Arm Ride Part Studio for a MuJoCo model."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json, pathlib
import rc
OUT = pathlib.Path(f"{ROOT}/mujoco")
PS = rc.IDS["ps"]
parts = rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{PS}").json()
data = {"parts": {}}
for p in parts:
    n, pid = p["name"], p["partId"]
    import requests
    r0 = requests.get(rc.osapi.BASE + f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{PS}/stl", auth=rc.osapi.AUTH,
                      headers={"Accept": "*/*"}, allow_redirects=False,
                      params={"partIds": pid, "mode": "binary", "units": "meter", "angleTolerance": 0.2, "chordTolerance": 0.002})
    rc._n()
    r = requests.get(r0.headers["Location"], auth=rc.osapi.AUTH, headers={"Accept": "*/*"}) if r0.status_code in (302, 307) else r0
    assert r.ok and len(r.content) > 1000, (r0.status_code, r.status_code, r.text[:200])
    (OUT / "meshes" / f"{n}.stl").write_bytes(r.content)
    mp = rc.get(f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{PS}/massproperties", params={"partId": pid}).json()
    b = list(mp["bodies"].values())[0]
    data["parts"][n] = {"mass": b["mass"][0], "centroid": b["centroid"][:3], "inertia": b["inertia"][:9], "stl_bytes": len(r.content)}
    print(f"{n:18s} {b['mass'][0]:8.1f} kg  stl {len(r.content)//1024} KB")
j = rc.fs_eval(PS, '''function(context, queries) {
  var o = {};
  for (var a in getAttributes(context, {"entities": qHasAttribute("rcJoint"), "name": "rcJoint"}))
  {
      if (a.joint == "J0") continue;
      const mc = qHasAttributeWithValueMatching(qHasAttribute("rcJoint"), "rcJoint", { "joint" : a.joint });
      const cs = evMateConnector(context, { "mateConnector" : mc });
      const og = cs.origin / meter;
      o[a.joint] = [og[0], og[1], og[2], cs.zAxis[0], cs.zAxis[1], cs.zAxis[2], a.minDeg, a.maxDeg, a.poseDeg, a.speedDegS, a.torqueReqNm];
  }
  const f = getVariable(context, "arm_flangeCS");
  const fo = f.origin / meter;
  o.spec = [getVariable(context, "spec_gNet"), getVariable(context, "spec_riderMass") / kilogram, getVariable(context, "spec_riders"),
            fo[0], fo[1], fo[2], f.zAxis[0], f.zAxis[1], f.zAxis[2], f.xAxis[0], f.xAxis[1], f.xAxis[2]];
  return o;
}''')
def val(v):
    if isinstance(v, dict) and "value" in v:
        x = v["value"]
        return [val(e) for e in x] if isinstance(x, list) else x
    return v
data["joints"] = {e["key"]["value"]: val(e["value"]) for e in j["result"]["value"]}
print(json.dumps(data["joints"], indent=0)[:900])
(OUT / "onshape_export.json").write_text(json.dumps(data, indent=1))
