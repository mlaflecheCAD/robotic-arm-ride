# RC-SIM - 6-Axis Robotic Arm Ride for Isaac Sim (SimReady Publisher)

Assembly **RC-SIM - 6-Axis Robotic Arm Ride (Isaac Sim)**, flat: 7 rigid bodies, 6 top-level revolutes, no sub-assemblies, no groups.
Built from Part Studio **RC-SIM Rigid Bodies** (features RC-SIM Import + RC-SIM Rigid Bodies in Feature Studio **RC-SIM FS**).
Rebuild: `python sim/mass_targets.py && python sim/build_sim.py fs|mass|asm|verify` (state in data/ids.json "sim").

| Body | Contents | Mass (kg) |
|---|---|---|
| BASE (fixed) | RC-010 foundation, RC-100 pedestal, KUKA A0 | 8907.8 |
| L1 | KUKA A1 rotating column | 943.3 |
| L2 | KUKA A2 link arm | 784.8 |
| L3 | KUKA A3 arm | 301.1 |
| L4 | KUKA A4 forearm | 163.0 |
| L5 | KUKA A5 in-line wrist | 75.9 |
| L6 | KUKA A6 flange + gondola + seat stations + 2 riders (136.078 kg each, Rider mass parameter) | 544.2 |

Left out: RC-400 controls, RC-500 fence, RC-350 onboard harness (cables, a few kg), restraint / lock mechanisms (rigid in L6).

**Joints J1..J6:** sim angle = KUKA angle - mastering (0, -90, 90, 0, 0, 0) deg, positive = right-hand rotation about the drawn axis
(no sign flips, unlike RC-200). Zero = mastering pose (arm up, forearm horizontal). Limits = KUKA limits - mastering:
J1 -185..185, J2 -40..110, J3 -190..54, J4 -350..350, J5 -120..120, J6 -350..350 deg. Verified: flange position = fk.py to 0.0 mm in 6 poses.

**Mass:** Onshape composites don't sum their constituents, so each body has a lumped density giving the exact mass; the Onshape CG is
geometric. Exact CG + inertia (ride frame, about CG) are in `mass_targets.json` and are applied to the USD by `patch_usd.py`.
Rider inertia is ASSUMED (diag 18, 18, 3 kg m2).

**SimReady Publisher panel (starting values, `drive_start_values.json`):**

| Joint | Stiffness (N m/rad) | Damping (N m s/rad) | Max force (N m) | Max velocity (deg/s = rad/s) |
|---|---|---|---|---|
| J1 | 1.0e6 | 1.21e5 | 15 300 | 80 = 1.396 |
| J2 | 2.56e7 | 6.43e5 | 49 400 | 75 = 1.309 |
| J3 | 1.41e7 | 3.33e5 | 25 700 | 70 = 1.222 |
| J4 | 1.0e6 | 2.56e4 | 900 | 70 = 1.222 |
| J5 | 4.15e6 | 7.73e4 | 6 700 | 70 = 1.222 |
| J6 | 1.0e6 | 2.52e4 | 1 000 | 110 = 1.920 |

- Max velocity: KUKA spec (Spez KR 600 FORTEC V5, 4.3 axis data R2830 F, speed with rated payload) - SPEC.
- Max force: KUKA publishes no per-axis motor torques. Value = 1.5 x (worst gravity torque + axis inertia x accel to full speed in 0.5 s) - ASSUMED.
  Spec cross-checks: J1 15.3 kN m vs foundation M(r) max 45.5 kN m; J6 1.0 kN m vs flange M(g) 2.31 (operation) / 5.6 (E-stop) kN m;
  L6 inertia about A6 = 159 kg m2 vs rated 300 kg m2.
- Stiffness sized to hold worst gravity torque within 0.05 deg - ASSUMED. Max force must stay above the gravity torque
  (J2 22.4 kN m, J3 12.3 kN m, J5 3.6 kN m) or the arm sags in Isaac.
- Units: the Publisher converts max velocity rad/s -> deg/s itself (CubeSat 2026-11-12); stiffness/damping are NOT converted (patch_usd.py does it).

**After publishing:** `python sim/patch_usd.py robot.usda` -> `robot_isaac.usda`:
exact MassAPI per body, angular drive stiffness/damping x pi/180 (the Publisher writes the per-rad panel value unconverted; USD wants per degree,
found on the CubeSat run 2026-11-12), ArticulationRootAPI on the fixed base joint. Check the printed prim matches before running.
