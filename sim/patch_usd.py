"""Make a SimReady Publisher export of RC-SIM Isaac-ready:  python sim/patch_usd.py <export dir with robot.usda + robot.json> [out.usda]
Checked against the real export (sim/export_v1, 2026-11-19). What the Publisher writes and what this fixes:
1. Mass / CoM / inertia: authored, but from the lumped composite (geometric CG). -> exact values from sim/mass_targets.json
2. Angular drive stiffness / damping: panel value (per rad) written unconverted; USD angular drives are per DEGREE. -> x pi/180
3. physxJoint:maxJointVelocity: the panel value is read as rad/s and converted to deg/s (80 -> 4584). -> KUKA spec deg/s
4. ArticulationRootAPI: already on the fixed base joint (left as is; added only if missing).
Link prims are named "_" + Onshape instance id; robot.json maps ids to part names (RC-SIM BASE / L1..L6).
Joint sign: the Publisher writes body0 = child, body1 = parent, so Isaac joint position = -(Onshape value) = mastering - KUKA angle (deg)."""
import sys, os, json, math, re, numpy as np
from pxr import Usd, UsdGeom, UsdPhysics, Gf
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
src_dir = sys.argv[1]; src = os.path.join(src_dir, "robot.usda")
dst = sys.argv[2] if len(sys.argv) > 2 else os.path.join(src_dir, "robot_isaac.usda")
T = {b["body"]: b for b in json.load(open(f"{ROOT}/sim/mass_targets.json"))}
DRV = {d["joint"]: d for d in json.load(open(f"{ROOT}/sim/drive_start_values.json"))}
meta = json.load(open(os.path.join(src_dir, "robot.json")))
inst = {i["Id"]: i["Name"] for i in meta["BTAssemblyDefinitionInfo"]["RootAssembly"]["Instances"]}
def body_of(name):
    m = re.search(r"RC-SIM (BASE|L[1-6]) ", name); return m.group(1) if m else None
stage = Usd.Stage.Open(src)
mpu = UsdGeom.GetStageMetersPerUnit(stage) or 1.0
xc = UsdGeom.XformCache(Usd.TimeCode.Default())
bodies = {}
for p in stage.Traverse():
    if p.HasAPI(UsdPhysics.RigidBodyAPI):
        iid = p.GetName().lstrip("_")
        nm = next((v for k, v in inst.items() if k.replace("/", "_").replace("+", "_") == iid), "")
        bodies[body_of(nm)] = p; print(f"link {p.GetPath()} = {nm}")
miss = [k for k in T if k not in bodies]
if miss: sys.exit(f"links not matched: {miss}")
for k, p in bodies.items():
    b = T[k]; W = np.array(xc.GetLocalToWorldTransform(p)).T; R = W[:3, :3] / np.linalg.norm(W[:3, :3], axis=0)
    c = (np.linalg.inv(W) @ np.r_[np.array(b["cg_m"]) / mpu, 1])[:3]
    w, V = np.linalg.eigh(R.T @ np.array(b["inertia_kgm2_about_cg"]) @ R)
    if np.linalg.det(V) < 0: V[:, 0] *= -1
    q = Gf.Matrix3d(*V.T.ravel().tolist()).ExtractRotation().GetQuat()
    m = UsdPhysics.MassAPI.Apply(p); old = (m.GetMassAttr().Get(), m.GetCenterOfMassAttr().Get())
    m.CreateMassAttr(b["mass_kg"]); m.CreateCenterOfMassAttr(Gf.Vec3f(*c.tolist()))
    m.CreateDiagonalInertiaAttr(Gf.Vec3f(*(w / mpu ** 2).tolist())); m.CreatePrincipalAxesAttr(Gf.Quatf(q))
    print(f"  {k}: mass {old[0]:.2f} -> {b['mass_kg']:.2f} kg, CoM {tuple(round(x, 3) for x in old[1])} -> {tuple(round(float(x), 3) for x in c)}")
norm = lambda i: i.replace("/", "_").replace("+", "_")
names = {norm(j["Id"]): j["Name"] for j in meta["Joints"]}
root_ok = False
for p in stage.Traverse():
    if p.HasAPI(UsdPhysics.ArticulationRootAPI): root_ok = True
    if not p.IsA(UsdPhysics.RevoluteJoint): continue
    jn = names.get(p.GetName().lstrip("_"), p.GetName()); key = jn.split(" ")[0]
    d = UsdPhysics.DriveAPI.Get(p, "angular")
    for a in (d.GetStiffnessAttr(), d.GetDampingAttr()):
        v = a.Get(); a.Set(v * math.pi / 180)
    va = p.GetAttribute("physxJoint:maxJointVelocity"); v0 = va.Get(); va.Set(float(DRV[key]["max_velocity_deg_s"]))
    print(f"joint {jn}: stiffness {d.GetStiffnessAttr().Get():.4g} N m/deg, damping {d.GetDampingAttr().Get():.4g}, "
          f"maxForce {d.GetMaxForceAttr().Get():.0f} N m, maxJointVelocity {v0:.1f} -> {va.Get():.0f} deg/s, "
          f"limits {p.GetAttribute('physics:lowerLimit').Get():.1f}..{p.GetAttribute('physics:upperLimit').Get():.1f}")
if not root_ok:
    fj = next(p for p in stage.Traverse() if p.IsA(UsdPhysics.FixedJoint)); UsdPhysics.ArticulationRootAPI.Apply(fj); print("ArticulationRootAPI added on", fj.GetPath())
stage.GetRootLayer().Export(dst); print("wrote", dst)
