# 6-Axis Robotic Arm Ride

This repo holds the scripts, FeatureScript and data that built the **6-Axis Robotic Arm Ride** Onshape document:
<https://saas.onshape.com/documents/fdb55a122da594a648094528/w/7a0045c4fa1c9b73bff65e36>

The ride puts a two-seat gondola on the end of a 6-axis industrial robot. The project covers:

- Parametric custom features.
- Manufacturing assemblies built through REST.
- A wired control system routed with wire-routing features.
- MuJoCo and Isaac Sim ride simulations.
- Rendered ride movies.
- An onboard cable package made with Artifact.

## Before you run anything: read this

This code was written to build one specific document on one machine. It is a record of how the document was built, not a packaged tool. Expect to adjust things before it runs anywhere else.

- **The REST helper is included now.** Scripts reach Onshape through `lib/rc.py`, which uses `lib/osapi.py`. `osapi.py` used to live in a separate private project (`recip-saw/scripts`) and is now in this repo.
- **You need your own API keys.** Copy `.env.saas.example` to `.env.saas` and fill in your Onshape API keys, or set `ONSHAPE_ACCESS_KEY` and `ONSHAPE_SECRET_KEY` in the environment. The Artifact scripts in `onboard/` work the same way: copy `.env.artifact.example` to `.env.artifact`. Both `.env.*` files are gitignored and must never be committed.
- **The ids point at the original document.** `data/ids.json` holds the element, version and mate ids for document `fdb55a12…`. Builder scripts **write to that document**. To experiment, copy the document in Onshape, then update `did`, `wid` and the element ids in `data/ids.json`. Otherwise the scripts edit the original or fail with 403.
- **Some scripts expect a set working folder.** Most scripts find the repo root by themselves through a `ROOT` variable at the top of each file. A few use relative paths and must run from their own folder:
  - `elec/gen_panels.py`: run from `elec/`.
  - `onboard/gen_fs.py` and `onboard/measure.py`: run from `onboard/`.
  - `tables/split_tables.py`: run from the repo root.
- **Some scripts need remote machines or special software.**
  - `isaac/*.sh` and `movie/run_*.sh` run on a Brev L40S GPU box. The Isaac Sim containers there use paths under `/home/shadeform/`, and the ssh alias is set in each script. Edit these for your own box.
  - The Blender scripts (`render/`, `movie/preview_*.py`) run inside Blender 5.0.
- **Some inputs are not in the repo.** Generated media is gitignored (see below), so the movie and render steps rebuild them from Onshape exports. For example, `movie/export.py` creates the glTF files and `movie/build_usd.py` creates the USD files. Run each pipeline in order.
- **Wire routing reuses another document's features.** The routing features are used by reference from the wire-routing library document. Its microversion is `routing_mv` in `data/ids.json`. You need access to that document for `elec/wire_routing.py` to work.

## Setup

```bash
python3 -m venv .venv && . .venv/bin/activate
pip install -r requirements.txt          # Isaac Sim and Blender are separate installs
cp .env.saas.example .env.saas           # then fill in your keys
python assemblies/pose.py list           # quick read-only check: lists the ride positions
```

## Layout

| Folder | What is in it |
| --- | --- |
| `lib/` | Shared helpers. `osapi.py` handles REST calls and logs errors. `rc.py` handles document ids and counts API calls in `api_calls.txt`. `asmlib.py` builds assemblies. `addfeat.py` adds features. `table.py` holds table helpers. `fk.py` does forward kinematics. |
| `data/` | `ids.json` (document, element, mate and blob ids), `ride_program.json` (the 8 ride positions), `fence_extents.json` and `mfg_groups.json`. |
| `fs/` | v0.4 custom-feature family: Spec, 6-Axis Arm, Ride Seat End Effector and Mount Joint. `arm_ride.fs` is the concatenated studio. |
| `fs2/` | Purchased and fabricated items: robot links, gondola, pedestal, controls, foundation, safety fence and seat stations. `arm_ride2.fs` is the concatenated studio. |
| `tables/` | Custom table studios, split out of the geometry studios. |
| `features/` | The parameter sets pushed to each feature (`*_values.py` / `*.json`). Deploy and debug loops are in `fence_push.py`, `gondola_push.py` and `seat_push.py`. |
| `assemblies/` | REST assembly builders: `build_top.py` (RC-000), `build_rc200.py`, `build_rc330*.py`, `build_rc500.py`, `build_fence.py`, `build_seats.py`, `build_seat_mates.py`, `build_ride_asm.py` and `build_mfg_*.py`. Also `pose.py` (drives the robot to a named position), `reinsert_moving.py`, `test_seat_mates.py`, `mfg_classify.py` and `plm_categories.py`. |
| `elec/` | Control system. `model.py` is the source of truth: devices, terminals, 152 panel wires and 10 cables. It feeds `gen_panels.py`, `field.py` (layout and trenches), `sync.py`, `wire_routing.py` (wire routing) and `schem.py` (the 23-sheet schematic). |
| `onboard/` | v0.18 onboard harness: the Artifact 3D CAD bridge, the `rideOnboardHarness` FeatureScript, routing and release scripts. |
| `artifact_export/`, `release_pkg/` | Artifact connection, BOM and netlist exports, plus the onboard cable package generator. |
| `mujoco/` | Exports from Onshape to MJCF, then runs the ride simulation (`sim.py`, `loads.py`, `play.py`). |
| `isaac/` | Builds and checks the URDF. Also holds the Isaac Sim smoke, test, record and view scripts and the Brev setup. |
| `movie/` | Isaac Sim movie pipeline: export, trajectory, build USD, cameras, render with `isaac_movie*.py`, HUD overlays, finish with ffmpeg, then upload as tabs. |
| `render/` | Blender 360 render (paused). |
| `share/` | Simulation report, ride program and KRL `ROBOTIC_ARM_RIDE.src`, control schematic and brake-study generators. |
| `docs/` | `variable-contract-proposal.md`: the feature variable contract and the design history. |

## Not in the repo

- API keys (`.env*`) and the Python virtual environment.
- Rendered frames, MP4s, glTF, STL and USD files, HDR skies, ZIP packages and PDFs. These are about 4.9 GB, and the finished results are already tabs in the Onshape document.
- The vendor robot data sheet.
