"""Interactive MuJoCo viewer that loops the ride program.
macOS:  cd ~/robotic-arm-ride/mujoco && ../.venv/bin/mjpython play.py
Free play (drag joints with the Control sliders): ../.venv/bin/mjpython -m mujoco.viewer --mjcf=robotic_arm_ride.xml"""
import json, math, pathlib, time
import numpy as np, mujoco, mujoco.viewer
HERE = pathlib.Path(__file__).parent
m = mujoco.MjModel.from_xml_path(str(HERE / "robotic_arm_ride.xml")); d = mujoco.MjData(m)
meta = json.loads((HERE / "joint_meta.json").read_text())
JN = [f"J{k}" for k in range(1, 7)]
pose = np.array([meta[j]["pose_deg"] for j in JN]); vmax = np.array([meta[j]["speed_dps"] for j in JN])
act = [m.actuator(f"{j}_servo").id for j in JN]
W = [(pose, 0), ([0, -20, 80, 0, 0, 0], 0.5), ([0, 30, 30, 0, 60, 0], 0.5), ([90, 30, 30, 0, 60, 0], 0),
     ([90, 10, 80, 0, 0, 0], 0.5), ([90, 10, 80, 180, 0, 0], 2.0), ([-90, 10, 80, 180, 0, 0], 0),
     ([-90, 10, 80, 0, 0, 0], 0.5), (pose, 1.0)]
W = [(np.array(w, float), dw) for w, dw in W]
def program():
    for (a, _), (b, dwell) in zip(W[:-1], W[1:]):
        T = max(0.5, float(np.max(1.875 * np.abs(b - a) / vmax)))
        n = int(T / m.opt.timestep)
        for k in range(n):
            s = (k + 1) / n
            yield a + (b - a) * (10 * s**3 - 15 * s**4 + 6 * s**5)
        for _ in range(int(dwell / m.opt.timestep)):
            yield b
with mujoco.viewer.launch_passive(m, d) as v:
    while v.is_running():
        for t in program():
            if not v.is_running():
                break
            t0 = time.time()
            for i, a in enumerate(act):
                d.ctrl[a] = math.radians(t[i] - pose[i])
            mujoco.mj_step(m, d)
            if int(d.time / m.opt.timestep) % 16 == 0:
                v.sync()
            dt = m.opt.timestep - (time.time() - t0)
            if dt > 0:
                time.sleep(dt)
