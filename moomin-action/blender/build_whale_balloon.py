"""풍선고래 열기구(천상국 가는 길 — 사용자 지정: 풍선고래 대장장이가 태워 줌).
하늘색 고무 풍선 고래(사용자 지정 — 하늘색 · 매직으로 그린 점 눈 · 길게 휘어 올라간 웃는 입 · 볼 선 · 등 분수 구멍 · 옆 지느러미 · 꼬리) + 노끈 8가닥 + 버들 바구니(테두리 가죽 · 모래주머니) + 버너(불꽃 빛남).
로컬 좌표: 원점 = 바구니 바닥 가운데, 앞 = -Y. 키 약 11m.  표시: Mark_Basket(올라탄 자리) · Mark_Burner · Mark_Step(내리는 자리)
출력: Resources/World/WhaleBalloon.fbx · previews/whale_balloon.png(--preview)"""
import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
from lib import *
import bpy, bmesh
from mathutils import Vector, Matrix
from meshkit import Frame, Builder
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "World"); PRE = os.path.join(ROOT, "previews")
reset_scene()
def M_(n, c, rough=0.6, metal=0.0, sheen=0.0): m = mat(n, c, rough=rough, metal=metal, sheen=sheen); m.diffuse_color = (*c, 1); return m
SKIN = M_("WB_Skin", (0.5, 0.78, 0.98), 0.5, sheen=0.3); INK = M_("WB_Ink", (0.26, 0.12, 0.09), 0.9); BLUSH = M_("WB_Blush", (0.98, 0.55, 0.65), 0.7)
WICK = M_("WB_Wicker", (0.62, 0.45, 0.25), 0.9); WICK2 = M_("WB_WickerDark", (0.45, 0.3, 0.15), 0.9); LEATH = M_("WB_Leather", (0.35, 0.2, 0.1), 0.6)
ROPE = M_("WB_Rope", (0.85, 0.78, 0.6), 0.9); IRON = M_("WB_Iron", (0.25, 0.25, 0.28), 0.4, 0.8); SAND = M_("WB_Sandbag", (0.8, 0.72, 0.55), 0.95)
FLAME = mat("WB_FlameGlow", (1.0, 0.6, 0.2), emit=(1.0, 0.55, 0.15), emit_strength=8.0); STRIPE = M_("WB_Stripe", (0.85, 0.94, 1.0), 0.5, sheen=0.3)
MATS = [SKIN, INK, BLUSH, WICK, WICK2, LEATH, ROPE, IRON, SAND, FLAME, STRIPE]
F = Frame(Vector((0, 0, 0)), (1, 0, 0), (0, 1, 0)); b = Builder(MATS, F)
EC, ER = Vector((0, 0, 7.6)), (3.0, 4.2, 3.1)                                                    # 풍선(고래 몸)
b.sphere(tuple(EC), ER, "WB_Skin", seg=40, rings=28)
for k in range(8):                                                                                # 고무 세로 결(밝은 줄)
    a = 2 * math.pi * k / 8
    b.tube([(EC.x + ER[0] * 1.002 * math.cos(a) * math.sin(math.radians(t)), EC.y + ER[1] * 1.002 * math.sin(a) * math.sin(math.radians(t)) * 0 + ER[1] * 1.002 * math.cos(math.radians(t)) * 0 + ER[1] * math.sin(a) * math.sin(math.radians(t)) * 0.0 + (ER[1] * 1.002) * math.sin(math.radians(t)) * math.sin(a) * 0, EC.z) for t in range(0, 1)], 0.01, "WB_Stripe", sides=3) if False else None
def surf(u, v, off=0.0):
    """풍선 표면(u = 경도: 0 앞(-Y), v = 위도: 0 적도)."""
    d = Vector((math.cos(v) * math.sin(u), -math.cos(v) * math.cos(u), math.sin(v)))
    p = EC + Vector((d.x * ER[0], d.y * ER[1], d.z * ER[2])); n = Vector((d.x / ER[0], d.y / ER[1], d.z / ER[2])).normalized(); return p + n * off, n
for s in (-1, 1):                                                                                 # 점 눈 · 볼 선
    p, n = surf(s * 0.55, 0.18, 0.02); b.sphere(tuple(p), (0.22, 0.22, 0.26), "WB_Ink", seg=14, rings=8)
    p, n = surf(s * 0.62, -0.05, 0.02); b.sphere(tuple(p), (0.3, 0.12, 0.14), "WB_Blush", seg=12, rings=6)
pts = [surf(math.radians(a), -0.12 - 0.12 * math.cos(math.radians(a) * 2.2) + 0.25 * max(0, abs(a) - 25) / 30, 0.03)[0] for a in range(-55, 56, 5)]   # 길게 휘어 올라간 입
b.tube([tuple(p) for p in pts], 0.07, "WB_Ink", sides=6)
for s in (-1, 1):                                                                                 # 옆 지느러미 · 꼬리 · 분수
    p, n = surf(s * 1.57, -0.35, 0.0); b.sphere(tuple(p + n * 0.4), (0.25, 1.2, 0.7), "WB_Skin", seg=14, rings=8, rot=Matrix.Rotation(s * 0.6, 3, "Y"))
