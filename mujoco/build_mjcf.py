"""Build robotic_arm_ride.xml from onshape_export.json. qpos = 0 is the Part Studio preview pose."""
import json, math, pathlib
import numpy as np
D = json.loads(pathlib.Path(__file__).with_name("onshape_export.json").read_text())
P, J = D["parts"], D["joints"]
spec = J.pop("spec")
gPeak, mRider, nRiders = spec[0], spec[1], int(spec[2])
fo, fz, fx = np.array(spec[3:6]), np.array(spec[6:9]), np.array(spec[9:12])
fy = np.cross(fz, fx)

def part_inertia(n):
    p = P[n]; I = np.array(p["inertia"]).reshape(3, 3)
    return p["mass"], np.array(p["centroid"]), (I + I.T) / 2

def combine(items):
    """items: (mass, centroid, I_about_own_centroid) -> combined (m, c, I about c)."""
    m = sum(i[0] for i in items)
    c = sum(i[0] * i[1] for i in items) / m
    I = np.zeros((3, 3))
    for mi, ci, Ii in items:
        d = ci - c
        I += Ii + mi * (d @ d * np.eye(3) - np.outer(d, d))
    return m, c, I

def box_I(m, a, b, h):
    return np.diag([m * (b*b + h*h) / 12, m * (a*a + h*h) / 12, m * (a*a + b*b) / 12])

# riders: seated CG 0.25 m in front of the seat back (back plane 0.232 m from the flange), on the tool axis, +/- half seat pitch
riders = [fo + 0.482 * fz + s * 0.311 * fy for s in ((-1, 1) if nRiders == 2 else (0,))]
BODIES = [("Link_1_Shoulder", ["Link_1_Shoulder"], "J1"), ("Link_2_UpperArm", ["Link_2_UpperArm"], "J2"),
          ("Link_3_Elbow", ["Link_3_Elbow"], "J3"), ("Link_4_Forearm", ["Link_4_Forearm"], "J4"),
          ("Link_5_Wrist", ["Link_5_Wrist"], "J5"),
          ("Link_6_Gondola", ["Link_6_Flange", "Flange_Adapter", "Seat_Shell_1", "Seat_Shell_2", "Restraint_OTS_1",
                              "Restraint_OTS_2", "Restraint_LapBar", "Restraint_LapBar_1", "Restraint_LapBar_2", "Seat_Shell",
                              "Restraint_OTS", "Footrest", "Payload_Dummy"], "J6")]
COLORS = {"Link": "0.45 0.62 0.78 1", "Mount": "0.15 0.25 0.6 1", "Seat": "0.6 0.6 0.6 1", "Restraint": "0.3 0.3 0.3 1",
          "Flange_Adapter": "0.5 0.5 0.5 1", "Footrest": "0.75 0.75 0.75 1", "Payload": "0.8 0.4 0.1 1"}
def color(n):
    return next((v for k, v in COLORS.items() if n.startswith(k)), "0.7 0.7 0.7 1")

f = lambda v: " ".join(f"{x:.6g}" for x in v)
out = ['<mujoco model="robotic_arm_ride">',
       '  <compiler angle="radian" meshdir="meshes"/>',
       '  <option timestep="0.001" gravity="0 0 -9.80665" integrator="implicitfast"/>',
       '  <visual><global offwidth="1280" offheight="720"/><quality shadowsize="4096"/></visual>',
       '  <asset>',
       '    <texture name="grid" type="2d" builtin="checker" rgb1=".85 .85 .85" rgb2=".75 .75 .75" width="512" height="512"/>',
       '    <material name="grid" texture="grid" texrepeat="8 8"/>']
for n in P:
    out.append(f'    <mesh name="{n}" file="{n}.stl"/>')
out += ['  </asset>', '  <worldbody>',
        '    <light pos="4 -6 9" dir="-0.4 0.6 -1" directional="true"/>',
        '    <geom name="floor" type="plane" size="12 12 0.1" material="grid" contype="0" conaffinity="0"/>']
