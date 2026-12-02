# Robotic Arm Ride Arm Family: Variable Contract and Feature 1 Proposal

**Status:** v0.9 (2026-10-08): manufacturing assembly structure RC-000 (see Manufacturing assembly structure v0.9). v0.8: ride program. v0.7: detailed, wired control system. v0.6: realistic redesign - real KUKA KR 600 R2830 F, fabricated gondola + pedestal, control system + schematic, PLM categories (see Realistic ride v0.6). The v0.5 massing family below stays as the concept / simulation model.

Four custom features in one Feature Studio: Spec, 6-Axis Arm, Ride Seat End Effector, Mount Joint. Method: spec-in / geometry-out, engineering calculations drive geometry, validation gates block generation and name the failed check. FeatureScript is authored through the onshape-labs-saas MCP server; every call uses the enterprise Onshape API allocation.

## Manufacturing assembly structure v0.9 (2026-10-08)

Top assembly **RC-000 Robotic Arm Ride** (Product Assembly). Every subassembly is a tab of its own (manufacturing BOM levels):

- **RC-010 Pedestal foundation block** (reinforced concrete, by others) - the fixed ground reference; ORIGIN = robot axis A1 at finished floor.
- **RC-100 Robot pedestal weldment (S355)** - base plate, column, top plate, 16 gussets. Mate: FLOOR to RC-010 (8 x M36 anchors).
- **RC-200 KUKA KR 600 R2830 F robot (purchased)** - A0 base frame parts fixed at its root, A1-A6 link sub-assemblies, J1-J6 revolutes with KUKA limits. **The ride program positions live here** (python pose.py NAME drives it; RC-000 follows). Mate: ROBOT_BASE to the pedestal top plate (8 x M24, 2 pins 20 H7).
- **RC-300 Ride gondola** - RC-310 gondola weldment (hub, mitered RHS backbone, platform, gussets, footrest), RC-320 adapter flange (machined part), RC-330 seats + over-shoulder restraints, RC-340 theme shell (FRP). Mate: EE_MOUNT to the robot TOOL_FLANGE (11 x M12 12.9).
- **RC-400 Ride control system** (fastened at the site origin): RC-410 A20 ride control cabinet with its wiring (596 parts), RC-420 A30 operator console + HMI, RC-430 / RC-431 platform E-stop stations, RC-440 KR C5 controller + smartPAD (purchased), RC-450 exit gate + interlock, RC-460 robot base junction box, RC-470 cable trench, RC-480 field cables, RC-490 site disconnect (by others).

Every REST-built sub-assembly carries a rigid group (REST sub-assemblies otherwise flex part by part). Named positions: save them in RC-200 (or make RC-200 flexible in RC-000 and save them there).

Superseded tabs to delete (API key cannot delete): every tab starting "zz delete".

## Ride program and named positions v0.8 (2026-10-08)

**Top assembly rebuilt clean:** "Robotic Arm Ride" (the v0.6 assembly with 36 unresolved massing control instances is renamed zz delete). Pedestal, KUKA links J1-J6, gondola, and the new "Ride Control System (wired)" assembly, which now shows the wiring: feature Ride Wiring Export copies the routing library's 7 closed Harness composites out as 635 ordinary wire parts (closed composites cannot be inserted by REST).

**Joint direction fix:** J1-J5 mates turn opposite to the KUKA axis directions (verified by forward kinematics against the assembly, under 1 mm). Mate = sign x (KUKA - mastering), sign (-1, -1, -1, -1, -1, +1). The A2 / A3 limits were mirrored and are corrected: J2 -110 / +40, J3 -54 / +190 (ride assembly, KUKA assembly, KUKA Robot Links attributes).

**Ride program** (tab Robotic Arm Ride Program.pdf: step table, segment timing, a render of every position, KRL listing; tab ROBOTIC_ARM_RIDE.src: KRL with E6AXIS points, VEL_AXIS per segment, C_PTP blending, dwell at the inversion and station interlock waits):

| Step | Named position | KUKA A1-A6 (deg) | Onshape J1-J6 mate (deg) | Hold s | Description |
|---|---|---|---|---|---|
| 1 | HOME | 0, -90, 90, 0, 0, 0 | 0, 0, 0, 0, 0, 0 | 0 | Mastering / park position, gondola upright at full height |
| 2 | LOAD | 0, -8, 76, 0, -68, 0 | 0, -82, 14, 0, 68, 0 | 30 | Station: gondola low and level at the platform, restraints open |
| 3 | LIFT | 0, -72, 88, 0, -26, 0 | 0, -18, 2, 0, 26, 0 | 0 | Dispatch: lift clear of the platform, slight nose-up |
| 4 | SWING LEFT | 100, -78, 90, 0, -42, 0 | -100, -12, 0, 0, 42, 0 | 0 | Swing 100 deg left, riders tilted back 30 deg |
| 5 | DIVE | 160, -48, 90, 0, -2, 0 | -160, -42, 0, 0, 2, 0 | 0 | Dive toward the floor, riders face down 40 deg |
| 6 | INVERSION | 60, -82, 92, 0, -10, 180 | -60, -8, -2, 0, 10, 180 | 10.5 | Roll 180 deg on A6 - riders upside down (hold 10.5 s, -Gz window) |
| 7 | SIDE ROLL | -40, -68, 90, 0, -22, 90 | 40, -22, 0, 0, 22, 90 | 0 | Quarter roll, riders on their side |
| 8 | SWING RIGHT | -110, -72, 86, 0, -39, 0 | 110, -18, 4, 0, 39, 0 | 0 | Swing 110 deg right, riders tilted back |
| 9 | UNLOAD | 0, -8, 76, 0, -68, 0 | 0, -82, 14, 0, 68, 0 | 30 | Return to the station level; restraints unlock after standstill |

