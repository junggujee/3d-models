"""베타 클리어 보상 「민미 날개」(사용자 요청 — 장착하면 하늘을 날 수 있음). 민미 모델 공간(기본 자세)에서 만들어 hips 뼈에 붙임.
  등 위쪽 양옆에서 뻗는 하얀 깃털 날개 한 쌍: 앞날개 뼈대(보송한 관) + 긴 비행깃 16(끝으로 갈수록 바깥을 향함 · 바깥 깃은 하늘빛)
  + 덮깃 12(크림) + 작은 덮깃 9 + 깃 끝마다 옅은 금빛 반짝 알갱이(재질 이름 Glow → Unity 에서 스스로 빛남).
  물체 Wing_L · Wing_R — **원점 = 날개 뿌리(경첩)**. Unity Player/WingFlight 가 캐릭터 앞 방향 축으로 돌려 퍼덕임(WeaponSpin 의 Rotor_* 와 같은 방식).
출력: Resources/Equipment/MinmiWings.fbx · Resources/ItemIcons/minmi_wings.png · previews/minmi_wings_back.png · minmi_wings_front.png
실행: <bpy 파이썬> blender/build_minmi_wings.py"""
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

WHITE = mat("Wing_Feather", (0.97, 0.96, 0.94), rough=0.85, sheen=1.0)
CREAM = mat("Wing_Covert", (0.98, 0.93, 0.82), rough=0.85, sheen=1.0)
SKY = mat("Wing_Sky", (0.68, 0.84, 1.0), rough=0.7, sheen=0.8)
TIP = mat("Wing_TipGlow", (1.0, 0.78, 0.32), rough=0.3, emit=(1.0, 0.72, 0.25), emit_strength=0.45)
MATS = [WHITE, CREAM, SKY, TIP]; MI = {m.name: i for i, m in enumerate(MATS)}

def put(bm, other, mname):
    for f in other.faces: f.material_index = MI[mname]
    me = bpy.data.meshes.new("t"); other.to_mesh(me); other.free(); bm.from_mesh(me); bpy.data.meshes.remove(me)

def feather(root3, d3, length, width, thick=0.014, seg=12, rings=7):
    """three.js 단위 깃털 하나: root 에서 d 방향으로 length, 납작한 타원체(평면은 대체로 등 뒤를 향함)."""
    d = Vector(d3).normalized(); back = Vector((0, 0, -1))
    w = d.cross(back); w = w.normalized() if w.length > 1e-4 else Vector((1, 0, 0)); n = w.cross(d).normalized()
    c = Vector(root3) + d * length * 0.5
    M = Matrix(((w.x * width, d.x * length * 0.5, n.x * thick, c.x),
                (w.y * width, d.y * length * 0.5, n.y * thick, c.y),
                (w.z * width, d.z * length * 0.5, n.z * thick, c.z),
                (0, 0, 0, 1)))
    b = bmesh.new(); bmesh.ops.create_uvsphere(b, u_segments=seg, v_segments=rings, radius=1.0)
    for v in b.verts:
        y = v.co.y; v.co.x *= 0.55 + 0.45 * (1 - (y + 1) / 2) ** 0.5 if y > 0 else 1.0   # 끝으로 갈수록 살짝 가늘게
        v.co = M @ v.co
    # three.js → Blender 미터
    for v in b.verts: v.co = T(*v.co)
    return b

def poly_point(pts, u):
    seg = [(pts[i + 1] - pts[i]).length for i in range(len(pts) - 1)]; total = sum(seg); s = u * total
    for i, L in enumerate(seg):
        if s <= L or i == len(seg) - 1: return pts[i].lerp(pts[i + 1], min(1.0, s / L))
        s -= L

