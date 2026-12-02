import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import bpy, sys, math
argv = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.usd_import(filepath=f"{ROOT}/movie/usd/robotic_arm_ride_movie.usd")
sc = bpy.context.scene
sun = bpy.data.lights.new("sun", "SUN"); sun.energy = 4; so = bpy.data.objects.new("sun", sun); sc.collection.objects.link(so); so.rotation_euler = (math.radians(45), 0, math.radians(30))
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.6, 0.7, 0.85, 1)
cam = bpy.data.cameras.new("c"); cam.lens = 35; co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
tgt = bpy.data.objects.new("t", None); sc.collection.objects.link(tgt); tgt.location = (2.6, 0.3, 1.5)
co.location = (5.8, 1.2, 2.2); c = co.constraints.new("TRACK_TO"); c.target = tgt; c.track_axis = "TRACK_NEGATIVE_Z"; c.up_axis = "UP_Y"
sc.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE_NEXT"
sc.render.resolution_x, sc.render.resolution_y = 960, 540
for f in map(int, argv):
    sc.frame_set(f); sc.render.filepath = f"{ROOT}/movie/preview/close{f:04d}.png"; bpy.ops.render.render(write_still=True)
