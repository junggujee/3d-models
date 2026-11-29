"""고순신(거북선 보스) 보상 3종 — 민미 모델 공간(기본 자세)에서 만들어 뼈마다 내보냄(EquipmentVisuals 가 bindpose 로 붙임, build_home_gear.py 와 같은 방식).
  이순신의 갑옷(가슴) : 남색 두정갑 조끼(놋쇠 징 · 크림 테 · 노란 광다회 · 호심경) + 어깨 견갑 2   → YiArmor_Body@hips · YiArmor_PadL@arm.L · YiArmor_PadR@arm.R
  고순신 뱃지(아티팩트): 옷 왼쪽 가슴에 붙는 금테 둥근 뱃지 — 파란 고래 얼굴(하얀 턱 · 웃는 입 · 분홍 혀)   → GoBadge@hips
  고래 마패(아티팩트)  : 오른쪽 허리에 끈으로 매단 둥근 놋쇠 마패 — 고래 무늬 돋을새김 · 붉은 술       → WhaleMapae@hips
출력: Resources/Equipment/*.fbx · Resources/ItemIcons/<id>.png · previews/go_rewards_*.png
실행: <bpy 파이썬> blender/build_go_rewards.py"""
import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
from lib import *
import bmesh
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
EQ = os.path.join(ROOT, "unity", "Assets", "Resources", "Equipment"); ICONS = os.path.join(ROOT, "unity", "Assets", "Resources", "ItemIcons"); PRE = os.path.join(ROOT, "previews")
bpy.ops.wm.open_mainfile(filepath=os.path.join(ROOT, "exports", "Moomin.blend")); sc = bpy.context.scene
for o in list(bpy.data.objects):
    if o.type in ("CAMERA", "LIGHT"): bpy.data.objects.remove(o)
rig = bpy.data.objects["MoominRig"]; rig.data.pose_position = "REST"
if rig.animation_data: rig.animation_data.action = None
moomin = bpy.data.objects["Moomin"]
BODY_C, BODY_R = (0, 0.8, -0.02), (0.52, 0.78, 0.46)
def surf(phi, th, off, C=BODY_C, R=BODY_R):
    d = Vector((math.cos(th) * math.sin(phi), math.sin(th), math.cos(th) * math.cos(phi)))
    p = Vector(C) + Vector((d.x * R[0], d.y * R[1], d.z * R[2])); n = Vector((d.x / R[0], d.y / R[1], d.z / R[2])).normalized(); return p + n * off, n
def B(p3): return T(*p3)
def Bn(n3): return Vector((n3.x, -n3.z, n3.y)).normalized()
NAVY = mat("Go_Navy", (0.035, 0.06, 0.17), rough=0.7); TRIM = mat("Go_Trim", (0.78, 0.72, 0.6), rough=0.85); BRASS = mat("Go_Brass", (0.72, 0.53, 0.22), rough=0.38, metal=0.85)
BELT = mat("Go_Belt", (0.82, 0.6, 0.18), rough=0.7); WBLUE = mat("Go_WhaleBlue", (0.04, 0.25, 0.72), rough=0.8); WWHITE = mat("Go_WhaleWhite", (0.95, 0.94, 0.9), rough=0.8)
WPINK = mat("Go_WhalePink", (0.95, 0.45, 0.5), rough=0.7); INK = mat("Go_Ink", (0.03, 0.03, 0.04), rough=0.4); RED = mat("Go_Cord", (0.7, 0.1, 0.08), rough=0.8); BRONZE = mat("Go_Bronze", (0.55, 0.36, 0.16), rough=0.45, metal=0.8)
MATS = [NAVY, TRIM, BRASS, BELT, WBLUE, WWHITE, WPINK, INK, RED, BRONZE]; MI = {m.name: i for i, m in enumerate(MATS)}
def obj(name, bm):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m_ in MATS: me.materials.append(m_)
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); return o
def add_ball(bm, p_b, r, mname, seg=10, rings=6):
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1.0, matrix=Matrix.Translation(p_b) @ Matrix.Diagonal((r[0], r[1], r[2], 1)))
    for f in bm.faces:
        if f.material_index == 0 and not f.tag: f.material_index = MI[mname]; f.tag = True
def disc(bm, pos_b, n_b, r, depth, mname, seg=28):
    q = Vector((0, -1, 0)).rotation_difference(n_b); M = Matrix.Translation(pos_b) @ q.to_matrix().to_4x4() @ Matrix.Diagonal((r, depth, r, 1.0))
    res = bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=10, radius=1.0, matrix=M)
    for v in res["verts"]:
        for f in v.link_faces: f.material_index = MI[mname]; f.tag = True; f.smooth = True
def tagged(bm):
    for f in bm.faces: f.tag = True
PARTS = {}
# ══ 이순신의 갑옷 ══
bm = bmesh.new(); NU, NV = 40, 16; TH0, TH1 = -0.78, 0.5
vs = []
for i in range(NU):
    row = []
    for j in range(NV + 1):
        th = TH0 + (TH1 - TH0) * j / NV; p, n = surf(2 * math.pi * i / NU, th, 0.05 + 0.015 * (1 - j / NV)); row.append(bm.verts.new(B(p)))
    vs.append(row)
