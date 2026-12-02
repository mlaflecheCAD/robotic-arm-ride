"""Sunset movie of the SimReady RC-SIM run (Isaac Sim 5.1 GPU PhysX on Brev, 2026-11-19).
Stage = October plaza scene (usd/robotic_arm_ride_movie.usd: Env + fence + controls, ride frame = KUKA + z 1.2, ground z 0)
with its arm / gondola / base switched off, plus the SimReady export (robot_isaac.usda) whose 7 link transforms are
time-sampled from the physics run's joint angles (ride_240Hz.csv, Isaac q = -Onshape value). Physics is not stepped.
Writes movie_simready.usda (sublayers the October file) + camsets/sunset.json for render_sunset.py.
  python build_stage.py <ride_csv>"""
import sys, json, math, os
import numpy as np
from pxr import Usd, Sdf, UsdGeom, Gf
D = os.path.dirname(os.path.abspath(__file__)) + "/"
CSV = sys.argv[1]
FPS = 30
AX = [((0, 0, 0.55), (0, 0, 1)), ((0.5, 0, 1.045), (0, 1, 0)), ((0.5, 0, 2.345), (0, 1, 0)), ((0.75, 0, 2.29), (1, 0, 0)), ((1.525, 0, 2.29), (0, 1, 0)), ((1.70, 0, 2.29), (1, 0, 0))]
H = 1.2
LINKS = {"BASE": "_M2B77Icx0sXtqCiu2", "L1": "_MAOG461DA_ORkWs_H", "L2": "_MjYQfGwkfNAnojh5a", "L3": "_MlthDLMRoKlI_UMqA",
         "L4": "_M93iLl1d0V_6DyixK", "L5": "_M5h7IDmsrFKJHxawc", "L6": "_MsMhgga_e2X7lwbjK"}
def rot(a, t):
    a = np.asarray(a, float); a /= np.linalg.norm(a); c, s = math.cos(t), math.sin(t); K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + s * K + (1 - c) * K @ K
def chain(q_on_deg):
    """4x4 (column convention) world motion of links 1..6 for Onshape-convention joint angles (deg)."""
    R, t, out = np.eye(3), np.zeros(3), []
    for k in range(6):
        p = np.array(AX[k][0], float) + [0, 0, H]; Rk = rot(AX[k][1], math.radians(q_on_deg[k])); R, t = R @ Rk, R @ (p - Rk @ p) + t
        M = np.eye(4); M[:3, :3] = R; M[:3, 3] = t; out.append(M)
    return out

A = np.genfromtxt(CSV, delimiter=",", names=True)
ts = A["t_s"]; T_END = float(ts[-1])
q_isaac = np.vstack([A[f"q_J{j}"] for j in range(1, 7)]).T
frames = np.arange(0, T_END + 1e-9, 1 / FPS)
Q = np.vstack([np.interp(frames, ts, q_isaac[:, k]) for k in range(6)]).T            # isaac deg at 30 fps
print("frames", len(frames), "T_END", round(T_END, 2))

stage = Usd.Stage.CreateNew(D + "movie_simready.usda")
stage.GetRootLayer().subLayerPaths.append("./robotic_arm_ride_movie.usd")
UsdGeom.SetStageMetersPerUnit(stage, 1.0); UsdGeom.SetStageUpAxis(stage, UsdGeom.Tokens.z)
stage.SetTimeCodesPerSecond(FPS); stage.SetStartTimeCode(0); stage.SetEndTimeCode(len(frames) - 1)
for p in ["/World/Ride/Robot", "/World/Ride/Gondola", "/World/Ride/Static/Base"]:
    stage.OverridePrim(p).SetActive(False)                                            # October arm, gondola, base: replaced
sim = stage.DefinePrim("/World/SimReady", "Xform"); sim.GetReferences().AddReference("./export_v1/robot_isaac.usda", "/robot")
rest = Usd.Stage.Open(D + "export_v1/robot_isaac.usda")
for i, (k, lid) in enumerate(LINKS.items()):
    if k == "BASE": continue
    L = np.array(UsdGeom.Xformable(rest.GetPrimAtPath(f"/robot/links/{lid}")).GetLocalTransformation())     # row convention
    op = stage.OverridePrim(f"/World/SimReady/links/{lid}").CreateAttribute("xformOp:transform", Sdf.ValueTypeNames.Matrix4d)
    for f, q in enumerate(Q):
        M = chain([-x for x in q])[i - 1]
        op.Set(Gf.Matrix4d((L @ M.T).tolist()), f)