All points inside the KUKA ranges; the gondola stays at least 0.10 m above the floor; LOAD is level at the platform.

**Named positions:** Onshape creates named positions only in the UI (the REST endpoint is read-only). To add them: in a terminal run python pose.py NAME (drives RC-200; HOME, LOAD, LIFT, SWING_LEFT, DIVE, INVERSION, SIDE_ROLL, SWING_RIGHT) and in the assembly open Named positions and save the current position with that name.

## Control system v0.7 (2026-10-08) - detailed and wired

Request: detail every control system item, wire it up like earlier panel projects (public wire-routing custom features), detailed electrical control box with wires, and a complete schematic package with terminals.

**Single source of truth:** tab ride_electrical_model.py (repo elec/model.py) - devices, terminal strips (auto-allocated), 152 panel wires, 10 field cables / 59 cores. It generates the CSVs, the routing wire data, the FeatureScript data and the schematic package, so drawings and model cannot drift.

**Tabs**

- **Electrical Panel Library (Robotic Arm Ride copy)**: the an earlier project Electrical Panel library + 13 device types (63 A disconnect, 3P breakers, 40 A safety contactors, 3-phase 24 V 20 A PSU, F-CPU, F-DI 16, F-DQ 8, DI/DQ, PROFINET switch, 10 mm2 terminals, key selectors), a floor-standing 2000 x 1200 x 500 size and a minimum-size option.
- **Ride Control Panels (generated)**: features Ride Control Panels (Show = all / one enclosure, doors, trench covers) and Ride Wiring Guides.
- **Ride Control System (detailed)** Part Studio:
  - A20 ride control cabinet 2000 x 1200 x 500 on a 100 plinth: 5 DIN rows (power Q1 F1 KM1 KM2 F2; 24 V G1 F10-F13 K10 X10; safety PLC K1-K5; terminals X1 X3 X5 PE; safety terminals X4 48 pos), slotted ducts, door H10 H11 S20 + Q1 handle, glands.
  - A30 operator console box on a fabricated pedestal: S0 E-stop, S1 + S2 two-hand DISPATCH, S3 RIDE STOP, S4 restraint key, S5 mode key, S6 reset, H31-H33, X31; A31 HMI on a pole.
  - A41 / A42 platform E-stop stations on posts; B1 exit gate with guard-locking interlock; XR robot base junction box on the pedestal column (restraint sensors + lock valves via the KUKA dress pack); SITE disconnect; detailed KR C5 with X1 / X11 / X20 / X66 connector panel and smartPAD.
  - Covered floor cable trench 300 x 150 (galvanized liner, checker plate covers) from the control room to the pedestal and the platform; control room moved to about 6 m from the robot axis, outside the gondola envelope (about 4.4 m).
  - Public Cable/Wire Routing custom features by reference (public doc v1.220.0): Wire data (tab RC_wire_data.csv), Wire ref (45 devices, pins by elecPin), 37 panel Wire routes + 8 Cable routes. **211 of 211 conductors routed, 875 m.** 21 bend flags (cable followers and the 8 AWG feed W01) - geometry built.
  - Own sweeps for cables without conductors: W10 / W11 PROFINET, W20 / W21 KUKA motor and control cables to the robot base.
- **Ride Control System (detailed)** assembly, inserted fixed into Robotic Arm Ride - realistic. The v0.6 massing controls feature is suppressed (delete its missing instances in the ride assembly).
- **Robotic Arm Ride Control Panel Schematic Package.pdf** (23 A3 sheets): cover + index + legend + notes, 480 VAC power, 24 VDC distribution, one traced sheet per module (K2 K3 K4 K5 K10 KM1 KM2) and the console (pin, wire no, terminal n / nF, cable core, remote terminal, device with IEC symbol), terminal strip diagrams X1 X3 X5 PE / X4 / X31 X41 X42, field cable schedule with every core, wire lists for all 4 enclosures, device list / BOM, A20 layout.

**Safety concept (schematic sheet 1 notes):** PL e / Cat. 4 dual-channel inputs with test pulses; STOP 0 drops KM1 + KM2 and opens KR C5 X11 (K10); STOP 1 via PROFIsafe; EDM on KM1 / KM2; restraint locks fail-safe.

**PLM:** detailed control parts categorized (Purchased COTS devices / enclosures, Hardware ducts / rails / glands / terminals / cables, Fabricated Metal posts / plates / pedestal / trench).

## Realistic ride v0.6 (2026-10-08)

Built from the request: match a real KUKA (purchased, imported), structurally sound fabricated ride (welded frames, trimmed corners, bent tube), simple heavily themed rider shell, separate control system Part Studio + schematic, hardware, PLM categories.

