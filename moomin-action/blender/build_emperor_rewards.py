"""황제오리 콰과광(천상국 뇌황) 보상 장비 2종 — 민미 모델 공간(기본 자세)에서 만들어 뼈마다 내보냄(EquipmentVisuals 가 bindpose 로 붙임, build_go_rewards.py 와 같은 방식).
  뇌황의 작은 금관(머리) : 두 귀 사이에 얹는 작은 금관 — 금 띠 + 뾰족 장식 5(가운데 번개) + 하늘빛 보석 + 꼭대기 구슬   → ThunderCrown@head
  폭풍 망토(가슴)        : 등·옆을 덮는 짙은 남색 망토 — 흰 담비털 깃 · 금 번개 자수 · 금 단 · 앞 사파이어 걸쇠 2   → StormCape@hips
출력: Resources/Equipment/*.fbx · Resources/ItemIcons/<id>.png · previews/emperor_rewards_*.png
실행: <bpy 파이썬> blender/build_emperor_rewards.py   (재료 아이콘 thunder_crystal · trident_shard · sword_thunder 는 render_item_icons.py)"""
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

# 민미 몸·머리 타원(build_moomin.py 와 같은 값, three.js 단위 → T() 로 Blender 미터)
BODY_C, BODY_R = (0, 0.8, -0.02), (0.52, 0.78, 0.46)
HEAD_C, HEAD_R = (0, 1.62, 0), (0.56, 0.5, 0.5)
def surf(C, R, phi, th, off):
    d = Vector((math.cos(th) * math.sin(phi), math.sin(th), math.cos(th) * math.cos(phi)))
    p = Vector(C) + Vector((d.x * R[0], d.y * R[1], d.z * R[2])); n = Vector((d.x / R[0], d.y / R[1], d.z / R[2])).normalized(); return p + n * off, n
def B(p3): return T(*p3)

GOLD = mat("Emp_Gold", (1.0, 0.74, 0.25), rough=0.25, metal=1.0); GEM = mat("Emp_SapphireGlow", (0.2, 0.55, 1.0), rough=0.05, emit=(0.25, 0.6, 1.0), emit_strength=1.2)
NAVY = mat("Emp_CapeNavy", (0.03, 0.05, 0.16), rough=0.8, sheen=0.6); ERM = mat("Emp_Ermine", (0.97, 0.96, 0.93), rough=1.0, sheen=1.0)
DOT = mat("Emp_ErmineDot", (0.04, 0.04, 0.05), rough=0.8); BOLT = mat("Emp_BoltGlow", (1.0, 0.85, 0.3), rough=0.3, emit=(1.0, 0.8, 0.25), emit_strength=0.8)
LINING = mat("Emp_Lining", (0.55, 0.75, 1.0), rough=0.6)
MATS = [GOLD, GEM, NAVY, ERM, DOT, BOLT, LINING]; MI = {m.name: i for i, m in enumerate(MATS)}
def obj(name, bm):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m_ in MATS: me.materials.append(m_)
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o)
    for p in o.data.polygons: p.use_smooth = True
    return o
def put(bm, other, mname):
    for f in other.faces: f.material_index = MI[mname]
    me = bpy.data.meshes.new("t"); other.to_mesh(me); other.free(); bm.from_mesh(me); bpy.data.meshes.remove(me)
def ball(c_b, r, seg=12, rings=8):
    b = bmesh.new(); bmesh.ops.create_uvsphere(b, u_segments=seg, v_segments=rings, radius=1.0, matrix=Matrix.Translation(c_b) @ Matrix.Diagonal((r[0], r[1], r[2], 1))); return b
def tube_b(pts_b, rad, sides=8):
    b, _ = tube(pts_b, lambda t: rad if not callable(rad) else rad(t), sides=sides, mat_idx=0); return b
PARTS = {}

