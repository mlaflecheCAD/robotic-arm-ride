"""Blender scene: 6-Axis Robotic Arm Ride, KUKA joint chain animated through the ride program, 360 deg camera orbit.
Run: Blender -b -P render/scene.py -- [preview|full] [frameStart frameEnd]"""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import bpy, glob, json, math, sys
from mathutils import Vector, Matrix
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
MODE = argv[0] if argv else "preview"
R = f"{ROOT}/"
G = R + "render/gltf/"
FPS = 24
prog = {s["name"]: s for s in json.load(open(R + "ride_program.json"))}
MASTER = [0, -90, 90, 0, 0, 0]
H = 1.2
AX = [((0, 0, 0.55), "Z"), ((0.5, 0, 1.045), "Y"), ((0.5, 0, 2.345), "Y"), ((0.75, 0, 2.29), "X"), ((1.525, 0, 2.29), "Y"), ((1.70, 0, 2.29), "X")]

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
def imp(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    return [o for o in bpy.data.objects if o not in before]
def bbox(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs if o.type == "MESH" for c in o.bound_box]
    return [min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]

# ---- static scene (Part Studio coordinates = ride coordinates) ----
static = []
for f in ["foundation", "pedestal"] + sorted(p.split("/")[-1][:-5] for p in glob.glob(G + "controls_*.gltf")):
    static += imp(G + f + ".gltf")
lo, hi = bbox([o for o in static if "pedestal" in (o.users_collection[0].name if o.users_collection else "")] or static)
print("static bbox", lo, hi)
# ---- robot: link 0 static (robot frame -> +H), links 1-6 on a chain of empties ----
def link_objs(k): 
    objs = []
    for p in sorted(glob.glob(G + f"link{k}.gltf") + glob.glob(G + f"link{k}_*.gltf")): objs += imp(p)
    return objs
def lift(objs):
    for o in objs:
        if o.parent is None: o.location.z += H
lift(link_objs(0))
parent = None; joints = []
for k in range(6):
    e = bpy.data.objects.new(f"J{k + 1}", None); sc.collection.objects.link(e)
    p = Vector(AX[k][0]) + Vector((0, 0, H))
    if parent: e.parent = parent; e.location = p - parent_world
    else: e.location = p
    parent_world = p
    objs = link_objs(k + 1); lift(objs)
    for o in objs:
        if o.parent is None:
            mw = o.matrix_world.copy(); o.parent = e; o.matrix_parent_inverse = Matrix.Translation(-p)
    joints.append(e); parent = e
# gondola: local -> flange (rotate -90 deg about Z, origin at the flange face)
ee = bpy.data.objects.new("EE", None); sc.collection.objects.link(ee)
ee.parent = joints[5]; ee.location = Vector((1.815, 0, 2.29 + H)) - Vector(AX[5][0]) - Vector((0, 0, H)); ee.rotation_euler = (0, 0, math.radians(-90))
for o in imp(G + "gondola.gltf"):
    if o.parent is None: o.parent = ee
# ---- animation: station sequence ----
SEQ = [("HOME", 1.0), ("LOAD", 2.0), ("LOAD", 1.5), ("LIFT", 4.0), ("SWING LEFT", 4.0), ("DIVE", 3.5), ("INVERSION", 4.0), ("INVERSION", 2.0),
       ("SIDE ROLL", 3.0), ("SWING RIGHT", 4.0), ("LOAD", 6.0), ("LOAD", 1.5), ("HOME", 3.0)]
t = 0.0; marks = []
for name, dt in SEQ:
    t += dt; f = round(t * FPS)
    a = prog[name]["kuka"]
    for k, e in enumerate(joints):
        ax = "XYZ".index(AX[k][1]); rot = [0, 0, 0]; rot[ax] = math.radians(a[k] - MASTER[k])
        e.rotation_euler = rot; e.keyframe_insert("rotation_euler", frame=f)
    marks.append((f, name))
END = round(t * FPS) + FPS
sc.frame_start, sc.frame_end, sc.render.fps = 1, END, FPS
for e in joints:
    if e.animation_data:
        for fc in e.animation_data.action.fcurves if hasattr(e.animation_data.action, "fcurves") else []:
            for kp in fc.keyframe_points: kp.interpolation = "BEZIER"; kp.handle_left_type = kp.handle_right_type = "AUTO_CLAMPED"
# ---- floor, lights, camera orbit ----
bpy.ops.mesh.primitive_plane_add(size=40, location=(-1.5, 0, -0.002))
floor = bpy.context.object; mat = bpy.data.materials.new("floor"); mat.diffuse_color = (0.55, 0.56, 0.58, 1)
mat.use_nodes = True; mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.42, 0.43, 0.45, 1)
mat.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.8; floor.data.materials.append(mat)
sun = bpy.data.lights.new("sun", "SUN"); sun.energy = 3.5; so = bpy.data.objects.new("sun", sun); sc.collection.objects.link(so); so.rotation_euler = (math.radians(50), 0, math.radians(30))
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.8, 0.85, 0.92, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.9
piv = bpy.data.objects.new("orbit", None); sc.collection.objects.link(piv); piv.location = (-1.2, 0, 1.4)
cam = bpy.data.cameras.new("cam"); cam.lens = 24; co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co); sc.camera = co
co.parent = piv; co.location = (13.5, 0, 5.5)
tr = co.constraints.new("TRACK_TO"); tr.target = piv; tr.track_axis = "TRACK_NEGATIVE_Z"; tr.up_axis = "UP_Y"
piv.rotation_euler = (0, 0, math.radians(-35)); piv.keyframe_insert("rotation_euler", frame=1)
piv.rotation_euler = (0, 0, math.radians(325)); piv.keyframe_insert("rotation_euler", frame=END)
try:
    for fc in piv.animation_data.action.fcurves:
        for kp in fc.keyframe_points: kp.interpolation = "LINEAR"
