"""Isaac Sim 5.1 RTX render, generalized: any camera set, any sky, fractional time codes.
  ./python.sh isaac_movie2.py CAMSET.json [first last]       -> frames/<name>/main_#####.jpg (+ pip_#####.jpg)
  ./python.sh isaac_movie2.py --calib SKY                    -> frames/calib/{px,py,nx,ny}.jpg (dome orientation check)
CAMSET: {name, res [W,H], aperture [h,v], focal, pip bool, sky, domeRotZ, sun {az, el, intensity, color}, frames [{tc, main [eye,tgt,up], pip}]}"""
import json, math, pathlib, sys
from isaacsim import SimulationApp
app = SimulationApp({"headless": True, "width": 1920, "height": 1080, "renderer": "RayTracedLighting"})
import numpy as np, carb, omni.usd, omni.timeline, omni.client
import omni.replicator.core as rep
from pxr import UsdLux, UsdGeom, Gf
from PIL import Image
D = pathlib.Path(__file__).parent
CALIB = sys.argv[1] == "--calib"
if CALIB:
    CS = {"name": "calib", "sky": sys.argv[2], "domeRotZ": 0, "frames": []}
else:
    CS = json.loads((D / sys.argv[1]).read_text())
OUT = D / "frames" / CS["name"]; OUT.mkdir(parents=True, exist_ok=True)
omni.usd.get_context().open_stage(str(D / "usd" / "robotic_arm_ride_movie.usd"))
for _ in range(30): app.update()
stage = omni.usd.get_context().get_stage()
try:
    from isaacsim.storage.native import get_assets_root_path
except Exception:
    from isaacsim.core.utils.nucleus import get_assets_root_path
sky = get_assets_root_path() + "/NVIDIA/Assets/Skies/" + CS["sky"]
print("[movie] sky", sky, omni.client.stat(sky)[0], flush=True)
dome = UsdLux.DomeLight.Define(stage, "/World/Sky"); dome.CreateIntensityAttr(CS.get("domeIntensity", 1000))
dome.CreateTextureFileAttr(sky); dome.CreateTextureFormatAttr("latlong")
UsdGeom.Xformable(dome.GetPrim()).AddRotateZOp().Set(float(CS.get("domeRotZ", 0)))
if not CALIB:
    sn = CS["sun"]; sun = UsdLux.DistantLight.Define(stage, "/World/Sun")
    sun.CreateIntensityAttr(sn["intensity"]); sun.CreateAngleAttr(0.53); sun.CreateColorAttr(Gf.Vec3f(*sn["color"]))
    # DistantLight shines along its -Z: aim -Z from the sun toward the scene
    az, el = math.radians(sn["az"]), math.radians(sn["el"])
    d = -np.array([math.cos(el) * math.cos(az), math.cos(el) * math.sin(az), math.sin(el)])     # light travel direction
    m = Gf.Matrix4d().SetLookAt(Gf.Vec3d(0, 0, 0), Gf.Vec3d(*d), Gf.Vec3d(0, 0, 1)).GetInverse()
    UsdGeom.Xformable(sun.GetPrim()).AddTransformOp().Set(m)
else:
    for p in ["/World/Ride", "/World/Env"]: stage.GetPrimAtPath(p).SetActive(False)
s = carb.settings.get_settings()
s.set("/rtx/post/aa/op", 3); s.set("/rtx/shadows/enabled", True); s.set("/rtx/ambientOcclusion/enabled", True)
s.set("/rtx/reflections/enabled", True); s.set("/rtx/indirectDiffuse/enabled", True); s.set("/rtx/post/tonemap/op", 6)
s.set("/rtx/post/histogram/enabled", True)                                   # auto exposure for the low sun
def make_cam(path, focal, ap):
    cam = UsdGeom.Camera.Define(stage, path); cam.CreateFocalLengthAttr(focal); cam.CreateHorizontalApertureAttr(ap[0])
    cam.CreateVerticalApertureAttr(ap[1]); cam.CreateClippingRangeAttr(Gf.Vec2f(0.03, 1000)); return cam, UsdGeom.Xformable(cam.GetPrim()).AddTransformOp()
def look(op, eye, tgt, up): op.Set(Gf.Matrix4d().SetLookAt(Gf.Vec3d(*eye), Gf.Vec3d(*tgt), Gf.Vec3d(*up)).GetInverse())
tl = omni.timeline.get_timeline_interface(); tl.set_time_codes_per_second(30); tl.pause()
if CALIB:
    views = {"px": (1, 0), "py": (0, 1), "nx": (-1, 0), "ny": (0, -1)}
    for k, (x, y) in views.items():
        c, op = make_cam(f"/World/Cal_{k}", 18.0, (36.0, 36.0)); look(op, (0, 0, 1.5), (x, y, 1.5), (0, 0, 1))
        rp = rep.create.render_product(f"/World/Cal_{k}", (512, 512)); a = rep.AnnotatorRegistry.get_annotator("rgb"); a.attach([rp])
        for _ in range(40): app.update()
        rep.orchestrator.step(rt_subframes=8, delta_time=0.0, pause_timeline=True)
        Image.fromarray(np.asarray(a.get_data())[:, :, :3].astype(np.uint8)).save(OUT / f"{k}.jpg")
        a.detach(); rp.destroy()
    print("[movie] DONE calib", flush=True); app.close(); sys.exit()
W, H = CS["res"]
cm, xm = make_cam("/World/CamMain", CS["focal"], CS["aperture"])
rpm = rep.create.render_product("/World/CamMain", (W, H)); am = rep.AnnotatorRegistry.get_annotator("rgb"); am.attach([rpm])
if CS.get("pip"):
    cp, xp = make_cam("/World/CamPip", 16.0, (36.0, 20.25))
    rpp = rep.create.render_product("/World/CamPip", (640, 360)); ap = rep.AnnotatorRegistry.get_annotator("rgb"); ap.attach([rpp])
FR = CS["frames"]
f0, f1 = (int(sys.argv[2]), int(sys.argv[3])) if len(sys.argv) >= 4 else (0, len(FR) - 1)
def set_frame(i):
    fr = FR[i]; tl.set_current_time(fr["tc"] / 30.0); look(xm, *fr["main"])
    if CS.get("pip"): look(xp, *fr["pip"])
set_frame(f0)
for _ in range(60): app.update()
for i in range(f0, f1 + 1):
    set_frame(i)
    rep.orchestrator.step(rt_subframes=6, delta_time=0.0, pause_timeline=True)
    outs = [(am, "main")] + ([(ap, "pip")] if CS.get("pip") else [])
    for a, nm in outs:
        d = a.get_data()
        if d is not None and np.asarray(d).size:
            Image.fromarray(np.asarray(d)[:, :, :3].astype(np.uint8)).save(OUT / f"{nm}_{i:05d}.jpg", quality=92)
    if i % 100 == 0: print(f"[movie] {CS['name']} frame {i}/{f1}", flush=True)
rep.orchestrator.wait_until_complete()
print(f"[movie] DONE {CS['name']} {f0}-{f1}", flush=True)
app.close()