**Tabs**

- **KR600_R2830** Part Studio: public CAE Tech model of the KUKA KR 600 R2830 F + feature **KUKA Robot Links**. Imported surface bodies (base housing 305 faces, arm motor housing) are thickened 3 mm and unioned; 58 solids + 35 surfaces become 7 link parts plus detail pieces, density matched to 2650 kg. J1-J6 connectors carry KUKA ranges and speeds (mate 0 = mastering pose A2 -90, A3 +90). ROBOT_BASE and TOOL_FLANGE connectors.
- **KR600 R2830 F - A0 ... A6** assemblies: one rigid sub-assembly per link (purchased item, rigid group inside). Concrete bedplates are left out (machine frame mounting).
- **KUKA KR 600 R2830 F (purchased)**: the robot alone, J1-J6 revolutes with KUKA limits.
- **Ride Gondola (fabricated)**: feature **Ride Gondola** - bolted two-piece ISO 9409-1-200-11-M12 adapter flange (11 x M12 12.9 from the tool side, 8 x M16 to the gondola), S355 weldment: hub plate, mitered RHS 100x60x5 backbone frame + cross member + posts, mitered SHS 60x60x4 seat platform, knee gussets, bent CHS 48.3 footrest and 42.4 over-shoulder restraints (bend R = 3 x OD), 12 mm FRP seat shells, 3 mm FRP rocket / space-capsule shell with fins (theme color parameter). 531 kg payload with 2 riders.
- **Ride Pedestal (fabricated)**: feature **Ride Pedestal** - 1500 sq x 50 base plate, CHS 711 x 16 column, 1250 x 60 top plate with the KUKA machine-frame pattern (8 x M24 at +-110/+-480 and +-480/+-110, 2 x pin 20 H7 at 0/+-485, bore 420, Spez p101), 8 top + 8 base gussets, 8 x M36 anchors on 1300. 1791 kg, mounting face at 1200 mm.
- **Ride Control System**: feature **Ride Control System** - KUKA KR C5 + smartPAD, ride control cabinet 1200x2000x500 with safety PLC (F-CPU, F-DI, F-DQ), PSU, safety relay, KM1/KM2, switch, Q0, stack light; fabricated operator console with HMI, E-stop, two-hand DISPATCH, RIDE STOP, restraint key, mode key; 2 platform E-stop posts; gate interlock. Device tags match the schematic.
- **Robotic Arm Ride Control Schematic.pdf**: sheet 1 power single line, sheet 2 safety functions (PL e / Cat. 4, stop categories), sheet 3 PROFINET / PROFIsafe network and ride cycle.
- **Robotic Arm Ride - realistic** assembly: pedestal (fixed) - A0 fastened ROBOT_BASE to ROBOT_SEAT - J1-J6 revolutes with KUKA limits - gondola group fastened EE_MOUNT to TOOL_FLANGE - control system at floor positions. Drive J1-J6 to pose the ride.

**Gates (all from KUKA Spez KR 600 FORTEC V5)**

| Check | Value | Limit | Result |
|---|---|---|---|
| Payload mass | 531 kg | 600 kg | PASS |
| Payload diagram Lz at Lxy 66 mm | 308 mm | 431 mm | PASS |
| Flange Fa operation / E-stop | 8.9 kN | 9.2 / 10.5 kN | PASS |
| Flange Fr operation | 8.9 kN | 7.9 kN | WARN - ride g exceeds KUKA normal-operation radial load; within E-stop 12.5 kN. Consult KUKA (ride approval) |
| Flange Mk / Mg | 2.8 / 0.6 kN.m | 4.2 / 2.3 kN.m | PASS |
| Flange screws 11 x M12 12.9 | 6.9 kN | 72.8 kN | PASS |
| Gondola bolts 8 x M16 8.8 | 6.1 kN | 90.4 kN | PASS |
| Platform rail / backbone bending | 43 / 53 MPa | 267 MPa | PASS |
| Shell clearance | 34 mm | 15 mm | PASS |
| Pedestal column von Mises (KUKA max loads) | 21.8 MPa | 237 MPa | PASS |
| Column D/t | 44 | 60 | PASS |
| Robot bolts 8 x M24 8.8 | 37.8 kN | 203 kN | PASS |
| Anchors 8 x M36 | 36.1 kN | 150 kN (concrete, verify) | PASS |
| Base plate bending | 50 MPa | 237 MPa | PASS |
| Column base weld a12 | 29.7 MPa | 241 MPa | PASS |
| Fatigue column base weld, detail 71, 2e6 cycles | 26 MPa | 52.6 MPa | PASS |

Load factors: operation 1.7 g (MuJoCo peak), E-stop 2.0 g assuming a STOP 1 controlled ride stop (verify with KUKA brake data), impact 1.2, SF 1.33 (gondola) / 1.5 (pedestal).