tb = EC + Vector((0, ER[1] + 0.6, 0.6)); b.cyl(tuple(EC + Vector((0, ER[1] - 0.5, 0))), tuple(tb), 0.9, "WB_Skin", r1=0.4, seg=16)
for s in (-1, 1): b.sphere(tuple(tb + Vector((s * 1.0, 0.4, 0.5))), (1.2, 0.3, 0.55), "WB_Skin", seg=14, rings=8, rot=Matrix.Rotation(s * 0.5, 3, "Y"))
top, _ = surf(0, 1.4, 0.0)
for k in range(5): a = 2 * math.pi * k / 5; b.tube([tuple(top), tuple(top + Vector((math.cos(a) * 0.5, math.sin(a) * 0.5, 0.9))), tuple(top + Vector((math.cos(a) * 0.9, math.sin(a) * 0.9, 0.6)))], 0.06, "WB_Ink", sides=5)
b.cyl(tuple(EC + Vector((0, 0, -ER[2] + 0.3))), tuple(EC + Vector((0, 0, -ER[2] - 0.6))), 1.0, "WB_Skin", r1=0.55, seg=20)   # 아래 입구(묶은 꼭지)
b.torus(tuple(EC + Vector((0, 0, -ER[2] - 0.6))), 0.55, 0.06, "WB_Leather", seg=20, sides=6)
# 노끈 · 바구니 · 버너
BW, BH = 1.1, 1.15
for k in range(8):
    a = 2 * math.pi * k / 8 + math.pi / 8; p, n = surf(a + math.pi, -0.55, 0.0)
    corner = Vector((math.copysign(BW, math.cos(a)) if abs(math.cos(a)) > 0.3 else math.cos(a) * BW * 1.4, math.copysign(BW, math.sin(a)) if abs(math.sin(a)) > 0.3 else math.sin(a) * BW * 1.4, BH + 0.05))
    b.tube([tuple(p), tuple(corner)], 0.025, "WB_Rope", sides=4)
b.box(0, 0, BH / 2, BW * 2, BW * 2, BH, "WB_Wicker")
for z in [0.12 + 0.11 * k for k in range(10)]:
    for s in (-1, 1): b.box(0, s * (BW + 0.01), z, BW * 2.02, 0.02, 0.05, "WB_WickerDark"); b.box(s * (BW + 0.01), 0, z, 0.02, BW * 2.02, 0.05, "WB_WickerDark")
b.box(0, 0, BH, BW * 2 + 0.12, BW * 2 + 0.12, 0.12, "WB_Leather"); b.box(0, 0, BH + 0.02, BW * 2 - 0.2, BW * 2 - 0.2, 0.14, "WB_WickerDark")
for (x, y) in ((BW + 0.1, -0.5), (BW + 0.1, 0.5), (-BW - 0.1, 0.0), (0.4, BW + 0.1)): b.sphere((x, y, BH - 0.35), (0.16, 0.16, 0.22), "WB_Sandbag", seg=10, rings=6)
for s in (-1, 1): b.tube([(s * 0.9, s * 0.9, BH), (s * 0.3, s * 0.3, 2.6)], 0.035, "WB_Iron", sides=5); b.tube([(s * 0.9, -s * 0.9, BH), (s * 0.3, -s * 0.3, 2.6)], 0.035, "WB_Iron", sides=5)
b.cyl((0, 0, 2.55), (0, 0, 2.95), 0.32, "WB_Iron", seg=14); b.sphere((0, 0, 3.25), (0.22, 0.22, 0.45), "WB_FlameGlow", seg=10, rings=8)
balloon = b.done("WhaleBalloon")
c = Builder(MATS, F); c.box(0, 0, 0.06, BW * 2, BW * 2, 0.12, "WB_Wicker")
for s in (-1, 1): c.box(0, s * BW, BH / 2 + 0.1, BW * 2, 0.12, BH + 0.2, "WB_Wicker"); c.box(s * BW, 0, BH / 2 + 0.1, 0.12, BW * 2, BH + 0.2, "WB_Wicker")
col = c.done("WhaleBalloon_Collision")
marks = []
for n, p in (("Mark_Basket", (0, 0.3, 0.13)), ("Mark_Burner", (0, 0, 3.2)), ("Mark_Step", (0, -BW - 1.4, 0.05))):
    e = bpy.data.objects.new(n, None); e.location = p; bpy.context.collection.objects.link(e); marks.append(e)
os.makedirs(OUT, exist_ok=True); bpy.ops.object.select_all(action="DESELECT")
for o in [balloon, col] + marks: o.select_set(True)
fbx = os.path.join(OUT, "WhaleBalloon.fbx")
bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"MESH", "EMPTY"}, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE")
print("EXPORTED WhaleBalloon", f"{os.path.getsize(fbx) / 1e6:.2f} MB")
if "--preview" in sys.argv:
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 32; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 720, 900; col.hide_render = True
    w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.75, 0.98, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.9; sc.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 2.6; sun.rotation_euler = (0.8, 0.2, -0.6); sc.collection.objects.link(sun)
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 35
    cam.location = (7, -17, 6); cam.rotation_euler = (Vector((0, 0, 5.5)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(PRE, "whale_balloon.png"); bpy.ops.render.render(write_still=True)
