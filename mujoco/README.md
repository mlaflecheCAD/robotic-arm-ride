# Robotic Arm Ride quick MuJoCo check

Built from the live Onshape Part Studio (doc fdb55a12, saas). qpos = 0 is the Part Studio preview pose
(J2 15, J3 75 deg); joint limits, servo torque caps (spec_torqueReq) and speeds come from the rcJoint attributes.
Riders: 2 x 136 kg boxes on the gondola. Masses and inertias: Onshape mass properties (part materials).

    cd ~/robotic-arm-ride
    .venv/bin/python mujoco/export_onshape.py   # re-pull meshes + mass + joints after a design change
    .venv/bin/python mujoco/build_mjcf.py       # write robotic_arm_ride.xml
    .venv/bin/python mujoco/sim.py              # hold, limit sweep, ride program -> sim_report.json + ride_program.mp4
    cd mujoco && ../.venv/bin/mjpython play.py  # live viewer looping the ride
    ../.venv/bin/mjpython -m mujoco.viewer --mjcf=robotic_arm_ride.xml   # free play: Control panel sliders drive each servo

Not modeled: collisions (all geoms contype 0), motor/gearbox dynamics, joint friction beyond a damping term, flexibility.
