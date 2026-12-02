"""Livestream the Robotic Arm Ride in Isaac Sim (WebRTC). Opens robotic_arm_ride.usd (drives set) and loops the ride program.
Connect with the Isaac Sim WebRTC Streaming Client to this server's IP (ports 49100/tcp, 47998/udp)."""
import json, math, pathlib, sys
from isaacsim import SimulationApp
app = SimulationApp({"width": 1280, "height": 720, "window_width": 1920, "window_height": 1080, "headless": True,
                     "hide_ui": False, "renderer": "RaytracedLighting", "display_options": 3286})
from isaacsim.core.utils.extensions import enable_extension
import os
# behind a relay or tunnel the client reaches the stream at an address other than this host's: advertise that one
app.set_setting("/app/livestream/publicEndpointAddress", os.environ.get("PUBLIC_EP", "127.0.0.1"))
app.set_setting("/app/livestream/port", 49100)
# Kit 107 / livestream 7.x reads the advertised address and ports from the livestream.app extension settings
_ep = os.environ.get("PUBLIC_EP", "127.0.0.1")
for _k, _v in (("publicIp", _ep), ("signalPort", 49100), ("streamPort", 47998)):
    app.set_setting(f"/exts/omni.kit.livestream.app/primaryStream/{_k}", _v)
app.set_setting("/app/window/drawMouse", True)
enable_extension("omni.kit.livestream.webrtc")
import numpy as np, omni.usd
from isaacsim.core.api import World
from isaacsim.core.prims import SingleArticulation as Articulation
from isaacsim.core.utils.types import ArticulationAction
from isaacsim.core.utils.viewports import set_camera_view
D = pathlib.Path(__file__).parent / "robotic_arm_ride_urdf"
meta = json.loads((D / "joint_meta.json").read_text())
JN = [f"J{k}" for k in range(1, 7)]
pose = np.array([meta[j]["pose_deg"] for j in JN]); vmax = np.array([meta[j]["speed_dps"] for j in JN])
omni.usd.get_context().open_stage(str(D / "robotic_arm_ride.usd"))
for _ in range(20): app.update()
stage = omni.usd.get_context().get_stage()
from pxr import UsdPhysics
root = next(str(p.GetPath()) for p in stage.Traverse() if p.HasAPI(UsdPhysics.ArticulationRootAPI))
DT = 1 / 120
world = World(stage_units_in_meters=1.0, physics_dt=DT, rendering_dt=DT)
world.scene.add_default_ground_plane()
arm = world.scene.add(Articulation(prim_path=root, name="robotic_arm_ride"))
world.reset()
set_camera_view(eye=[7.5, -7.5, 5.0], target=[1.0, 0.0, 2.2])
order = [list(arm.dof_names).index(j) for j in JN]
W = [(pose, 0), ([0, -20, 80, 0, 0, 0], 0.5), ([0, 30, 30, 0, 60, 0], 0.5), ([90, 30, 30, 0, 60, 0], 0),
     ([90, 10, 80, 0, 0, 0], 0.5), ([90, 10, 80, 180, 0, 0], 2.0), ([-90, 10, 80, 180, 0, 0], 0),
     ([-90, 10, 80, 0, 0, 0], 0.5), (pose, 2.0)]
W = [(np.array(w, float), dw) for w, dw in W]
def program():
    for (a, _), (b, dw) in zip(W[:-1], W[1:]):
        T = max(0.5, float(np.max(1.875 * np.abs(b - a) / vmax))); n = int(T / DT)
        for k in range(n):
            s = (k + 1) / n; yield a + (b - a) * (10*s**3 - 15*s**4 + 6*s**5)
        for _ in range(int(dw / DT)): yield b
print("[view] streaming - connect the WebRTC client to this host", flush=True)
while app.is_running():
    for t in program():
        if not app.is_running(): break
        q = np.zeros(arm.num_dof); q[order] = np.radians(t - pose)
        arm.apply_action(ArticulationAction(joint_positions=q))
        world.step(render=True)
app.close()
