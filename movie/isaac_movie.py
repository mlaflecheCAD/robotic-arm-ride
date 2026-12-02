"""Isaac Sim 5.1 RTX render of the Robotic Arm Ride ride program (headless, inside the container).
  ./python.sh /robotic_arm_ride/movie/isaac_movie.py [first last] [--pt]
Opens usd/robotic_arm_ride_movie.usd (animated links + gondola + dummies), adds an HDRI sky + sun, renders main 1920x1080 and an
onboard 640x360 picture-in-picture per frame from cams.json -> frames/main_#####.jpg, frames/pip_#####.jpg"""
import json, pathlib, sys
from isaacsim import SimulationApp
PT = "--pt" in sys.argv
args = [a for a in sys.argv[1:] if not a.startswith("--")]
app = SimulationApp({"headless": True, "width": 1920, "height": 1080, "renderer": "PathTracing" if PT else "RayTracedLighting"})
import numpy as np, carb, omni.usd, omni.timeline, omni.client
import omni.replicator.core as rep
from pxr import UsdLux, UsdGeom, Gf, Sdf, Usd
from PIL import Image
D = pathlib.Path(__file__).parent
OUT = D / "frames"; OUT.mkdir(exist_ok=True)
C = json.loads((D / "cams.json").read_text()); FPS = C["fps"]; N = len(C["main"])
f0, f1 = (int(args[0]), int(args[1])) if len(args) >= 2 else (0, N - 1)
omni.usd.get_context().open_stage(str(D / "usd" / "robotic_arm_ride_movie.usd"))
for _ in range(30): app.update()
stage = omni.usd.get_context().get_stage()
# ---- sky + sun ----
try:
    from isaacsim.storage.native import get_assets_root_path
except Exception:
    from isaacsim.core.utils.nucleus import get_assets_root_path
root = get_assets_root_path() or ""
sky = None
for cand in ["/NVIDIA/Assets/Skies/Clear/noon_grass_4k.hdr", "/NVIDIA/Assets/Skies/Clear/evening_road_01_4k.hdr",
             "/NVIDIA/Assets/Skies/Cloudy/champagne_castle_1_4k.hdr", "/NVIDIA/Assets/Skies/Clear/qwantani_4k.hdr"]:
    r, _ = omni.client.stat(root + cand)
    if r == omni.client.Result.OK: sky = root + cand; break
print("[movie] assets root", root, "sky", sky, flush=True)
dome = UsdLux.DomeLight.Define(stage, "/World/Sky"); dome.CreateIntensityAttr(1000 if sky else 600)
if sky: dome.CreateTextureFileAttr(sky); dome.CreateTextureFormatAttr("latlong")
else: dome.CreateColorAttr(Gf.Vec3f(0.62, 0.74, 0.92))
sun = UsdLux.DistantLight.Define(stage, "/World/Sun"); sun.CreateIntensityAttr(3200); sun.CreateAngleAttr(0.6)
sun.CreateColorAttr(Gf.Vec3f(1.0, 0.95, 0.86))
UsdGeom.Xformable(sun.GetPrim()).AddRotateXYZOp().Set(Gf.Vec3f(-52, 0, -35))
s = carb.settings.get_settings()
s.set("/rtx/post/aa/op", 3)                       # DLAA
s.set("/rtx/directLighting/sampledLighting/enabled", True)
s.set("/rtx/shadows/enabled", True); s.set("/rtx/ambientOcclusion/enabled", True); s.set("/rtx/reflections/enabled", True)
s.set("/rtx/indirectDiffuse/enabled", True)
s.set("/rtx/post/tonemap/op", 6)                  # ACES
if PT: s.set("/rtx/pathtracing/spp", 64); s.set("/rtx/pathtracing/totalSpp", 64); s.set("/rtx/pathtracing/optixDenoiser/enabled", True)
# ---- cameras ----
def make_cam(path, focal):
    cam = UsdGeom.Camera.Define(stage, path); cam.CreateFocalLengthAttr(focal); cam.CreateHorizontalApertureAttr(36.0)
    cam.CreateVerticalApertureAttr(20.25); cam.CreateClippingRangeAttr(Gf.Vec2f(0.05, 500)); return cam
cm, cp = make_cam("/World/CamMain", 28.0), make_cam("/World/CamPip", 16.0)
xm = UsdGeom.Xformable(cm.GetPrim()).AddTransformOp(); xp = UsdGeom.Xformable(cp.GetPrim()).AddTransformOp()
def look(op, eye, tgt, up):
    m = Gf.Matrix4d().SetLookAt(Gf.Vec3d(*eye), Gf.Vec3d(*tgt), Gf.Vec3d(*up)).GetInverse(); op.Set(m)
rp_m = rep.create.render_product("/World/CamMain", (1920, 1080)); rp_p = rep.create.render_product("/World/CamPip", (640, 360))
am = rep.AnnotatorRegistry.get_annotator("rgb"); am.attach([rp_m]); ap = rep.AnnotatorRegistry.get_annotator("rgb"); ap.attach([rp_p])
tl = omni.timeline.get_timeline_interface(); tl.set_time_codes_per_second(FPS); tl.pause()
def set_frame(f):
    tl.set_current_time(f / FPS)
    look(xm, *C["main"][f]); look(xp, *C["pip"][f])
set_frame(f0)
for _ in range(60): app.update()                  # warm-up: shaders, textures, light cache
SUB = 1 if PT else 6
for f in range(f0, f1 + 1):
    set_frame(f)
    rep.orchestrator.step(rt_subframes=SUB, delta_time=0.0, pause_timeline=True)
    for a, nm in ((am, "main"), (ap, "pip")):
        d = a.get_data()
        if d is not None and np.asarray(d).size:
            Image.fromarray(np.asarray(d)[:, :, :3].astype(np.uint8)).save(OUT / f"{nm}_{f:05d}.jpg", quality=92)
    if f % 50 == 0: print(f"[movie] frame {f}/{f1}", flush=True)
rep.orchestrator.wait_until_complete()
print(f"[movie] DONE {f0}-{f1}", flush=True)
app.close()
