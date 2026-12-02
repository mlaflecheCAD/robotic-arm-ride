"""Author the movie stage (USD, Z-up, meters, 30 fps) from the wiring-free glTF exports + traj.json.
  /World/Ride/Static   foundation, pedestal, fence, controls (ride frame = studio frame)
  /World/Ride/Robot/Lk link k of the KUKA, time-sampled world matrix (KUKA studio coords, mastering pose)
  /World/Ride/Gondola  gondola + seat stations + 2 test dummies (gondola studio coords) = L6 @ T_gondola
  /World/Env           plaza, grass, set dressing (not part of the Onshape model)
Lights / sky / cameras are added by the Isaac render script."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import glob, json, math, re, sys, numpy as np, trimesh
from pxr import Usd, UsdGeom, UsdShade, Sdf, Gf, Vt
sys.path.insert(0, f"{ROOT}/movie")
import fk, traj
R = f"{ROOT}/movie/"
G = R + "gltf/"
J = json.load(open(R + "traj.json"))
T_GON = np.array(json.load(open(R + "T_gondola_in_kuka.json")))
import os; [os.remove(p) for p in glob.glob(R + "usd/robotic_arm_ride_movie.usd*")]
stage = Usd.Stage.CreateNew(R + "usd/robotic_arm_ride_movie.usd")
UsdGeom.SetStageUpAxis(stage, UsdGeom.Tokens.z); UsdGeom.SetStageMetersPerUnit(stage, 1.0)
stage.SetTimeCodesPerSecond(J["fps"]); stage.SetStartTimeCode(0); stage.SetEndTimeCode(len(J["t"]) - 1)
stage.SetDefaultPrim(UsdGeom.Xform.Define(stage, "/World").GetPrim())

MATS = {}
def mat(rgb, rough=0.5, metal=0.0, opacity=1.0, emissive=None, name=None):
    key = (tuple(np.round(rgb, 3)), rough, metal, opacity, emissive)
    if key in MATS: return MATS[key]
    p = f"/World/Looks/{name or 'M'}_{len(MATS)}"
    m = UsdShade.Material.Define(stage, p); s = UsdShade.Shader.Define(stage, p + "/S"); s.CreateIdAttr("UsdPreviewSurface")
    s.CreateInput("diffuseColor", Sdf.ValueTypeNames.Color3f).Set(Gf.Vec3f(*map(float, rgb)))
    s.CreateInput("roughness", Sdf.ValueTypeNames.Float).Set(rough); s.CreateInput("metallic", Sdf.ValueTypeNames.Float).Set(metal)
    if opacity < 1: s.CreateInput("opacity", Sdf.ValueTypeNames.Float).Set(opacity)
    if emissive: s.CreateInput("emissiveColor", Sdf.ValueTypeNames.Color3f).Set(Gf.Vec3f(*emissive))
    m.CreateSurfaceOutput().ConnectToSource(s.ConnectableAPI(), "surface"); MATS[key] = m; return m
def srgb2lin(c): c = np.asarray(c, float); return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def put_mesh(path, m, material):
    um = UsdGeom.Mesh.Define(stage, path)
    um.CreatePointsAttr(Vt.Vec3fArray.FromNumpy(np.asarray(m.vertices, np.float32)))
    um.CreateFaceVertexCountsAttr(Vt.IntArray.FromNumpy(np.full(len(m.faces), 3, np.int32)))
    um.CreateFaceVertexIndicesAttr(Vt.IntArray.FromNumpy(np.asarray(m.faces, np.int32).ravel()))
    um.CreateSubdivisionSchemeAttr("none")
    n = m.vertex_normals.astype(np.float32); um.CreateNormalsAttr(Vt.Vec3fArray.FromNumpy(n)); um.SetNormalsInterpolation("vertex")
    UsdShade.MaterialBindingAPI.Apply(um.GetPrim()).Bind(material)
def clean(n): return re.sub(r"[^A-Za-z0-9_]", "_", n)[:60] or "m"
def style(name, rgba, group):
    """Render materials: keep Onshape appearance colors, override a few for realism."""
    rgb = srgb2lin(np.asarray(rgba[:3]) / 255.0); n = name.lower()
    if "infill" in n or "mesh" in n: return mat((0.05, 0.05, 0.05), 0.45, 0.6, 0.35, name="Mesh")
    if "capsule shell" in n: return mat(srgb2lin([0.72, 0.06, 0.05]), 0.25, 0.0, name="Shell")
    if "concrete" in n or "foundation" in n: return mat(srgb2lin([0.62, 0.61, 0.58]), 0.9, name="Concrete")
    if "cushion" in n or "headrest" in n or "bolster" in n or "pad" in n: return mat(srgb2lin([0.08, 0.08, 0.1]), 0.55, name="Vinyl")
    if "bucket" in n: return mat(srgb2lin([0.9, 0.9, 0.92]), 0.3, name="FRP")
    if group == "kuka": return mat(rgb, 0.35, 0.1, name="Kuka")
    if "stainless" in n or "hinge" in n or "pin" in n: return mat((0.6, 0.6, 0.62), 0.3, 1.0, name="Steel")
    return mat(rgb, 0.45, 0.2, name="Paint")
def load(files, root, group, assign=None):
    """Import glTF files under root (one Xform per bucket). assign(name, bounds) -> bucket name."""
    cnt = 0
    for f in files:
        s = trimesh.load(f)
        for node in s.graph.nodes_geometry:
            T, gname = s.graph[node]; m = s.geometry[gname].copy(); m.apply_transform(T)
            if len(m.faces) == 0: continue
            b = assign(node, m.bounds) if assign else ""
            if b is None or "infill" in node.lower(): continue
            rgba = getattr(m.visual.material, "baseColorFactor", None) if hasattr(m.visual, "material") else None
            rgba = rgba if rgba is not None else (180, 180, 180, 255)
            base = f"{root}/{b}" if b else root
            UsdGeom.Xform.Define(stage, base)
            put_mesh(f"{base}/{clean(node)}_{cnt}", m, style(node, rgba, group)); cnt += 1
    print(root, cnt, "meshes", flush=True)

# ---- static ride (studio frame == ride frame) ----
UsdGeom.Xform.Define(stage, "/World/Ride"); UsdGeom.Xform.Define(stage, "/World/Ride/Static")
load([G + "foundation.gltf", G + "pedestal.gltf"], "/World/Ride/Static/Base", "static")
load(sorted(glob.glob(G + "fence_*.gltf")), "/World/Ride/Static/Fence", "static")
load(sorted(glob.glob(G + "controls_*.gltf")), "/World/Ride/Static/Controls", "static")
# ---- robot links ----
def link_of(name, bounds):
    m = re.search(r" - A(\d)", name)
    if m: return f"L{m.group(1)}"
    zc = bounds[:, 2].mean()
    return "L0" if zc < 0.55 else "L3"          # loose bodies of the public model (motor covers / clamps) by position
UsdGeom.Xform.Define(stage, "/World/Ride/Robot")
load([G + "kuka_all.gltf"], "/World/Ride/Robot", "kuka", link_of)
# ---- gondola + seats + dummies (gondola studio frame) ----
UsdGeom.Xform.Define(stage, "/World/Ride/Gondola")
load([G + "gondola.gltf"] if json.load(open(G + "gondola.gltf")).get("meshes") else [], "/World/Ride/Gondola/Frame", "gondola")
load(sorted(glob.glob(G + "seats_*.gltf")), "/World/Ride/Gondola/Seats", "gondola")

# Hybrid-III-style test dummy built from primitives, seated, in the gondola frame (x right, y forward, z up).
YEL, BLK, WHT = mat(srgb2lin([0.98, 0.78, 0.08]), 0.45, name="DummyYellow"), mat(srgb2lin([0.05, 0.05, 0.05]), 0.5, name="DummyBlack"), mat(srgb2lin([0.9, 0.9, 0.9]), 0.4, name="DummyWhite")
def capsule(a, b, r):
    a, b = np.asarray(a, float), np.asarray(b, float); L = np.linalg.norm(b - a)
    c = trimesh.creation.capsule(height=L, radius=r, count=[16, 16])
    z = (b - a) / L; T = trimesh.geometry.align_vectors([0, 0, 1], z); T[:3, 3] = (a + b) / 2; c.apply_transform(T); return c
def sphere(c, r):
    s = trimesh.creation.icosphere(3, r); s.apply_translation(c); return s
def box(c, ext, tilt=0):
    b = trimesh.creation.box(ext); b.apply_transform(trimesh.transformations.rotation_matrix(math.radians(tilt), [1, 0, 0])); b.apply_translation(c); return b
def dummy(root, x):
    hip = np.array([x, 0.40, -0.12]); parts = []
    pelvis = box(hip + [0, -0.02, 0.02], (0.34, 0.20, 0.16)); parts.append((pelvis, YEL))
    chest = box(hip + [0, -0.06, 0.34], (0.36, 0.20, 0.36), tilt=-9); parts.append((chest, YEL))
    parts.append((capsule(hip + [0, -0.05, 0.10], hip + [0, -0.07, 0.17], 0.10), BLK))         # lumbar spine
    for dx in (-0.06, 0.06):                                                                # rib stripes
        pass
    neck = capsule(hip + [0, -0.10, 0.54], hip + [0, -0.10, 0.60], 0.045); parts.append((neck, BLK))
    head = sphere(hip + [0, -0.08, 0.70], 0.105); parts.append((head, YEL))
    for sgn in (-1, 1):
        parts.append((sphere(hip + [sgn * 0.110, -0.07, 0.70], 0.035), BLK))                # ear targets
        sh = hip + [sgn * 0.20, -0.08, 0.48]; el = hip + [sgn * 0.23, 0.12, 0.28]; wr = hip + [sgn * 0.20, 0.32, 0.28]
        parts += [(sphere(sh, 0.06), BLK), (capsule(sh, el, 0.045), YEL), (sphere(el, 0.045), BLK), (capsule(el, wr, 0.04), YEL), (sphere(wr, 0.045), WHT)]
        h = hip + [sgn * 0.10, 0.0, 0.0]; kn = hip + [sgn * 0.11, 0.42, 0.04]; an = hip + [sgn * 0.11, 0.45, -0.38]
        parts += [(sphere(h, 0.08), BLK), (capsule(h, kn, 0.075), YEL), (sphere(kn, 0.065), BLK), (capsule(kn, an, 0.055), YEL),
                  (box(an + [0, 0.07, -0.04], (0.10, 0.24, 0.08)), BLK)]
    # yellow/black calibration target on the head side and the chest
    for i, (m, mt) in enumerate(parts): put_mesh(f"{root}/p{i}", m, mt)
for k, x in ((1, -0.33), (2, 0.33)):
    UsdGeom.Xform.Define(stage, f"/World/Ride/Gondola/Dummy{k}"); dummy(f"/World/Ride/Gondola/Dummy{k}", x)

# ---- animation: world matrix per link / gondola per frame ----
ops = {}
for k in range(7):
    ops[k] = UsdGeom.Xformable(stage.GetPrimAtPath(f"/World/Ride/Robot/L{k}")).AddTransformOp()
gop = UsdGeom.Xformable(stage.GetPrimAtPath("/World/Ride/Gondola")).AddTransformOp()
def gm(M): return Gf.Matrix4d(*np.asarray(M, float).T.ravel())     # USD row-vector convention
# slow-motion window: extra time samples at 1/4 frame (120 Hz) straight from the trajectory spline
Qf, _, _ = traj.build()
SLOW = (14.0, 21.5)
times = [(f, np.array(a)) for f, a in enumerate(J["kuka"])]
times += [(f + q / 4, Qf((f + q / 4) / J["fps"])) for f in range(int(SLOW[0] * J["fps"]), int(SLOW[1] * J["fps"])) for q in (1, 2, 3)]
for f, a in times:
    ch = traj.pose_chain(fk.mate_from_kuka(a))
    for k in range(7):
        ops[k].Set(gm(ch[k]), f)
    gop.Set(gm(ch[6] @ T_GON), f)

# ---- environment: plaza (set dressing, not in the Onshape model) ----
UsdGeom.Xform.Define(stage, "/World/Env")
put_mesh("/World/Env/Plaza", box((0, 0, -0.025), (40, 40, 0.05)), mat(srgb2lin([0.50, 0.44, 0.40]), 0.85, name="Paving"))
put_mesh("/World/Env/RidePad", box((0, 0, -0.012), (12.4, 12.4, 0.025)), mat(srgb2lin([0.35, 0.36, 0.38]), 0.7, name="Pad"))
rng = np.random.default_rng(7)
trunk, leaf = mat(srgb2lin([0.3, 0.2, 0.12]), 0.9, name="Bark"), mat(srgb2lin([0.12, 0.36, 0.12]), 0.8, name="Leaf")
pole, lamp = mat((0.05, 0.05, 0.06), 0.4, 0.8, name="Pole"), mat((1, 0.95, 0.8), 0.3, emissive=(4, 3.6, 2.8), name="Lamp")
for i in range(0):   # sphere trees removed - the HDRI park backdrop carries the greenery
    ang = 2 * math.pi * i / 26 + rng.uniform(-0.08, 0.08); r = rng.uniform(19, 24); p = np.array([r * math.cos(ang), r * math.sin(ang), 0])
    h = rng.uniform(3.5, 6.0)
    put_mesh(f"/World/Env/TreeT{i}", capsule(p, p + [0, 0, h * 0.55], 0.14), trunk)
    put_mesh(f"/World/Env/TreeC{i}", sphere(p + [0, 0, h * 0.75], h * 0.32), leaf)
for i in range(8):
    ang = 2 * math.pi * (i + 0.5) / 8; p = np.array([15 * math.cos(ang), 15 * math.sin(ang), 0])
    put_mesh(f"/World/Env/Pole{i}", capsule(p, p + [0, 0, 5.0], 0.06), pole)
    put_mesh(f"/World/Env/Lamp{i}", sphere(p + [0, 0, 5.1], 0.22), lamp)
# queue rails along the entry side (outside the fence, -y)
rail = mat((0.75, 0.75, 0.78), 0.25, 1.0, name="Rail")
for j in range(4):
    y = -7.2 - 1.0 * j
    put_mesh(f"/World/Env/Q{j}", capsule((-8, y, 0.95), (6, y, 0.95), 0.025), rail)
    for xi, x in enumerate(np.arange(-8, 6.01, 2.0)): put_mesh(f"/World/Env/Qp{j}_{xi}", capsule((x, y, 0), (x, y, 0.95), 0.025), rail)
stage.GetRootLayer().Save()
print("saved", stage.GetRootLayer().realPath)