# ══ 뇌황의 작은 금관 ══ (두 귀(x ±0.38~0.5) 사이 정수리 — 띠 반지름 0.2, 앞으로 살짝 기울임)
bm = bmesh.new(); TILT = 0.12
def crown_pt(x, y, z):
    q = Vector((x, y - 2.06, z)); c, s_ = math.cos(TILT), math.sin(TILT)
    return B(Vector((q.x, q.y * c - q.z * s_ + 2.06, q.y * s_ + q.z * c)))
RX, RZ, Y0, Y1 = 0.205, 0.2, 2.045, 2.115
for y in (Y0, (Y0 + Y1) / 2, Y1):
    put(bm, tube_b([crown_pt(RX * math.sin(2 * math.pi * k / 40), y, RZ * math.cos(2 * math.pi * k / 40)) for k in range(41)], 0.009 if y != Y0 else 0.012, 6), "Emp_Gold")
rows = [[bm.verts.new(crown_pt(RX * math.sin(2 * math.pi * k / 40), y, RZ * math.cos(2 * math.pi * k / 40))) for k in range(40)] for y in (Y0, Y1)]
for k in range(40):
    j = (k + 1) % 40; f = bm.faces.new((rows[0][k], rows[0][j], rows[1][j], rows[1][k])); f.material_index = MI["Emp_Gold"]
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
for k in range(5):
    a = (k - 2) * 2 * math.pi / 5; tall = 0.13 if k == 2 else 0.085
    base = Vector((RX * math.sin(a), Y1, RZ * math.cos(a))); tip = Vector((RX * 0.9 * math.sin(a), Y1 + tall, RZ * 0.9 * math.cos(a)))
    sp = bmesh.new(); bmesh.ops.create_cone(sp, cap_ends=True, segments=4, radius1=0.045, radius2=0.004, depth=1.0)
    bb, tb = crown_pt(*base), crown_pt(*tip); ln = (tb - bb).length
    bmesh.ops.transform(sp, matrix=Matrix.Translation((bb + tb) / 2) @ Vector((0, 0, 1)).rotation_difference((tb - bb).normalized()).to_matrix().to_4x4() @ Matrix.Diagonal((1, 1, ln, 1)), verts=sp.verts[:])
    put(bm, sp, "Emp_Gold"); put(bm, ball(tb + Vector((0, 0, 0.008)), (0.012, 0.012, 0.012), 10, 6), "Emp_Gold")
    jp = Vector(((RX + 0.008) * math.sin(a + math.pi / 5), (Y0 + Y1) / 2, (RZ + 0.008) * math.cos(a + math.pi / 5)))
    put(bm, ball(crown_pt(*jp), (0.011, 0.011, 0.013), 10, 6), "Emp_SapphireGlow")
put(bm, ball(crown_pt(0, (Y0 + Y1) / 2, RZ + 0.012), (0.026, 0.013, 0.03), 14, 8), "Emp_SapphireGlow")       # 앞 큰 보석
# 가운데 장식 앞의 작은 번개(지그재그 납작 관)
zz = [(-0.012, Y1 + 0.11), (0.01, Y1 + 0.075), (-0.006, Y1 + 0.07), (0.014, Y1 + 0.03)]
put(bm, tube_b([crown_pt(x, y, RZ * 0.92 + 0.012) for x, y in zz], 0.0055, 5), "Emp_BoltGlow")
PARTS["thunder_crown"] = [(obj("ThunderCrown", bm), "head")]

# ══ 폭풍 망토 ══ (몸 타원 위 등·옆 — phi 70°~290°(뒤 180°), 어깨 th 0.62 → 바닥 −0.95, 아래로 갈수록 바깥으로 퍼짐)
bm = bmesh.new(); NU, NV = 40, 18
P0, P1, TH_TOP, TH_BOT = math.radians(68), math.radians(292), 0.6, -0.98
grid = []
for i in range(NU + 1):
    phi = P0 + (P1 - P0) * i / NU; row = []
    for j in range(NV + 1):
        v = j / NV; th = TH_TOP + (TH_BOT - TH_TOP) * v
        p, n = surf(BODY_C, BODY_R, phi, th, 0.06 + 0.16 * v * v + 0.012 * math.sin(phi * 9) * v)
        row.append(bm.verts.new(B(p)))
    grid.append(row)
