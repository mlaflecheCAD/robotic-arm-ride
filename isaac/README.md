# Robotic Arm Ride for Isaac Sim (URDF route)

Same data as the MuJoCo check (Onshape doc fdb55a12): meshes, Onshape mass properties, J1-J6 frames, spec limits,
torque caps (spec_torqueReq) and speeds; 2 x 136 kg riders lumped into link6_gondola; fixed frame rider_site (x fwd, z up).
Zero joint angle = Part Studio preview pose: spec angle = URDF angle + pose (J2 +15 deg, J3 +75 deg).
Verified against the MJCF: identical moving mass (1760.8 kg) and gondola CG at test poses.

On the Brev box:
    cd ~/robotic_arm_ride && ./run_on_brev.sh            # headless: import -> robotic_arm_ride.usd, hold / sweep / ride -> isaac_report.json
GUI (streaming): run Isaac Sim with ./runheadless.sh in the container, connect the Isaac Sim WebRTC Streaming Client,
then File > Open robotic_arm_ride_urdf/robotic_arm_ride.usd (drives already set) or File > Import the URDF.
