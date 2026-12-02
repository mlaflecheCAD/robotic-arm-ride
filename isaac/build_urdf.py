"""URDF package for Isaac Sim from the same Onshape export the MuJoCo model uses.
Link frames sit at each joint origin, axis-aligned with the world; zero joint angle = Part Studio preview pose."""
import json, math, pathlib, shutil
import numpy as np
HERE = pathlib.Path(__file__).parent
SRC = HERE.parent / "mujoco"
D = json.loads((SRC / "onshape_export.json").read_text())
P, J = D["parts"], dict(D["joints"])
spec = J.pop("spec")
mRider, nRiders = spec[1], int(spec[2])
fo, fz, fx = np.array(spec[3:6]), np.array(spec[6:9]), np.array(spec[9:12])
fy = np.cross(fz, fx)
OUT = HERE / "robotic_arm_ride_urdf"
(OUT / "meshes").mkdir(parents=True, exist_ok=True)
for n in P:
    shutil.copy(SRC / "meshes" / f"{n}.stl", OUT / "meshes" / f"{n}.stl")

def pinert(n):
    p = P[n]; I = np.array(p["inertia"]).reshape(3, 3)
    return p["mass"], np.array(p["centroid"]), (I + I.T) / 2
def combine(items):
    m = sum(i[0] for i in items); c = sum(i[0] * i[1] for i in items) / m
    I = sum(Ii + mi * ((ci - c) @ (ci - c) * np.eye(3) - np.outer(ci - c, ci - c)) for mi, ci, Ii in items)
    return m, c, I
def boxI(m, a, b, h):
    return np.diag([m * (b*b + h*h) / 12, m * (a*a + h*h) / 12, m * (a*a + b*b) / 12])

riders = [fo + 0.482 * fz + s * 0.311 * fy for s in ((-1, 1) if nRiders == 2 else (0,))]
BASE = [n for n in ("Mount_Pedestal", "Track_Rails", "Track_Carriage", "Turntable_Base", "Turntable_Top", "Link_0_Base") if n in P]
LINKS = [("link1_shoulder", ["Link_1_Shoulder"], "J1"), ("link2_upper_arm", ["Link_2_UpperArm"], "J2"),
         ("link3_elbow", ["Link_3_Elbow"], "J3"), ("link4_forearm", ["Link_4_Forearm"], "J4"),
         ("link5_wrist", ["Link_5_Wrist"], "J5"),
         ("link6_gondola", [n for n in P if n.startswith(("Link_6", "Flange_Adapter", "Seat_Shell", "Restraint", "Footrest", "Payload"))], "J6")]
f = lambda v: " ".join(f"{x:.6g}" for x in v)

def inertial(m, c, I, origin):
    return (f'    <inertial><origin xyz="{f(c - origin)}" rpy="0 0 0"/><mass value="{m:.6g}"/>'
            f'<inertia ixx="{I[0,0]:.6g}" ixy="{I[0,1]:.6g}" ixz="{I[0,2]:.6g}" iyy="{I[1,1]:.6g}" iyz="{I[1,2]:.6g}" izz="{I[2,2]:.6g}"/></inertial>')
def visuals(names, origin):
    return [f'    <visual name="{n}"><origin xyz="{f(-origin)}" rpy="0 0 0"/><geometry><mesh filename="meshes/{n}.stl"/></geometry></visual>' for n in names]

x = ['<?xml version="1.0"?>', '<robot name="robotic_arm_ride">',
     '  <!-- Generated from Onshape doc fdb55a12 (saas). Zero joint angle = Part Studio preview pose; spec angle = URDF angle + pose. -->']
mb, cb, Ib = combine([pinert(n) for n in BASE])
x += ['  <link name="base_link">', inertial(mb, cb, Ib, np.zeros(3)), *visuals(BASE, np.zeros(3)), '  </link>']
prev_o, prev = np.zeros(3), "base_link"
meta = {}
for lname, members, jn in LINKS:
    ox, oy, oz, zx, zy, zz, jmin, jmax, pose, speed, torque = J[jn]
    o = np.array([ox, oy, oz])
    items = [pinert(n) for n in members]
    if lname == "link6_gondola":
        items += [(mRider, r, boxI(mRider, 0.45, 0.42, 0.75)) for r in riders]
    m, c, I = combine(items)
    x += [f'  <link name="{lname}">', inertial(m, c, I, o), *visuals(members, o)]
    if lname == "link6_gondola":
        for k, r in enumerate(riders):
            x.append(f'    <visual name="rider{k+1}"><origin xyz="{f(r + 0.2 * -fx - o)}" rpy="0 0 0"/><geometry><sphere radius="0.3"/></geometry></visual>')
    x.append('  </link>')
    lo, hi = math.radians(jmin - pose), math.radians(jmax - pose)
    x += [f'  <joint name="{jn}" type="revolute">', f'    <parent link="{prev}"/><child link="{lname}"/>',
          f'    <origin xyz="{f(o - prev_o)}" rpy="0 0 0"/><axis xyz="{f([zx, zy, zz])}"/>',
          f'    <limit lower="{lo:.6g}" upper="{hi:.6g}" effort="{torque:.6g}" velocity="{math.radians(speed):.6g}"/>',
          f'    <dynamics damping="{torque / 200:.6g}" friction="0"/>', '  </joint>']
    meta[jn] = {"pose_deg": pose, "min_deg": jmin, "max_deg": jmax, "speed_dps": speed, "torque_Nm": torque}
    prev_o, prev = o, lname
# fixed frames: rider sensor (seat axes: x forward, z up) and tool flange
x += ['  <link name="rider_site"><inertial><mass value="0.001"/><inertia ixx="1e-6" ixy="0" ixz="0" iyy="1e-6" iyz="0" izz="1e-6"/></inertial></link>',
      f'  <joint name="rider_site_fixed" type="fixed"><parent link="link6_gondola"/><child link="rider_site"/><origin xyz="{f(np.mean(riders, axis=0) - prev_o)}" rpy="0 0 0"/></joint>',
      '</robot>']
(OUT / "robotic_arm_ride.urdf").write_text("\n".join(x) + "\n")
meta["_spec"] = {"gPeak": spec[0], "riders": nRiders, "riderMass": mRider,
                 "seat_axes_note": "rider_site frame: x = seat forward, z = seat up at zero pose"}
(OUT / "joint_meta.json").write_text(json.dumps(meta, indent=1))
print("wrote", OUT / "robotic_arm_ride.urdf")