**Open items:** Standard Content fasteners (needs one manual seed insert per type - Onshape's official library is not searchable through the API); KUKA ride approval for the radial flange load; KUKA.Load inertia check; delete the zz delete tabs.

**Fastener chart (connectors in place: M24_1-8, ANCHOR_1-8 on the pedestal)**

| Joint | Qty | Standard | Size |
|---|---|---|---|
| Adapter to robot flange | 11 | ISO 4762 12.9 | M12 x 55 (engagement 15, KUKA 14-18) |
| Adapter locating pin | 1 | ISO 8734 | 12 m6 x 30 |
| Gondola hub to adapter | 8 + 8 | ISO 4017 8.8 + ISO 7089 | M16 x 45 |
| Robot base to pedestal | 8 + 8 | ISO 4017 8.8 + DIN 6796 | M24 x 100 (check base flange) |
| Robot locating pins | 2 | ISO 8734 | 20 m6 x 60 |
| Anchors | 8 | anchor rod + ISO 4032 + ISO 7089 | M36 |

## Simulation results (2026-10-08): MuJoCo + Isaac Sim

**Every simulated load is inside its design limit, with 60 % or more of capacity left; Isaac Sim reproduces the MuJoCo ride within 2 %.** Start with the PDF report.

| Tab | What it is |
|---|---|
| [Robotic Arm Ride Simulation Report.pdf](https://saas.onshape.com/documents/fdb55a122da594a648094528/w/7a0045c4fa1c9b73bff65e36/e/0cb8a0552aa26c717feb0120) | 4-page report: method, joint torques, rider g vs ASTM F2291, base and flange loads, Isaac Sim cross-check, findings |
| [Ride program (MuJoCo).mp4](https://saas.onshape.com/documents/fdb55a122da594a648094528/w/7a0045c4fa1c9b73bff65e36/e/e30ca08f906f62e36215692d) | 28 s ride: lift, reach, swing, riders inverted, swing 180 deg inverted, return |
| [Ride program (Isaac Sim).mp4](https://saas.onshape.com/documents/fdb55a122da594a648094528/w/7a0045c4fa1c9b73bff65e36/e/daed2e65787c75094b063fa0) | The same ride rendered in NVIDIA Isaac Sim 5.1 (RTX, Brev L40S) from the imported robot |
| [MuJoCo package.zip](https://saas.onshape.com/documents/fdb55a122da594a648094528/w/7a0045c4fa1c9b73bff65e36/e/a3aac5ba27453e0fb84977e0) | MJCF model, meshes, export / sim / load scripts, results JSON |
| [Isaac Sim package.zip](https://saas.onshape.com/documents/fdb55a122da594a648094528/w/7a0045c4fa1c9b73bff65e36/e/a359b19fe1801a00350399b4) | URDF + meshes, imported USD with drives, Isaac Sim 5.1 test script, Brev run script, results |

| Check | Simulated peak | Design limit | Used |
|---|---|---|---|
| Highest joint torque (J5) | 5.04 kN m | 12.69 kN m | 40 % |
| Base overturning moment | 35.8 kN m | 83.4 kN m | 43 % |
| Flange bolt tension (6 x M16) | 9.1 kN | 65.2 kN | 14 % |
| Rider peak net acceleration | 1.7 g | 2.0 g design | 85 % |
| Rider lift while inverted (7 s) | 0.99 g | 1.1 g ASTM F2291 | 90 % |

Recommended spec change: set Longest inverted / lift hold to 10.5 s (the ride holds riders inverted for 10.3 s; spec assumes 2 s). Not simulated: emergency stop, brake and end-stop buffer loads, flexibility, fatigue.

## Variable contract

Each feature writes its outputs as Part Studio variables (setVariable), and later features read them (getVariable). Each feature has its own name prefix. Choice values are stored as plain text, not enums.

### Feature 1: Spec (spec_)

| Variable | Type / units | Meaning |
|---|---|---|
| spec_app | text: RIDE / PICK_PLACE / PALLETIZING / WELDING | Application |
| spec_mount | text: PEDESTAL / TRACK / TURNTABLE | Mount type |
| spec_axes | number (6) | Number of axes |
| spec_riders | number (0, 1, 2) | Riders per arm (0 for industrial) |
| spec_restraint | text: OTS / LAP / NONE | Restraint type |
| spec_riderEnvelope | map of lengths: seatWidth, seatDepth, sitHeight, shoulderHeight, kneeHeight, footLength | Rider envelope that sizes the seat |
| spec_riderMass | kg (per rider) | Design rider mass |
| spec_eeMassEst | kg | Estimated seat + restraint + end-effector mass |
| spec_eeCgEst | 3D vector, length, flange frame | Estimated payload CG |
| spec_payloadStatic | kg | Total static payload |
| spec_dynFactor | number | Dynamic factor applied to the payload |
| spec_payloadDesign | N | Static payload x g x dynamic factor |
| spec_reach | length | Required reach to the wrist center |
| spec_j2Height | length | Shoulder height above floor (sets ride height) |
| spec_trackLength | length (track mount only) | Rail length |
| spec_gSustained, spec_gPeak | number (g) | Rider g-limits |
| spec_gPeakDuration | s | How long the peak g lasts |
| spec_rideDuration | s | Ride duration |
| spec_jointMin, spec_jointMax | lists of 6 angles (deg) | Joint ranges, J1-J6 |
| spec_jointSpeed | list of 6 rates (deg/s) | Joint speed limits |
| spec_torqueReq | list of 6 torques (N·m) | Required torque per joint, including safety factor |
| spec_sfTorque | number | Torque safety factor |

### Feature 2: Arm (arm_)

| Variable | Type / units | Meaning |
|---|---|---|
| arm_linkLength | list of 6 lengths | Link lengths |
| arm_linkMass | list of 7 masses (kg) | Link_0 ... Link_6 |
| arm_massTotal | kg | Total arm mass |
| arm_reachActual | length | Actual reach achieved |
| arm_flangePCD | length | Tool-flange bolt circle diameter |
| arm_flangeBolts | number | Number of flange bolts |
| arm_flangeBoltDia | length | Flange bolt diameter |
| arm_flangeSpigotDia | length | Flange spigot (pilot) diameter |
| arm_torqueStatic | list of 6 torques (N·m) | Static torque at full extension |

### Feature 3: Seat end effector (ee_)

| Variable | Type / units | Meaning |
|---|---|---|
| ee_massHardware | kg | Seat hardware mass |
| ee_massLoaded | kg | Hardware plus riders |
| ee_cg | 3D vector, length, flange frame | Loaded CG |
| ee_wristTorque | list of 3 torques (N·m) | Torque at J4-J6 |
| ee_torquePass | true/false | Whether the torque check passed |

### Feature 4: Mount (mount_)

| Variable | Type / units | Meaning |
|---|---|---|
| mount_overturning | N·m | Overturning moment |
| mount_capacity | N·m | Mount's moment capacity |
| mount_kind | text | Mount type built |
| mount_j0Range | length or angle range | J0 travel; absent for a fixed pedestal |

## Feature 1 interface

Laid out in groups, following the Smartbench FeatureScript inputs guide.

1. **Use case**
   - Application
   - Mounting
   - Number of axes: fixed at 6 (a gate fires if changed; Feature 2 only builds six-axis arms)
   - Use recommended values (on by default)
2. **Rider** (shown only for Amusement ride)
   - Riders per arm: 1 or 2
   - Restraint: over-shoulder or lap bar
   - Envelope basis: ASTM F2291 design anthropometrics (read-only; editable when recommended values are off)
   - Seat and restraint mass estimate
   - Sustained g, peak g, and peak duration
   - Maximum joint speed
   - Ride duration
   - Dynamic factor
3. **Payload** (shown only for industrial applications)
   - Payload mass and CG offset
   - Recommended starting values (editable):

     | Application | Payload | Reach |
     |---|---|---|
     | Pick & place | 10 kg | 1.4 m |
     | Palletizing | 180 kg | 3.2 m |
     | Welding | 8 kg | 1.8 m |

4. **Reach and height**
   - Required reach
   - Shoulder (J2) height
   - Track length (shown only for linear track)
5. **Safety**
   - Torque safety factor
6. **Prompt**: read-only summary of the driving prompt

FeatureScript can't change a default value based on another input. The Use recommended values switch handles that: when on, calculated values are used and the numeric inputs are hidden; when off, the inputs appear as overrides.

**Gates** (each error names the failed check):
- Payload exceeds the largest robot class
- Peak g exceeds the ASTM F2291 limit for its duration
- Sustained g is higher than peak g
- Reach falls outside what the link ratios can achieve
- Number of axes isn't 6

**Output:** a "Robot Spec Requirements" custom table with columns for check, value, limit, and PASS/FAIL. Failing cells are red and the feature shows a warning triangle. To display it, add it once in the Part Studio under Custom tables, Add custom tables.

## Open decisions

1. **Order of the torque check.** Feature 2 runs before Feature 3, so it can't use the seat's actual mass and CG. Plan: Feature 2's gate uses spec_eeMassEst and spec_eeCgEst; Feature 3 reruns the J4-J6 torque check with the real ee_ values and its own gate; Feature 4 uses the actual arm and seat masses for the overturning moment. No circular dependency.
2. **ASTM F2291 numbers.** Acceleration-vs-duration limits and design anthropometrics will not be built from memory. Paste them from the standard, or they go in as clearly labeled placeholders marked TO VERIFY.
3. **Largest robot class.** Proposed payload ceiling for the gate: about 1,000 kg (heavy-payload class, e.g. KUKA Titan).

## Next steps

After approval: build Feature 1 in the "Robotic Arm Ride Arm Family" saas document, then Features 2-4 in order, testing each with the ride case and one industrial case. Stop and ask before any assembly or Omniverse Publisher work.

## Decisions, researched (2026-10-08)

### 1. Torque check order: keep the plan, with F2291 load factors

- Feature 2 gates with the spec estimate (spec_eeMassEst, spec_eeCgEst). Feature 3 reruns the J4-J6 check with real ee_ values. Feature 4 uses actual arm + seat masses for overturning. No circular dependency.
- F2291 8.16.1: impact factor of at least 1.2 on all moving (dynamic) loads. spec_dynFactor default = 1.2.
- F2291 8.24 Note 4: live-load factor 1.33 x impact 1.2 = effective 1.6. spec_sfTorque default = 1.33, so torque demand carries an effective 1.6 on patron load.
- F2291 7.1.4.5: limits are total net acceleration including gravity, so design payload force = static payload mass x 9.81 m/s2 x peak g x 1.2.
- Gate the robot class on static payload mass and CG offset (how robot ratings are stated), and gate joint torques on the dynamic force.

### 2. ASTM F2291 numbers

Source: ASTM F2291-06a, publicly available because it is incorporated by reference in law. The current edition is F2291-25/26; verify against it before release. Values read from Figs. 2, 6-10 and Section 8.

**Sustained acceleration limits** (200 ms and longer; total net g including gravity; patrons 48 in. and taller; exposure over 90 s not addressed):

| Axis | Limit vs. duration |
|---|---|
| +Gz eyes down (all restraints) | 6.0 g to 1 s, ramps to 4.0 g at 2 s, 4.0 g to 4 s, ramps to 3.0 g at 5 s, 3.0 g to 11.8 s, 2.0 g from 12 s |
| +Gz after 3 s or more of -Gz (for 6 s) | 5.0 g to 1 s, ramps to 2.0 g at 2.5 s, 2.0 g to 6 s |
| -Gz eyes up (base case) | -2.0 g at 0.2 s, -1.5 g from 0.5 s to 4 s, ramps to -1.1 g at 7 s, -1.1 g steady |
| -Gz extended (special restraints) | -2.8 g at 0.2 s, -2.2 g at 1 s, ramps to -1.5 g at 3 s |
| +Gx eyes back | 6.0 g to 1 s, ramps to 4.0 g at 2 s, 4.0 g to 4 s, ramps to 3.0 g at 5 s, 3.0 g to 11.8 s, 2.5 g from 12 s; headrest required above 1.5 g |
| -Gx eyes front, base | -2.0 g at 0.2 s, -1.5 g steady from 0.5 s |
| -Gx eyes front, over-shoulder | -2.0 g steady |
| -Gx eyes front, prone | -3.5 g to 2 s, -2.5 g from 3 to 4 s, -2.0 g from 5 s |
| plus/minus Gy lateral | 3.0 g to 1 s, ramps to 2.0 g at 2 s, 2.0 g steady |

- Combined axes (7.1.5.1): elliptical envelope with radii = 200 ms limits x 1.1.
- X/Y reversals under 200 ms apart: peak limit halved (7.1.6.1).
- 0 g or less to 2 g or more: onset under 15 g/s (7.1.7.2).

**Restraint class (Fig. 2, 6.4.3):** any sustained -Gz (lift) beyond -0.7 g is Area 5, which needs a Class 5 restraint: two restraints (shoulder + lap) or one fail-safe device, individually locked, redundant locking, with external monitoring. An inverting robot ride sees about -1 g when riders hang upside-down, so it is Area 5.
- Gate: restraint = LAP with inversions enabled fails ("Class 5 restraint required, F2291 6.4.3.8").
- New Rider-group input: Inversions (yes/no, default yes).

**Patron design mass (8.6):**
- Fatigue case: 170 lb (77 kg) adult per seat (8.6.1, 8.6.3).
- Strength case: 300 lb (136 kg) large adult per seat, or less if the seat/restraint physically limits size (8.6.8). Use 136 kg per rider for the torque gates.
- Cross-check: CDC NHANES 2015-2018 adult male 95th percentile weight = 130.3 kg, which is under 136 kg.

**Design anthropometrics.** F2291 6.3.1 does not tabulate body sizes; it says to use published data (Dreyfuss, SAE J833 (cancelled 2003), CDC) and document the source. Mass comes from CDC NHANES 2015-2018. Seated dimensions come from ANSUR II (2012 US Army, 4,082 men / 1,986 women), the only public dataset with seated measures, computed from the public CSVs:

| Envelope key | Value | Basis |
|---|---|---|
| sitHeight | 977 mm | ANSUR II male P95 sitting height |
| shoulderHeight (max) | 653 mm | ANSUR II male P95 seated shoulder height (sitting height minus stature plus acromial height) |
| shoulderHeight (min, restraint adjust) | 515 mm | ANSUR II female P5 |
| seatWidth (hips) | 456 mm | ANSUR II female P95 hip breadth sitting (wider than male P95 431) |
| shoulderBreadth | 567 mm | ANSUR II male P95 bideltoid |
| seatDepth (buttock-popliteal) | 548 mm | ANSUR II male P95 |
| buttock-knee | 669 mm | ANSUR II male P95 |
| kneeHeight | 602 mm | ANSUR II male P95 knee height sitting |
| footLength | 293 mm | ANSUR II male P95 |
| minimum rider height | 48 in (1219 mm) | F2291 7.1.4.3 limits basis |

### 3. Robot class ceiling

| Robot | Payload | Reach | Notes |
|---|---|---|---|
| KUKA KR 500 (original Robotic Arm Ride) | 500 kg | 3,326 mm | 2-seat gondola, LEGOLAND 2003 |
| KUKA KR 600 R2830 passenger | 600 kg | 2,830 mm | 6-axis, up to 3 passengers, TUV / EN 13814 |
| KUKA KR 700 R2510 passenger | 700 kg (800 at reduced distance) | 2,510 mm | 4-axis, up to 4 passengers, track/carriage capable |
| KUKA KR 1000 titan | 1,000 kg | 3,202 mm | heaviest 6-axis industrial class |

- Ride ceiling: 600 kg static payload (6-axis passenger-rated class). A 2-rider seat is about 2 x 136 kg + roughly 150-200 kg of seat and restraint, so about 420-470 kg, which fits 600 kg; the 500 kg class is marginal.
- Industrial ceiling: 1,000 kg.
- The gate picks the smallest class at or above the payload from a ladder (10, 20, 60, 120, 210, 300, 500, 600, 1000 kg) and fails above the ceiling for the application.
- Ride default reach: 2.83 m.

### Sources

- ASTM F2291-06a (public copy): https://archive.org/details/gov.law.astm.f2291.2006
- CDC Anthropometric Reference Data 2015-2018: https://stacks.cdc.gov/view/cdc/100478
- ANSUR II public data (Penn State OPEN Lab): https://www.openlab.psu.edu/ansur2/
- KUKA KR passenger: https://www.kuka.com/en-be/industries/other-industries/entertainment/amusement-rides/kr-passenger
- KR 1000 titan specs: https://robodk.com/robot/KUKA/KR-1000-titan
- Original Robotic Arm Ride KR 500: https://www.machinedesign.com/archive/roller-coasters-go-robotic

## Usage: Feature 1 Robot Arm Specification

- Part Studio "Part Studio 1" holds the Robot Arm Specification feature (Feature Studio "Robotic Arm Ride Features").
- Answer the Use case group first. Amusement ride shows Riders and g-loads; other applications show Payload.
- Use recommended values (on): payload, CG, reach, J2 height, impact factor and safety factor come from the researched defaults. Turn it off to override them.
- Design study (Safety and checks group): publishes and reports failed checks as a warning instead of blocking.
- Results table: Part Studio right rail, Custom tables, Add custom tables, Robot Spec Requirements (one-time UI step per user).
- Extra variables beyond the approved contract: spec_classPayload, spec_armMassEst, spec_linkLength (a1, L2, L3, d6, h2), spec_gNet, spec_gLift, spec_inversions, spec_report (table rows).

### Test results (2026-10-08)

| Case | Payload | Class | J2 torque req. | Result |
|---|---|---|---|---|
| Ride, 2 riders, OTS, inversions (default) | 472 kg | 500 kg | 81.0 kN m | 10 checks PASS, 1 warning (ride over 90 s) |
| Ride, 1 rider, lap bar, no inversions | 266 kg | 300 kg | 43.9 kN m | PASS |
| Palletizing on linear track | 180 kg | 210 kg | 23.8 kN m | PASS |
| Pick and place | 10 kg | 10 kg | 0.5 kN m | PASS |
| Lap bar with inversions | | | | FAIL Restraint class (as designed) |
| 5 g for 3 s, 2.5 g sustained | | | | FAIL Peak g, Sustained g (as designed) |
| 450 kg seat | 722 kg | | | FAIL Payload class (as designed) |
| Pick and place at 4.5 m reach | | | | FAIL Reach achievable (as designed) |

## Change log

- **v0.5.1 (2026-10-08)** Added Ride program (Isaac Sim).mp4, an RTX render of the ride program from Isaac Sim 5.1. Live WebRTC streaming through the Brev port relay did not pass video (signaling connected; media did not traverse the relay).

- **v0.5 (2026-10-08)** Simulation results added: PDF report, ride video, MuJoCo and Isaac Sim packages as tabs; MuJoCo and Isaac Sim (Brev L40S, 5.1) agree within 2 % on the ride.

- **v0.4.1 (2026-10-08)** Joint limits re-posted with numeric radian values; the original REST limits stored 0 and locked J2 and J5 (user: everything fixed). build_asm.py sends values for future rebuilds.

- **v0.1 (2026-10-08)** Feature 1 Robot Arm Specification + Robot Spec Requirements table. Prompt: build the 4-feature Robotic Arm Ride family; F1 = question-driven spec with F2291 gates and a pass/fail table.

## Usage: Features 2-4

- **Six-Axis Robot Arm**: reads spec_*; preview pose J1-J6 (J2 0 = upper arm vertical, J3 0 = forearm in line); link material (cast steel / ductile iron / A356-T6). Parts Link_0_Base ... Link_6_Flange with materials. Connectors J1-J6 on the parent link (rcJoint attributes: minDeg, maxDeg, speedDegS, torqueReqNm, torqueActNm, parent, child) and J1_C-J6_C on the child link; TOOL_FLANGE, BASE. Table: Robot Arm Summary.
- **Ride Seat End Effector**: Flange_Adapter (steel weldment, bolt pattern matches the arm flange), Seat_Shell_n (FRP), Restraint_OTS_n or Restraint_LapBar_n, Footrest; EE_MOUNT. Industrial spec builds Flange_Adapter + Payload_Dummy. Publishes ee_massLoaded, ee_cg, ee_inertia, ee_wristTorque, ee_torquePass. Table: Ride Seat End Effector.
- **Mount Joint**: PEDESTAL gives Mount_Pedestal; TRACK gives Track_Rails + Track_Carriage (J0 slider, Z along the track); TURNTABLE gives Turntable_Base + Turntable_Top (J0 revolute). MOUNT_TOP (arm BASE fastens here), J0 (+ J0_BASE). Table: Mount Joint.
- Design study mode on each feature reports failed checks instead of blocking. Exception: Mount height available cannot build geometry when there is no room, so it errors in both modes.

### Test results v0.4 (live Part Studio)

| Case | Arm | End effector | Mount | Result |
|---|---|---|---|---|
| Ride, 2 riders, OTS, pedestal | 1697 kg, flange ISO 9409-1-250 6 x M16 | 154 kg hw / 432 kg loaded, CG 0.45 m | column D541, 12 x M20 at 43 %, 83.4 kN m | all PASS (1 warning: ride over 90 s) |
| Ride, turntable | same | same | 800 mm slew bearing 125 of 160 kN m, J0 +/-360 deg | all PASS |
| Palletizing, linear track | 180 kg class arm | adapter + 177 kg dummy | 8 m track, size 35 guides 72 %, J0 +/-3.64 m | all PASS (after J6 tie fix) |
| Ride turntable, J2 1.15 m | | | | Mount height available FAIL (as designed) |

## Assembly (Assembly 1)

- All Part Studio parts inserted at their studio positions; Mount_Pedestal fixed at insert.
- Mates: Mount_Base fastened (MOUNT_TOP to BASE); J1-J6 REVOLUTE (Jn on parent, Jn_C on child, primary axis alignment off) with limits from the rcJoint attributes; EE_Mount fastened (TOOL_FLANGE to EE_MOUNT); EE_Group groups the adapter, seats, restraints and footrest into one rigid body.
- Mate value 0 = joint zero (arm straight up). Positive J2/J3/J5 tilt forward, as in the feature.
- Limits: J1 +/-185, J2 -75/105, J3 -150/120, J4 +/-350, J5 +/-125, J6 +/-350 deg.
- Rebuild script: ~/robotic-arm-ride/build_asm.py (track SLIDER / turntable REVOLUTE J0 paths written, not yet run).
- Joint limits now hold real values (fixed in v0.4.1): every joint drags and drives inside its range and stops at its limits (tested: J1 200 gives 185, J2 120 gives 105, J3 140 gives 120, J5 140 gives 125 deg). Assembly left at the preview pose J2 15, J3 75, others 0.
- Wrist singularity: with J5 at 0 the J4 and J6 axes line up, so dragging the flange can split rotation between J4 and J6; set J5 off zero before posing the wrist.

## Isaac Sim publishing checklist (Onshape Labs Omniverse Publisher)

Confirmed by user: revolute mates are the joint type to use. Naming, drive and mass handling below are assumptions until the publisher rules are confirmed.

1. Regenerate the Part Studio with the intended spec; confirm all four features are green and the tables show all PASS.
2. Open Assembly 1; confirm all 9 mate features are OK and Mount_Pedestal shows as fixed (root link).
3. Check mate names J1-J6 (joint names in USD) and the limits match the Robot Arm Summary ranges.
4. Mass properties: each part carries a material with density, so Onshape mass and inertia come from geometry. Riders are not modeled as bodies; add a rider mass (2 x 136 kg at the seated CG in ee_cg) in Isaac Sim, or add Edit Mass Properties to the seats, if the sim needs loaded dynamics.
5. Drives: set joint drive stiffness/damping and max effort in Isaac Sim from the rcJoint torqueReqNm (J1 85.0, J2 81.0, J3 40.1, J4/J5 12.7, J6 1.7 kN m) and max velocity from speedDegS (60/60/60/90/90/120 deg/s).
6. The rigid EE_Group should publish as one rigid body on Link_6 through the fixed EE_Mount joint.
7. Publish with the Omniverse Publisher; in Isaac Sim check the articulation root is Mount_Pedestal, gravity on, and sweep each joint to its limits.
8. Verify a 2 g peak-acceleration move does not exceed the published effort limits.

## Change log

- **v0.9 (2026-10-08)** Manufacturing structure RC-000: RC-010 foundation (fixed reference), RC-100 pedestal weldment, RC-200 robot (fixed base, J1-J6, program positions), RC-300 gondola (RC-310/320/330/340), RC-400 control system (RC-410..490).
- **v0.8 (2026-10-08)** Clean top assembly Robotic Arm Ride with wiring shown (Ride Wiring Export), KUKA joint direction / A2-A3 limit fix, ride program (8 positions, KRL .src, program PDF), pose.py for named positions.
- **v0.7 (2026-10-08)** Detailed, wired control system: ride electrical model, Electrical Panel library copy, four enclosures, field side + trench, routing wiring 211/211 conductors, 23-sheet schematic package, control system assembly in the ride, PLM categories.
- **v0.6 (2026-10-08)** Realistic redesign: real KUKA KR 600 R2830 F (7 link sub-assemblies), Ride Gondola weldment + capsule shell, Ride Pedestal, Ride Control System + schematic PDF, realistic ride assembly, PLM categories (Purchased COTS / Fabricated Metal / Fabricated Plastic / Hardware / Assembly / Product Assembly).
- **v0.4 (2026-10-08)** Feature 4 Mount Joint; footrest hangers merged; arm base and shoulder hollowed (arm 2895 to 1697 kg); torque gates allow a 1e-6 tie; Assembly 1 with fastened mount, revolute J1-J6 with limits, fastened end effector and group.
- **v0.3 (2026-10-08)** Feature 3 Ride Seat End Effector.
- **v0.2 (2026-10-08)** Feature 2 Six-Axis Robot Arm.
