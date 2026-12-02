"""Cross-check the URDF against the MuJoCo MJCF: mass and rider-site position at test poses."""
import json, math, pathlib
import mujoco, numpy as np
H = pathlib.Path(__file__).parent
U = H / "robotic_arm_ride_urdf"
txt = (U / "robotic_arm_ride.urdf").read_text()
txt = txt.replace('<robot name="robotic_arm_ride">', f'<robot name="robotic_arm_ride"><mujoco><compiler meshdir="{U / "meshes"}" balanceinertia="false" discardvisual="false" fusestatic="false"/></mujoco>')
txt = txt.replace('filename="meshes/', 'filename="')
tmp = U / "_check.urdf"; tmp.write_text(txt)
mu = mujoco.MjModel.from_xml_path(str(tmp)); tmp.unlink()
mj = mujoco.MjModel.from_xml_path(str(H.parent / "mujoco" / "robotic_arm_ride.xml"))
du, dj = mujoco.MjData(mu), mujoco.MjData(mj)
print("moving mass urdf / mjcf:", round(sum(mu.body_mass[mu.body("link1_shoulder").id:]), 1), "/", round(sum(mj.body_mass[1:]), 1))
bu, bj = mu.body("link6_gondola").id, mj.body("Link_6_Gondola").id
for q in ([0, 0, 0, 0, 0, 0], [30, 20, -40, 10, 30, 5], [-90, -10, 5, 180, 0, 0]):
    qr = np.radians(q)
    for i, jn in enumerate(["J1", "J2", "J3", "J4", "J5", "J6"]):
        du.qpos[mu.jnt_qposadr[mu.joint(jn).id]] = qr[i]; dj.qpos[mj.jnt_qposadr[mj.joint(jn).id]] = qr[i]
    mujoco.mj_forward(mu, du); mujoco.mj_forward(mj, dj)
    print(q, "gondola COM urdf", np.round(du.xipos[bu], 4), "mjcf", np.round(dj.xipos[bj], 4), "diff mm", round(1000 * np.linalg.norm(du.xipos[bu] - dj.xipos[bj]), 2))