for i in range(NU):
    for j in range(NV):
        f = bm.faces.new((grid[i][j], grid[i][j + 1], grid[i + 1][j + 1], grid[i + 1][j])); f.material_index = MI["Emp_CapeNavy"] if j < NV - 1 else MI["Emp_Gold"]
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
cc = B(Vector(BODY_C))
for f in bm.faces:
    if f.normal.dot(f.calc_center_median() - cc) < 0: f.normal_flip()
res = bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.018)
for f in res["geom"]:
    if isinstance(f, bmesh.types.BMFace) and f.material_index == MI["Emp_CapeNavy"]: f.material_index = MI["Emp_Lining"]   # 안감 하늘색
# 흰 담비털 깃(어깨 둘레 굵은 관 + 검은 점)
collar = [B(surf(BODY_C, BODY_R, math.radians(40 + 280 * k / 30), 0.64, 0.1)[0]) for k in range(31)]
put(bm, tube_b(collar, 0.05, 10), "Emp_Ermine")
for k in range(2, 30, 3):
    p, n = surf(BODY_C, BODY_R, math.radians(40 + 280 * k / 30), 0.66, 0.16); put(bm, ball(B(p), (0.012, 0.012, 0.016), 8, 5), "Emp_ErmineDot")
# 앞 사파이어 걸쇠 2(깃 양 끝) + 금 사슬
ends = []
for a in (40, 320):
    p, n = surf(BODY_C, BODY_R, math.radians(a), 0.6, 0.15); ends.append(B(p)); put(bm, ball(B(p), (0.04, 0.04, 0.04), 12, 8), "Emp_Gold"); put(bm, ball(B(p + n * 0.025), (0.026, 0.026, 0.026), 12, 8), "Emp_SapphireGlow")
put(bm, tube_b([ends[0], (ends[0] + ends[1]) / 2 + Vector((0, -0.02, -0.04)), ends[1]], 0.007, 5), "Emp_Gold")
# 등 가운데 금 번개 자수(지그재그) + 옆 작은 번개 2
def bolt(phi0, th0, s, w=0.012):
    pts = [(0, 0), (0.07, -0.16), (-0.03, -0.2), (0.06, -0.42), (-0.06, -0.62)]
    put(bm, tube_b([B(surf(BODY_C, BODY_R, phi0 + dx * s, th0 + dy * s, 0.06 + 0.16 * ((TH_TOP - (th0 + dy * s)) / (TH_TOP - TH_BOT)) ** 2 + 0.026)[0]) for dx, dy in pts], w, 5), "Emp_BoltGlow")
bolt(math.pi, 0.4, 1.0); bolt(math.pi - 0.75, 0.15, 0.6, 0.009); bolt(math.pi + 0.75, 0.15, 0.6, 0.009)
PARTS["storm_cape"] = [(obj("StormCape", bm), "hips")]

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
    d = {"thunder_crown": Vector((0.5, -1.0, 0.55)), "storm_cape": Vector((-0.55, 1.0, 0.35))}[item].normalized()
    shoot(os.path.join(ICONS, item + ".png"), c + d * size * (2.3 if item == "thunder_crown" else 1.7), c, 256, True, objs)
shoot(os.path.join(PRE, "emperor_rewards_front.png"), Vector((1.0, -2.9, 1.1)), Vector((0, 0, 0.66)), 640, False, ALL + [moomin])
shoot(os.path.join(PRE, "emperor_rewards_back.png"), Vector((-1.6, 2.6, 1.15)), Vector((0, 0, 0.62)), 640, False, ALL + [moomin])
print("✔ renders")