# The Publisher's glTF meshes carry one flat appearance; paint each link with the October scene's own materials
from pxr import UsdShade
# v2 (2026-11-20): visuals = fine-tessellation meshes of the same RC-SIM bodies (fine/make_fine_usd.py; the Publisher's glTF is coarse and
# faceted on the gondola). The stray KUKA cable ring that RC-SIM grouped into the fixed BASE now rides on L2 (it sits on the A3 axis).
# The gondola outer shell is translucent so the riders and seats show through.
PAINT = {"BASE": "Paint_1", "L1": "Kuka_35", "L2": "Kuka_35", "L3": "Kuka_35", "L4": "Kuka_35", "L5": "Kuka_35", "L6": "Shell_43"}
glass = UsdShade.Material.Define(stage, "/World/Looks/GondolaGlass"); sh = UsdShade.Shader.Define(stage, "/World/Looks/GondolaGlass/Shader")
sh.CreateIdAttr("UsdPreviewSurface")
for n, t, v in (("diffuseColor", Sdf.ValueTypeNames.Color3f, Gf.Vec3f(0.62, 0.06, 0.05)), ("opacity", Sdf.ValueTypeNames.Float, 0.32),
                ("roughness", Sdf.ValueTypeNames.Float, 0.12), ("metallic", Sdf.ValueTypeNames.Float, 0.0), ("ior", Sdf.ValueTypeNames.Float, 1.45)):
    sh.CreateInput(n, t).Set(v)
glass.CreateSurfaceOutput().ConnectToSource(sh.ConnectableAPI(), "surface")
def bind(path, look):
    p = stage.OverridePrim(path); UsdShade.MaterialBindingAPI.Apply(p)
    UsdShade.MaterialBindingAPI(p).Bind(UsdShade.Material(stage.GetPrimAtPath(f"/World/Looks/{look}")), UsdShade.Tokens.strongerThanDescendants)
for k, lid in LINKS.items():
    vis = f"/World/SimReady/links/{lid}/visuals"
    stage.OverridePrim(f"{vis}/___meshes_{lid}_gltf").SetActive(False)                 # Publisher glTF off
    stage.DefinePrim(f"{vis}/fine", "Xform").GetReferences().AddReference(f"./fine/fine_{k}.usdc")
    bind(f"{vis}/fine/body", PAINT[k])
    if k == "L2": bind(f"{vis}/fine/ring", "Kuka_35")
    if k == "L6": bind(f"{vis}/fine/shell", "GondolaGlass")
    stage.OverridePrim(f"/World/SimReady/links/{lid}/collisions").SetActive(False)   # SDF collision hulls render as white shells otherwise
stage.GetRootLayer().Save(); print("wrote movie_simready.usda")

# ---- cameras: golden-hour style, sun at az 144 behind the arm (backlit), following the smoothed gondola ----
def gondola(q):
    return (chain([-x for x in q])[5] @ np.array([2.95, 0, 2.29 + H, 1]))[:3]           # point ahead of the flange, inside the gondola
G = np.array([gondola(q) for q in Q]); k = 15
Gs = np.array([np.convolve(np.pad(G[:, i], k, mode="edge"), np.ones(2 * k + 1) / (2 * k + 1), "valid") for i in range(3)]).T
ROBOT = np.array([0.8, 0, 2.6])
def ss(x): x = min(max(x, 0), 1); return x * x * (3 - 2 * x)
def lerp(a, b, s): return np.asarray(a, float) + (np.asarray(b, float) - np.asarray(a, float)) * s
def orbit(r, h, a): return np.array([r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), h])
E = T_END
SH = [(0, 0.16 * E, lambda s, i: (lerp([10.5, -7.0, 3.4], [8.2, -5.4, 2.8], ss(s)), lerp(ROBOT, Gs[i], 0.4))),
      (0.16 * E, 0.40 * E, lambda s, i: (orbit(9.0, 3.0, lerp(-35, 55, s)), lerp(ROBOT, Gs[i], 0.6))),
      (0.40 * E, 0.60 * E, lambda s, i: (lerp([3.2, -4.4, 0.5], [2.4, -4.8, 0.7], s), Gs[i])),
      (0.60 * E, 0.82 * E, lambda s, i: (orbit(7.4, lerp(2.2, 2.8, s), lerp(-70, -20, ss(s))), lerp(ROBOT, Gs[i], 0.75))),
      (0.82 * E, E + 1, lambda s, i: (lerp([7.0, -4.5, 2.6], [12.0, -8.5, 5.2], ss(s)), lerp(Gs[i], [1.0, 0, 2.0], ss(s))))]
fr = []
for i, t in enumerate(frames):
    for t0, t1, fn in SH:
        if t0 <= t < t1:
            e, g = fn((t - t0) / (min(t1, E) - t0), i); fr.append({"tc": i, "t": float(t), "main": [list(map(float, e)), list(map(float, g)), [0, 0, 1]]}); break
cs = {"name": "sunset", "sky": "Clear/venice_sunset_4k.hdr", "domeRotZ": 0, "domeIntensity": 1000,
      "sun": {"az": 144.2, "el": 3.5, "intensity": 4200, "color": [1.0, 0.62, 0.36]}, "res": [1920, 1080], "aperture": [36.0, 20.25], "focal": 28.0,
      "pip": False, "frames": fr}
os.makedirs(D + "camsets", exist_ok=True); json.dump(cs, open(D + "camsets/sunset.json", "w")); print("camset", len(fr), "frames")
