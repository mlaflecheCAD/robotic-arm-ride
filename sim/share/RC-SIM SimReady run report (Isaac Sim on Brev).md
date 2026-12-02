# RC-SIM SimReady run report - 6-Axis Robotic Arm Ride
2026-11-19. Onshape assembly **RC-SIM - 6-Axis Robotic Arm Ride (Isaac Sim)** published with the Onshape **SimReady Publisher**, then patched (repo sim/patch_usd.py: exact mass/CG/inertia, drive units, articulation root) and run in **NVIDIA Isaac Sim 5.1, GPU PhysX, on a Brev NVIDIA L4** (GCP g2-standard-4). Full ride program, 9 stations, 240 Hz, 38.4 s of ride in 23.7 s wall time. A CPU-fallback run gave identical numbers.

## What passed
- Gravity hold at HOME: sag 0.05 deg or less on every joint.
- Flange position within 1.8 - 2.5 mm of target at 8 of 9 stations.
- Forward kinematics consistency (sim link poses vs Onshape kinematics): 0.0035 mm.

## What failed - J4 drive saturates
| Joint | Peak torque (N m) | Max force set (N m) | Use | Max tracking error (deg) |
|---|---|---|---|---|
| J1 | 14 733 | 15 300 | 96 % | 7.27 |
| J2 | 31 188 | 49 400 | 63 % | 1.35 |
| J3 | 11 721 | 25 700 | 46 % | 0.24 |
| J4 | 920 | 900 | **saturated** | **34.09** |
| J5 | 5 079 | 6 700 | 76 % | 0.82 |
| J6 | 969 | 1 000 | 97 % | 1.91 |

At UNLOAD, J4 lags by 17 deg, so the flange is 84 mm off target. The max force values were ASSUMED (KUKA publishes no per-axis motor torque): 1.5 x (gravity + acceleration to full speed in 0.5 s). The J4 estimate missed the gondola's offset load in the dive and side roll.

## Station results
| Station | t (s) | Flange error (mm) |
|---|---|---|
| HOME | 3.0 | 1.8 |
| LOAD | 8.2 | 2.5 |
| LIFT | 10.9 | 2.1 |
| SWING LEFT | 14.4 | 1.9 |
| DIVE | 16.9 | 2.4 (J4 1.0 deg behind) |
| INVERSION | 23.2 | 1.9 |
| SIDE ROLL | 26.7 | 2.2 |
| SWING RIGHT | 29.4 | 2.1 |
| UNLOAD | 35.2 | **83.9** (J4 -17.0 deg) |

## Recommended fix (open task in this document)
In the SimReady Publisher panel on RC-SIM, change max force only (leave stiffness, damping, and velocity as they are):
- J4: 900 -> **2500 N m**
- J1: 15 300 -> **23 000 N m** (1.5x, headroom)
- J6: 1 000 -> **1 500 N m** (1.5x, headroom)

Then re-publish, run patch_usd.py on the new robot.usda, and re-run sim/isaac/run_box.sh on Brev.
Pass criteria: no joint above 80 % of max force, J4 tracking error under 2 deg, flange under 5 mm at all 9 stations including UNLOAD.

## Brev notes
The GCP L4 image ships a compute-only 580-server driver. Without the full driver, Isaac silently falls back to CPU ("no suitable CUDA GPU"). Fix: apt nvidia-driver-580-server-open, reboot, nvidia-ctk cdi generate, restart docker (sim/isaac/box_driver_580.sh).

## Movie
The tab "6-Axis Robotic Arm Ride - SimReady run at sunset (Isaac Sim).mp4" replays this run's joint angles on the SimReady export, in the October Venice sunset plaza, rendered in Isaac Sim 5.1 RTX on the same L4.