def wing(sign):
    """sign +1 = 왼쪽(three.js +x), -1 = 오른쪽. 반환: 물체(원점 = 뿌리)."""
    X = lambda x, y, z: Vector((x * sign, y, z))
    bone = [X(0.18, 1.2, -0.47), X(0.58, 1.5, -0.66), X(0.98, 1.64, -0.72), X(1.3, 1.58, -0.7)]
    bm = bmesh.new()
    # 앞날개 뼈대(보송한 관 — 뿌리 굵고 끝 가늘게)
    tb, _ = tube([T(*p) for p in [poly_point(bone, k / 20) for k in range(21)]], lambda t: 0.034 * (1 - 0.55 * t), sides=10, mat_idx=0)
    put(bm, tb, "Wing_Feather")
    # 긴 비행깃 16(안쪽 = 아래로 · 바깥 = 바깥쪽으로 눕힘)
    N = 16
    for k in range(N):
        u = 0.06 + 0.94 * k / (N - 1)
        root = poly_point(bone, u) + Vector((0, -0.02, 0.0))
        d = X(0.12, -1.0, -0.12).lerp(X(1.0, -0.28, -0.04), u ** 1.6)
        L = 0.42 + 0.36 * u ** 1.2 - (0.06 if k == N - 1 else 0.0)
        put(bm, feather(root, d, L, 0.075 + 0.02 * u), "Wing_Sky" if u > 0.68 else "Wing_Feather")
        tip = Vector(root) + Vector(d).normalized() * L * 0.97
        put(bm, feather(tip - Vector(d).normalized() * 0.03, d, 0.06, 0.03, 0.016, 8, 5), "Wing_TipGlow")
    # 덮깃 12(크림, 비행깃 위 · 조금 뒤)
    for k in range(12):
        u = 0.04 + 0.86 * k / 11
        root = poly_point(bone, u) + Vector((0, 0.0, -0.025))
        d = X(0.1, -1.0, -0.15).lerp(X(0.9, -0.45, -0.08), u ** 1.4)
        put(bm, feather(root, d, 0.24 + 0.1 * u, 0.07, 0.016), "Wing_Covert")
    # 작은 덮깃 9(하양, 맨 위 · 동그랗게)
    for k in range(9):
        u = 0.03 + 0.8 * k / 8
        root = poly_point(bone, u) + Vector((0, 0.02, -0.045))
        d = X(0.2, -1.0, -0.2).lerp(X(0.7, -0.7, -0.1), u)
        put(bm, feather(root, d, 0.13, 0.06, 0.02, 10, 6), "Wing_Feather")
    origin = T(*bone[0])
    for v in bm.verts: v.co -= origin
    me = bpy.data.meshes.new("Wing_L" if sign > 0 else "Wing_R"); bm.to_mesh(me); bm.free()
    for m_ in MATS: me.materials.append(m_)
    o = bpy.data.objects.new(me.name, me); sc.collection.objects.link(o); o.location = origin
    for p in o.data.polygons: p.use_smooth = True
    return o

WL, WR = wing(+1), wing(-1)
ALL = [WL, WR]
os.makedirs(EQ, exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
for o in ALL: o.select_set(True)
bpy.context.view_layer.objects.active = WL
bpy.ops.export_scene.fbx(filepath=os.path.join(EQ, "MinmiWings.fbx"), use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_anim=False)
print("✔ MinmiWings.fbx", [len(o.data.vertices) for o in ALL])

sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.74, 0.92, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.9; sc.world = w
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3.2; sun.rotation_euler = (0.75, 0.1, 2.6); sc.collection.objects.link(sun)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
def shoot(path, loc, target, size, transparent, show, lens=50, wide=False):
    for o in ALL + [moomin]: o.hide_render = o not in show
    cam.location = loc; cam.data.lens = lens; cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    sc.render.film_transparent = transparent; sc.render.resolution_x = int(size * (1.5 if wide else 1)); sc.render.resolution_y = size
    sc.render.image_settings.color_mode = "RGBA" if transparent else "RGB"
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)
os.makedirs(ICONS, exist_ok=True)
shoot(os.path.join(ICONS, "minmi_wings.png"), Vector((0.0, 3.4, 1.05)), Vector((0, 0, 0.92)), 256, True, ALL, lens=50)
shoot(os.path.join(PRE, "minmi_wings_back.png"), Vector((-1.7, 3.0, 1.5)), Vector((0, 0, 0.78)), 640, False, ALL + [moomin], wide=True)
shoot(os.path.join(PRE, "minmi_wings_front.png"), Vector((1.2, -3.2, 1.0)), Vector((0, 0, 0.72)), 640, False, ALL + [moomin], wide=True)
print("✔ renders")