except Exception: pass
# ---- station caption (text child of the camera) ----
for i, (f, name) in enumerate(marks):
    bpy.ops.object.text_add(location=(0, 0, 0)); tx = bpy.context.object; tx.data.body = f"{i + 1:02d}  {name}"
    tx.data.size = 0.06; tx.parent = co; tx.location = (-0.62, -0.30, -1.0)
    m = bpy.data.materials.new(f"t{i}"); m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs["Emission Color"].default_value = (1, 1, 1, 1)
    m.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 3.0; m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (1, 1, 1, 1); tx.data.materials.append(m)
    f0 = marks[i - 1][0] if i else 1; f1 = marks[i + 1][0] if i + 1 < len(marks) else END + 1
    for fr, hide in ((1, True), (f0, False), (f1, True)):
        tx.hide_render = hide; tx.hide_viewport = hide; tx.keyframe_insert("hide_render", frame=fr); tx.keyframe_insert("hide_viewport", frame=fr)
bpy.ops.object.text_add(); tt = bpy.context.object; tt.data.body = "6-AXIS ROBOTIC ARM RIDE  -  KUKA KR 600 R2830 F"; tt.data.size = 0.045; tt.parent = co; tt.location = (-0.62, 0.32, -1.0)
tt.data.materials.append(bpy.data.materials["t0"])
# ---- render settings ----
r = sc.render
r.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE_NEXT"
r.resolution_x, r.resolution_y = (1920, 1080) if MODE == "full" else (960, 540)
r.image_settings.file_format = "PNG"
r.filepath = R + f"render/frames_{MODE}/f_"
try: sc.eevee.taa_render_samples = 32 if MODE == "full" else 8
except Exception: pass
sc.view_settings.view_transform = "AgX" if "AgX" in [v.identifier for v in sc.view_settings.bl_rna.properties["view_transform"].enum_items] else "Filmic"
if len(argv) >= 3: sc.frame_start, sc.frame_end = int(argv[1]), int(argv[2])
bpy.ops.wm.save_as_mainfile(filepath=R + "render/robotic_arm_ride_ride.blend")
print("FRAMES", sc.frame_start, sc.frame_end, "marks", marks)
bpy.ops.render.render(animation=True)
