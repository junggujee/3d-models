"""거북선 등장 연출 스토리보드(Unity 의 TurtleShipEncounter 단계를 같은 모델로 미리 봄) → previews/turtle_encounter_storyboard.png
① 돌진 ② 쾅! ③ 멀리서 등딱지 열림 ④ 격투장. 실행: <bpy 파이썬> blender/render_turtle_encounter.py"""
import os, math, bpy, bmesh
from mathutils import Vector
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); PRE = os.path.join(ROOT, "previews"); TMP = os.path.join(PRE, "_enc"); os.makedirs(TMP, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=os.path.join(ROOT, "exports", "TurtleShip.blend")); sc = bpy.context.scene
for o in list(sc.objects):
    if o.name.startswith("Mark_") or o.name == "TurtleShip_Collision": o.hide_render = True
with bpy.data.libraries.load(os.path.join(ROOT, "exports", "Boat.blend")) as (src, dst): dst.objects = list(src.objects)
boat = None
for o in dst.objects:
    if o is None: continue
    sc.collection.objects.link(o)
    if o.name.startswith("Boat") and o.type == "EMPTY": boat = o
sc.render.engine = "CYCLES"; sc.cycles.samples = 24; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
sc.render.resolution_x, sc.render.resolution_y = 800, 480
w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.5, 0.62, 0.78, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.9; sc.world = w
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3.0; sun.rotation_euler = (0.9, 0.2, -0.8); sc.collection.objects.link(sun)
sea = bpy.data.objects.new("Sea", bpy.data.meshes.new("Sea")); bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=600); bm.to_mesh(sea.data)
sm = bpy.data.materials.new("Sea"); sm.use_nodes = True; sm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.05, 0.25, 0.42, 1); sm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.2; sea.data.materials.append(sm); sc.collection.objects.link(sea)
foam = bpy.data.materials.new("Foam"); foam.use_nodes = True; foam.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (1, 1, 1, 1)
splashes = []
def splash(c, n, r):
    for k in range(n):
        a = k * 2.399; rr = r * math.sqrt((k + 1) / n); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.35 + 0.5 * ((k * 37) % 7) / 7, location=(c[0] + rr * math.cos(a), c[1] + rr * math.sin(a), c[2] + ((k * 13) % 5) * 0.6))
        o = bpy.context.active_object; o.data.materials.append(foam); splashes.append(o)
def clear_splash():
    for o in splashes: bpy.data.objects.remove(o)
    splashes.clear()
L, R = bpy.data.objects["TurtleShip_ShellL"], bpy.data.objects["TurtleShip_ShellR"]
cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam
def shot(n, loc, tgt, lens=32):
    cam.location = loc; cam.data.lens = lens; cam.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = os.path.join(TMP, n); bpy.ops.render.render(write_still=True)
# ① 돌진
boat.location = (4, -78, 0); boat.rotation_euler = (0, 0, math.radians(160)); L.rotation_euler.y = R.rotation_euler.y = 0
splash((0, -29, 0.2), 26, 4.5)
shot("1.png", (14, -104, 5.5), (0, -30, 5), 30); clear_splash()
# ② 쾅!
boat.location = (3.0, -32.5, 0.3); boat.rotation_euler = (math.radians(12), math.radians(-18), math.radians(130))
splash((1.5, -30, 0.3), 60, 6.5)
shot("2.png", (-16, -44, 6), (1, -28, 3), 30); clear_splash()
# ③ 멀리서 등딱지 열림
boat.location = (8, -38, 0); boat.rotation_euler = (0, 0, math.radians(100))
L.rotation_euler.y = -math.radians(60); R.rotation_euler.y = math.radians(60)
shot("3.png", (-66, 14, 36), (0, 0, 4), 35)
# ④ 격투장
L.rotation_euler.y = -math.radians(115); R.rotation_euler.y = math.radians(115)
shot("4.png", (5, 13, 8.5), (0, -3, 3.2), 26)
from PIL import Image, ImageDraw, ImageFont
fp = None
for c_ in ("/usr/share/fonts/truetype/nanum/NanumGothicBold.ttf", os.path.join(ROOT, "unity", "Assets", "Resources", "Fonts", "NanumMyeongjo.ttf")):
    if os.path.exists(c_): fp = c_; break
font = ImageFont.truetype(fp, 30) if fp else ImageFont.load_default()
caps = ["① 먼바다 — 거북선이 플레이어보다 빠르게 돌진", "② 쾅!!! 고래 뱃머리가 통통배를 들이받음", "③ 시점이 멀리 빠지고 등딱지가 열림", "④ 민미는 갑판 가운데 격투장으로"]
S = Image.new("RGB", (1600, 1040), (22, 18, 14)); d = ImageDraw.Draw(S)
for i in range(4):
    im = Image.open(os.path.join(TMP, f"{i + 1}.png")).convert("RGB"); x, y = (i % 2) * 800, (i // 2) * 520; S.paste(im, (x, y + 40))
    d.text((x + 16, y + 4), caps[i], fill=(255, 220, 140), font=font)
S.save(os.path.join(PRE, "turtle_encounter_storyboard.png")); print("✔ storyboard")