for n in ("Mount_Pedestal", "Track_Rails", "Track_Carriage", "Turntable_Base", "Turntable_Top", "Link_0_Base"):
    if n in P:
        out.append(f'    <geom type="mesh" mesh="{n}" rgba="{color(n)}" contype="0" conaffinity="0"/>')
indent = "    "
for bname, members, jn in BODIES:
    items = [part_inertia(n) for n in members if n in P]
    if bname == "Link_6_Gondola":
        items += [(mRider, r, box_I(mRider, 0.45, 0.42, 0.75)) for r in riders]
    m, c, I = combine(items)
    ox, oy, oz, zx, zy, zz, jmin, jmax, pose, speed, torque = J[jn]
    lo, hi = math.radians(jmin - pose), math.radians(jmax - pose)
    out.append(f'{indent}<body name="{bname}">')
    out.append(f'{indent}  <joint name="{jn}" type="hinge" pos="{f([ox, oy, oz])}" axis="{f([zx, zy, zz])}" range="{lo:.6g} {hi:.6g}" '
               f'limited="true" armature="{max(0.5, torque / 4000):.4g}" damping="{torque / 200:.4g}"/>')
    out.append(f'{indent}  <inertial pos="{f(c)}" mass="{m:.6g}" fullinertia="{f([I[0,0], I[1,1], I[2,2], I[0,1], I[0,2], I[1,2]])}"/>')
    for n in members:
        if n in P:
            out.append(f'{indent}  <geom type="mesh" mesh="{n}" rgba="{color(n)}" mass="0" contype="0" conaffinity="0"/>')
    if bname == "Link_6_Gondola":
        for k, r in enumerate(riders):
            out.append(f'{indent}  <geom name="rider{k+1}" type="ellipsoid" pos="{f(r + 0.2 * -fx)}" size="0.2 0.21 0.42" rgba="0.9 0.5 0.2 0.5" mass="0" contype="0" conaffinity="0"/>')
        # rider sensor frame: x = seat forward (tool axis), z = seat up (-flange x)
        R = np.column_stack([fz, np.cross(-fx, fz), -fx])
        w = math.sqrt(max(1e-12, 1 + R[0,0] + R[1,1] + R[2,2])) / 2
        q = [w, (R[2,1] - R[1,2]) / (4*w), (R[0,2] - R[2,0]) / (4*w), (R[1,0] - R[0,1]) / (4*w)]
        out.append(f'{indent}  <site name="rider" pos="{f(np.mean(riders, axis=0))}" quat="{f(q)}" size="0.05"/>')
    indent += "  "
for bname, _, _ in reversed(BODIES):
    indent = indent[:-2]
    out.append(f'{indent}</body>')
out += ['  </worldbody>', '  <actuator>']
for jn in sorted(J):
    torque = J[jn][10]
    kp = 12 * torque          # ~0.2 Tmax per degree of error
    out.append(f'    <position name="{jn}_servo" joint="{jn}" kp="{kp:.6g}" kv="{0.08 * kp:.6g}" forcerange="{-torque:.6g} {torque:.6g}" forcelimited="true" '
               f'ctrlrange="{math.radians(J[jn][6] - J[jn][8]):.6g} {math.radians(J[jn][7] - J[jn][8]):.6g}" ctrllimited="true"/>')
out += ['  </actuator>', '  <sensor>', '    <accelerometer name="rider_acc" site="rider"/>']
for jn in sorted(J):
    out.append(f'    <actuatorfrc name="{jn}_torque" actuator="{jn}_servo"/>')
out += ['  </sensor>', '</mujoco>']
pathlib.Path(__file__).with_name("robotic_arm_ride.xml").write_text("\n".join(out) + "\n")
meta = {jn: {"pose_deg": J[jn][8], "min_deg": J[jn][6], "max_deg": J[jn][7], "speed_dps": J[jn][9], "torque_Nm": J[jn][10]} for jn in J}
meta["_spec"] = {"gPeak": gPeak, "riders": nRiders, "riderMass": mRider}
pathlib.Path(__file__).with_name("joint_meta.json").write_text(json.dumps(meta, indent=1))
print("wrote robotic_arm_ride.xml")
