"""Render the Robotic Arm Ride ride program in Isaac Sim (RTX, headless) to JPEG frames for a video.
  ./python.sh /robotic_arm_ride/isaac_record.py        -> /robotic_arm_ride/frames/f_00000.jpg ... (30 fps)"""
import json, math, os, pathlib
from isaacsim import SimulationApp
W_PX, H_PX, FPS = 1280, 720, 30
app = SimulationApp({"headless": True, "width": W_PX, "height": H_PX, "renderer": "RayTracedLighting"})
import numpy as np, omni.usd
from pxr import UsdLux, UsdPhysics, Gf, UsdGeom
from PIL import Image
from isaacsim.core.api import World
from isaacsim.core.prims import SingleArticulation as Articulation
from isaacsim.core.utils.types import ArticulationAction
from isaacsim.core.utils.viewports import set_camera_view
from isaacsim.sensors.camera import Camera
D = pathlib.Path(__file__).parent / "robotic_arm_ride_urdf"
OUT = pathlib.Path(__file__).parent / "frames"; OUT.mkdir(exist_ok=True)
for f in OUT.glob("*.jpg"): f.unlink()
meta = json.loads((D / "joint_meta.json").read_text())
JN = [f"J{k}" for k in range(1, 7)]
pose = np.array([meta[j]["pose_deg"] for j in JN]); vmax = np.array([meta[j]["speed_dps"] for j in JN])
omni.usd.get_context().open_stage(str(D / "robotic_arm_ride.usd"))
for _ in range(20): app.update()
stage = omni.usd.get_context().get_stage()
root = next(str(p.GetPath()) for p in stage.Traverse() if p.HasAPI(UsdPhysics.ArticulationRootAPI))
dome = UsdLux.DomeLight.Define(stage, "/World/Dome"); dome.CreateIntensityAttr(900)
sun = UsdLux.DistantLight.Define(stage, "/World/Sun"); sun.CreateIntensityAttr(2500); sun.CreateAngleAttr(1.0)
UsdGeom.Xformable(sun.GetPrim()).AddRotateXYZOp().Set(Gf.Vec3f(-45, 20, 30))
DT = 1 / 120
world = World(stage_units_in_meters=1.0, physics_dt=DT, rendering_dt=DT)
world.scene.add_default_ground_plane()
arm = world.scene.add(Articulation(prim_path=root, name="robotic_arm_ride"))
cam = Camera(prim_path="/World/RecCam", resolution=(W_PX, H_PX), frequency=FPS)
world.reset()
cam.initialize()
cam.set_focal_length(2.2)
set_camera_view(eye=[8.0, -8.5, 5.2], target=[1.0, 0.0, 2.4], camera_prim_path="/World/RecCam")
order = [list(arm.dof_names).index(j) for j in JN]
WPTS = [(pose, 0), ([0, -20, 80, 0, 0, 0], 0.5), ([0, 30, 30, 0, 60, 0], 0.5), ([90, 30, 30, 0, 60, 0], 0),
        ([90, 10, 80, 0, 0, 0], 0.5), ([90, 10, 80, 180, 0, 0], 2.0), ([-90, 10, 80, 180, 0, 0], 0),
        ([-90, 10, 80, 0, 0, 0], 0.5), (pose, 1.0)]
WPTS = [(np.array(w, float), dw) for w, dw in WPTS]
seq = []
for (a, _), (b, dw) in zip(WPTS[:-1], WPTS[1:]):
    T = max(0.5, float(np.max(1.875 * np.abs(b - a) / vmax))); n = int(T / DT)
    for k in range(n):
        s = (k + 1) / n; seq.append(a + (b - a) * (10*s**3 - 15*s**4 + 6*s**5))
    seq += [b] * int(dw / DT)
for _ in range(90):                       # RTX warm-up so the first frames are lit
    world.step(render=True)
every = int(round(1 / (FPS * DT)))
nf = 0
for i, t in enumerate(seq):
    q = np.zeros(arm.num_dof); q[order] = np.radians(t - pose)
    arm.apply_action(ArticulationAction(joint_positions=q))
    render = i % every == 0
    world.step(render=render)
    if render:
        rgba = cam.get_rgba()
        if rgba is not None and rgba.size:
            Image.fromarray(np.asarray(rgba)[:, :, :3].astype(np.uint8)).save(OUT / f"f_{nf:05d}.jpg", quality=90); nf += 1
print(f"[rec] wrote {nf} frames to {OUT}", flush=True)
app.close()