for i in range(NU):
    for j in range(NV):
        f = bm.faces.new((vs[i][j], vs[(i + 1) % NU][j], vs[(i + 1) % NU][j + 1], vs[i][j + 1])); f.smooth = True
        f.material_index = MI["Go_Trim"] if (j == 0 or j == NV - 1 or i in (0, NU - 1)) else MI["Go_Navy"]
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
for f in bm.faces:
    c = f.calc_center_median(); cc = B(Vector(BODY_C))
    if f.normal.dot(c - cc) < 0: f.normal_flip()
tagged(bm); tmp = obj("YiArmor_tmp", bm)
m = tmp.modifiers.new("S", "SOLIDIFY"); m.thickness = 0.022; m.offset = -1; m.use_rim = True
dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(tmp.evaluated_get(dg)); bpy.data.objects.remove(tmp)
bm = bmesh.new(); bm.from_mesh(me); tagged(bm)
for j in range(2, NV - 1, 2):                                                                   # 놋쇠 징
    th = TH0 + (TH1 - TH0) * (j + 0.5) / NV
    for i in range(NU // 2):
        phi = 2 * math.pi * (i * 2 + (j // 2) % 2) / NU
        if abs(math.sin(phi / 2)) < 0.12: continue
        p, n = surf(phi, th, 0.075); add_ball(bm, B(p), (0.011, 0.011, 0.011), "Go_Brass", 8, 5)
for i in range(48):                                                                             # 노란 광다회
    phi = 2 * math.pi * i / 48; p, n = surf(phi, -0.38, 0.085); add_ball(bm, B(p), (0.022, 0.022, 0.02), "Go_Belt", 8, 5)
p, n = surf(0.0, 0.18, 0.08); disc(bm, B(p), Bn(n), 0.075, 0.012, "Go_Brass")                    # 호심경
p2, _ = surf(0.0, 0.18, 0.092); disc(bm, B(p2), Bn(n), 0.03, 0.01, "Go_Brass", 18)
for k in range(8):
    a = k * math.pi / 4; q = B(p) + Vector((math.cos(a) * 0.055, 0, math.sin(a) * 0.055)) + Bn(n) * 0.01; add_ball(bm, q, (0.008, 0.008, 0.008), "Go_Brass", 8, 5)
armor = obj("YiArmor_Body", bm)
pads = []
for s, sd in ((1, "L"), (-1, "R")):
    bm = bmesh.new(); c = Vector((s * 0.33, -0.03, 0.8))
    R_ = Matrix.Rotation(-s * 0.5, 3, "Y")
    res = bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=10, radius=1.0, matrix=Matrix.Translation(c) @ R_.to_4x4() @ Matrix.Diagonal((0.12, 0.12, 0.06, 1)))
    for f in bm.faces: f.material_index = MI["Go_Navy"]; f.smooth = True; f.tag = True
    for k in range(10):
        a = 2 * math.pi * k / 10; q = c + R_ @ Vector((0.085 * math.cos(a), 0.085 * math.sin(a), 0.045)); add_ball(bm, q, (0.01, 0.01, 0.01), "Go_Brass", 8, 5)
    tor = bmesh.ops.create_cone(bm, cap_ends=False, segments=20, radius1=0.122, radius2=0.122, depth=0.02, matrix=Matrix.Translation(c) @ R_.to_4x4())
    for v in tor["verts"]:
        for f in v.link_faces: f.material_index = MI["Go_Trim"]; f.tag = True
    pads.append((obj(f"YiArmor_Pad{sd}", bm), f"arm.{sd}"))
PARTS["yi_armor"] = [(armor, "hips")] + pads
# ══ 고순신 뱃지(왼쪽 가슴) ══
bm = bmesh.new(); p, n = surf(math.radians(32), 0.3, 0.095); P, N = B(p), Bn(n)
up = Vector((0, 0, 1)); up = (up - N * up.dot(N)).normalized(); rt = N.cross(up)
disc(bm, P, N, 0.06, 0.012, "Go_Brass"); disc(bm, P + N * 0.008, N, 0.05, 0.008, "Go_WhaleBlue")
disc(bm, P + N * 0.012 - up * 0.022, N, 0.034, 0.006, "Go_WhaleWhite", 20)
for sx in (-1, 1): add_ball(bm, P + N * 0.016 + up * 0.012 + rt * sx * 0.022, (0.006, 0.006, 0.006), "Go_Ink", 8, 5)
add_ball(bm, P + N * 0.016 - up * 0.008, (0.012, 0.004, 0.006), "Go_WhalePink", 8, 5)
for k in range(9):
    a = math.radians(200 + 140 * k / 8); add_ball(bm, P + N * 0.017 + rt * math.cos(a) * 0.022 + up * (0.0 + math.sin(a) * 0.016), (0.003, 0.003, 0.003), "Go_Ink", 6, 4)
for k in range(12):
    a = 2 * math.pi * k / 12; add_ball(bm, P + N * 0.006 + rt * math.cos(a) * 0.056 + up * math.sin(a) * 0.056, (0.006, 0.006, 0.006), "Go_Brass", 6, 4)
PARTS["go_badge"] = [(obj("GoBadge", bm), "hips")]
# ══ 고래 마패(오른쪽 허리) ══
bm = bmesh.new(); p, n = surf(math.radians(-78), -0.5, 0.11); P, N = B(p), Bn(n)
up = Vector((0, 0, 1)); up = (up - N * up.dot(N)).normalized(); rt = N.cross(up)
disc(bm, P, N, 0.075, 0.014, "Go_Bronze")
for k in range(16):
    a = 2 * math.pi * k / 16; add_ball(bm, P + N * 0.006 + rt * math.cos(a) * 0.066 + up * math.sin(a) * 0.066, (0.006, 0.006, 0.006), "Go_Brass", 6, 4)
def relief(c, r, mname):   # 마패 면에 붙은 납작한 타원(돋을새김) — 축: rt(가로) · up(세로) · N(두께)
    Mx = Matrix(((rt.x, up.x, N.x), (rt.y, up.y, N.y), (rt.z, up.z, N.z))).to_4x4()
    res = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=8, radius=1.0, matrix=Matrix.Translation(c) @ Mx @ Matrix.Diagonal((r[0], r[1], r[2], 1)))
    for v in res["verts"]:
        for f in v.link_faces: f.material_index = MI[mname]; f.tag = True; f.smooth = True
relief(P + N * 0.01 + rt * 0.005, (0.042, 0.026, 0.008), "Go_WhaleBlue"); relief(P + N * 0.013 + rt * 0.008 - up * 0.01, (0.034, 0.012, 0.005), "Go_WhaleWhite")
for sg in (-1, 1): relief(P + N * 0.01 - rt * 0.048 + up * sg * 0.014, (0.016, 0.008, 0.005), "Go_WhaleBlue")
add_ball(bm, P + N * 0.02 + rt * 0.025 + up * 0.008, (0.005, 0.005, 0.005), "Go_Ink", 6, 4)
top = P + up * 0.085; disc(bm, top, N, 0.016, 0.006, "Go_Brass", 14)
belt, _ = surf(math.radians(-78), -0.38, 0.085)
for k in range(8): add_ball(bm, B(belt).lerp(top, k / 7), (0.007, 0.007, 0.007), "Go_Cord", 6, 4)
for k in range(6): add_ball(bm, P - up * (0.085 + 0.016 * k) + rt * 0.0, (0.008 + 0.003 * k, 0.008 + 0.003 * k, 0.012), "Go_Cord", 8, 5)
PARTS["whale_mapae"] = [(obj("WhaleMapae", bm), "hips")]

os.makedirs(EQ, exist_ok=True)
for item, parts in PARTS.items():
    for o, bone in parts:
        bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.export_scene.fbx(filepath=os.path.join(EQ, o.name + ".fbx"), use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_anim=False)
        print("✔", o.name, "@", bone, len(o.data.vertices))
sc.render.engine = "CYCLES"; sc.cycles.samples = 40; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.82, 0.92, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.8; sc.world = w
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3.0; sun.rotation_euler = (0.8, 0.15, 0.7); sc.collection.objects.link(sun)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
ALL = [o for parts in PARTS.values() for o, _ in parts]
def shoot(path, loc, target, size, transparent, show, lens=50):
    for o in ALL + [moomin]: o.hide_render = o not in show
    cam.location = loc; cam.data.lens = lens; cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    sc.render.film_transparent = transparent; sc.render.resolution_x = sc.render.resolution_y = size; sc.render.image_settings.color_mode = "RGBA" if transparent else "RGB"
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)
def center(objs):
    pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]; mn = Vector([min(p[k] for p in pts) for k in range(3)]); mx = Vector([max(p[k] for p in pts) for k in range(3)]); return (mn + mx) / 2, (mx - mn).length
os.makedirs(ICONS, exist_ok=True)
for item, parts in PARTS.items():
    objs = [o for o, _ in parts]; c, size = center(objs)
    d = {"yi_armor": Vector((0.6, -1.0, 0.45)), "go_badge": Vector((0.55, -1.0, 0.2)), "whale_mapae": Vector((-1.0, -0.35, 0.15))}[item].normalized()
    shoot(os.path.join(ICONS, item + ".png"), c + d * size * (1.9 if item == "yi_armor" else 2.6), c, 256, True, objs)
shoot(os.path.join(PRE, "go_rewards_front.png"), Vector((1.0, -2.9, 1.1)), Vector((0, 0, 0.62)), 640, False, ALL + [moomin])
shoot(os.path.join(PRE, "go_rewards_side.png"), Vector((-2.6, -1.4, 1.0)), Vector((0, 0, 0.62)), 640, False, ALL + [moomin])
print("✔ renders")
