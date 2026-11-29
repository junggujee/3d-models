"""곰곰이 대화 초상화(exports/SleepyBear.blend 의 실제 모델, Idle 1프레임) → Resources/UI/Portraits/gomgomi_normal.png
실행: <bpy 파이썬> blender/render_bear_portrait.py"""
import os, bpy
from mathutils import Vector
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
bpy.ops.wm.open_mainfile(filepath=os.path.join(ROOT, "exports", "SleepyBear.blend")); sc = bpy.context.scene
for o in list(sc.objects):
    if o.type in ("CAMERA", "LIGHT"): bpy.data.objects.remove(o)
arm = bpy.data.objects["BearRig"]; arm.animation_data_create(); arm.animation_data.action = bpy.data.actions["Idle"]; sc.frame_set(1)
w = bpy.data.worlds.new("PW"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[1].default_value = 0.7; sc.world = w
tgt = Vector((0, 0, 0.62))
for loc, e in ((Vector((-1.2, -2.2, 1.9)), 150), (Vector((1.6, -0.4, 1.4)), 70)):
    L = bpy.data.objects.new("L", bpy.data.lights.new("L", "AREA")); L.data.energy = e; L.data.size = 1.4; L.location = loc; sc.collection.objects.link(L)
    L.rotation_euler = (tgt - loc).to_track_quat("-Z", "Y").to_euler()
cam = bpy.data.objects.new("PC", bpy.data.cameras.new("PC")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 50
cam.location = tgt + Vector((-0.4, -2.1, 0.15)); cam.rotation_euler = (tgt - cam.location).to_track_quat("-Z", "Y").to_euler()
sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.render.film_transparent = True
sc.render.resolution_x, sc.render.resolution_y = 600, 720; sc.render.image_settings.color_mode = "RGBA"; sc.view_settings.view_transform = "Standard"
sc.render.use_freestyle = True; sc.render.line_thickness_mode = "ABSOLUTE"; sc.render.line_thickness = 2.2
fs = bpy.context.view_layer.freestyle_settings; ls = fs.linesets[0] if len(fs.linesets) else fs.linesets.new("L")
ls.select_by_visibility = True; ls.select_silhouette = True; ls.select_border = True; ls.select_crease = False
ls.linestyle = ls.linestyle or bpy.data.linestyles.new("Ink"); ls.linestyle.color = (0.18, 0.1, 0.05); ls.linestyle.thickness = 2.2
P = os.path.join(ROOT, "unity", "Assets", "Resources", "UI", "Portraits", "gomgomi_normal.png")
sc.render.filepath = P; bpy.ops.render.render(write_still=True); print("✔ gomgomi portrait")
