"""천상국 영주 「콰르릉 대공」 — 천둥번개 오리(사용자 지정: 영주 = 오리, 천둥번개 · 모양 = 노란 오리 인형 사진 docs/refs/thunder_duck_plush_ref.jpg).
모양: 통통한 노란 오리(크림 배 · 주황 넓적 부리 · 주황 물갈퀴 발) · 번개 모양 볏(빛남) · 번개 가시 금관 · 먹구름빛 망토(노란 번개 무늬 · 금 테) ·
      오른 날개에 번개 홀(금 자루 + 작은 먹구름 + 빛나는 번개) · 매서운 번개꼴 눈썹 · 엉덩이 깃 꽁지. 키 약 2.1m(영주라 큼).
뼈: root → body → head · wing.L/R · leg.L/R · tail (홀은 wing.R 에)
애니메이션(30fps): Idle61 Walk31 Talk31 Yes30 No36 Laugh40 Thunder40(홀을 치켜들며 번개!)
출력: exports/ThunderDuck.* → unity/Assets/Models/ThunderDuck.fbx · Resources/UI/Portraits/duck_normal.png(--portrait) · previews/thunder_duck_*.png(--preview)
실행: <bpy 파이썬> blender/build_thunder_duck.py [--preview] [--portrait]"""
import sys, os, math, shutil
sys.path.insert(0, os.path.dirname(__file__))
from lib import *
import bpy, bmesh
from mathutils import Vector, Matrix, Euler
from meshkit import Frame, Builder
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "exports"); UNITY = os.path.join(ROOT, "unity", "Assets", "Models"); PRE = os.path.join(ROOT, "previews")
reset_scene()
def M_(n, c, rough=0.6, metal=0.0, sheen=0.0): m = mat(n, c, rough=rough, metal=metal, sheen=sheen); m.diffuse_color = (*c, 1); return m
FEATH = M_("Duck_Feather", (1.0, 0.74, 0.02), 0.8, sheen=0.25); CREAM = M_("Duck_Belly", (1.0, 0.93, 0.68), 0.8, sheen=0.3); BILL = M_("Duck_Bill", (1.0, 0.42, 0.05), 0.5)
EYEW = M_("Duck_EyeWhite", (0.98, 0.98, 0.96), 0.3); EYEB = M_("Duck_Pupil", (0.03, 0.03, 0.06), 0.2); BROW = M_("Duck_Brow", (0.12, 0.1, 0.2), 0.6)
CAPE = M_("Duck_Cape", (0.16, 0.17, 0.32), 0.8, sheen=0.4); CAPEIN = M_("Duck_CapeLining", (0.45, 0.35, 0.75), 0.8); GOLD = M_("Duck_Gold", (0.95, 0.74, 0.3), 0.3, 0.9)
BOLT = mat("Duck_BoltGlow", (1.0, 0.92, 0.35), emit=(1.0, 0.9, 0.3), emit_strength=5.0); CROSS = mat("Duck_CrestGlow", (0.75, 0.9, 1.0), emit=(0.6, 0.85, 1.0), emit_strength=3.0)
CLOUDM = M_("Duck_StormCloud", (0.42, 0.45, 0.55), 0.95); GEM = M_("Duck_Gem", (0.25, 0.5, 1.0), 0.1, 0.3)
MATS = [FEATH, CREAM, BILL, EYEW, EYEB, BROW, CAPE, CAPEIN, GOLD, BOLT, CROSS, CLOUDM, GEM]
F = Frame(Vector((0, 0, 0)), (1, 0, 0), (0, 1, 0)); X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)
BONES = [("root", None, Vector((0, 0, 0)), Vector((0, 0, 0.2))), ("body", "root", Vector((0, 0, 0.25)), Vector((0, 0, 1.05))), ("head", "body", Vector((0, -0.12, 1.05)), Vector((0, -0.18, 1.95))),
         ("tail", "body", Vector((0, 0.7, 0.62)), Vector((0, 1.0, 0.95)))]
for s, sd in ((1, "L"), (-1, "R")):
    BONES += [(f"wing.{sd}", "body", Vector((s * 0.58, 0.0, 0.92)), Vector((s * 0.7, 0.05, 0.5))), (f"leg.{sd}", "root", Vector((s * 0.24, -0.05, 0.14)), Vector((s * 0.24, -0.06, 0.0)))]
arm = make_armature("DuckRig", BONES)
PARTS = {}
def B_(bone):
    if bone not in PARTS: PARTS[bone] = Builder(MATS, F)
    return PARTS[bone]
# 몸 — 사용자 사진(노란 오리 인형): 크고 둥근 머리 · 단순한 검은 점 눈 · 옆으로 튀어나온 주황 부리(위아래 입술) · 통통한 몸 · 뒤로 솟은 뾰족 꼬리 · 작은 날개
b = B_("body"); b.sphere((0, 0.08, 0.62), (0.66, 0.74, 0.6), "Duck_Feather", seg=36, rings=24)
b.sphere((0, -0.1, 0.5), (0.6, 0.6, 0.5), "Duck_Feather", seg=30, rings=20)
CRX = lambda t: 0.5 + 0.22 * t   # 어깨 망토(짧게 — 꼬리가 보이게)
CRY = lambda t: 0.52 + 0.26 * t
cbm = bmesh.new(); NU, NV = 28, 10; rows = []
for j in range(NV + 1):
    t_ = j / NV; zz = 1.12 - 0.42 * t_; r_ = []
    for i in range(NU + 1):
        a = math.radians(-12 + 204 * i / NU); rx, ry = CRX(t_), CRY(t_)
        r_.append(cbm.verts.new((rx * math.cos(a), 0.08 + ry * math.sin(a), zz)))
    rows.append(r_)
for j in range(NV):
    for i in range(NU):
        f_ = cbm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i])); f_.material_index = MATS.index(CAPEIN); f_.smooth = True
        if f_.normal.dot(f_.calc_center_median() - Vector((0, 0.08, f_.calc_center_median().z))) < 0: f_.normal_flip()
cme = bpy.data.meshes.new("cape"); cbm.to_mesh(cme); cbm.free(); cob = bpy.data.objects.new("cape_tmp", cme); bpy.context.collection.objects.link(cob)
for m_ in MATS: cme.materials.append(m_)
sm = cob.modifiers.new("S", "SOLIDIFY"); sm.thickness = 0.025; sm.offset = 1; sm.use_rim = True; sm.material_offset = -1   # 바깥 = 먹구름빛 · 안 = 보라 안감
dg = bpy.context.evaluated_depsgraph_get(); me2 = bpy.data.meshes.new_from_object(cob.evaluated_get(dg)); bpy.data.objects.remove(cob)
tb = bmesh.new(); tb.from_mesh(me2); b.merge(tb)
def cape_pt(a_deg, j_frac, off=0.035):
    zz = 1.12 - 0.42 * j_frac; a = math.radians(a_deg)
    return ((CRX(j_frac) + off) * math.cos(a), 0.08 + (CRY(j_frac) + off) * math.sin(a), zz)
for jf in (0.0, 1.0): b.tube([cape_pt(a, jf, 0.02) for a in range(-12, 193, 8)], 0.022, "Duck_Gold", sides=5)   # 금 테
for a0 in (55, 90, 125): b.tube([cape_pt(a0 + d, jf) for d, jf in ((0, 0.1), (8, 0.35), (-6, 0.45), (6, 0.7), (-3, 0.92))], 0.02, "Duck_BoltGlow", sides=5)   # 번개 무늬
b.sphere((0, -0.5, 1.08), (0.08, 0.05, 0.08), "Duck_Gold", seg=12, rings=8); b.sphere((0, -0.54, 1.08), (0.045, 0.03, 0.045), "Duck_Gem", seg=10, rings=6)   # 망토 고리 보석
# 꽁지(뒤로 솟은 뾰족한 인형 꼬리)
B_("tail").sphere((0, 0.78, 0.66), (0.3, 0.3, 0.28), "Duck_Feather", seg=18, rings=12)
B_("tail").cyl((0, 0.9, 0.72), (0, 1.12, 0.98), 0.2, "Duck_Feather", r1=0.03, seg=14)
# 머리: 크고 둥근 머리 · 옆으로 튀어나온 부리(위·아래 입술) · 검은 점 눈 + 흰 반짝임 · 번개 볏 · 금관
h = B_("head"); HC = (0, -0.18, 1.45)
h.sphere(HC, (0.5, 0.5, 0.49), "Duck_Feather", seg=34, rings=22)
h.sphere((0, -0.72, 1.36), (0.21, 0.27, 0.085), "Duck_Bill", seg=24, rings=12, rot=Matrix.Rotation(-0.18, 3, "X"))   # 위 입술(살짝 들림)
h.sphere((0, -0.66, 1.27), (0.18, 0.22, 0.065), "Duck_Bill", seg=22, rings=10, rot=Matrix.Rotation(0.1, 3, "X"))    # 아래 입술
for s in (-1, 1):
    ex = s * 0.3; h.sphere((ex, -0.53, 1.56), (0.07, 0.04, 0.08), "Duck_Pupil", seg=16, rings=10, rot=Matrix.Rotation(-s * 0.55, 3, "Z"))
    h.sphere((ex * 1.0 - s * 0.012, -0.565, 1.585), (0.016, 0.008, 0.016), "Duck_EyeWhite", seg=8, rings=5)
for k, (dx, ln, tilt) in enumerate(((0.0, 0.42, 0.0), (-0.09, 0.32, -0.35), (0.09, 0.32, 0.35))):            # 번개 볏(빛남)
    base = Vector((dx, -0.12, 1.98)); up = Vector((math.sin(tilt) * 0.6, 0.15, 1)).normalized(); side = Vector((1, 0, 0))
    pts = [base, base + up * ln * 0.35 + side * 0.06, base + up * ln * 0.5 - side * 0.05, base + up * ln * 0.8 + side * 0.05, base + up * ln]
    h.tube([tuple(p) for p in pts], 0.03, "Duck_CrestGlow", sides=6, taper=0.7)
h.cyl((0, -0.2, 1.86), (0, -0.2, 1.97), 0.25, "Duck_Gold", seg=24); h.torus((0, -0.2, 1.86), 0.25, 0.02, "Duck_Gold", seg=24, sides=5)   # 금관
for k in range(6):
    a = 2 * math.pi * k / 6 + math.pi / 6; px, py = math.cos(a) * 0.24, -0.2 + math.sin(a) * 0.24
    h.tube([(px, py, 1.97), (px * 1.05 + 0.02, py, 2.04), (px * 1.05 - 0.02, py, 2.07), (px * 1.08, py, 2.14)], 0.018, "Duck_Gold", sides=4, taper=0.8)
    if k % 2 == 0: h.sphere((px * 1.02, py - 0.005, 1.91), (0.025, 0.02, 0.025), "Duck_Gem", seg=8, rings=5)
# 작은 날개(오른 날개에 번개 홀)
for s, sd in ((1, "L"), (-1, "R")):
    w = B_(f"wing.{sd}"); w.sphere((s * 0.64, 0.05, 0.72), (0.12, 0.34, 0.26), "Duck_Feather", seg=18, rings=12, rot=Matrix.Rotation(-s * 0.25, 3, "Y"))
sp = B_("wing.R"); G = Vector((-0.74, -0.15, 0.62))
sp.cyl(tuple(G + Vector((0, 0, -0.5))), tuple(G + Vector((0, 0, 0.85))), 0.03, "Duck_Gold", seg=10)
for t in (-0.35, 0.0, 0.55): sp.torus(tuple(G + Vector((0, 0, t))), 0.035, 0.01, "Duck_Gold", seg=10, sides=4)
for k in range(6): sp.sphere(tuple(G + Vector((0.08 * math.cos(k), 0.08 * math.sin(k), 0.98 + 0.03 * (k % 2)))), (0.1, 0.1, 0.075), "Duck_StormCloud", seg=10, rings=6)
sp.tube([tuple(G + Vector(v)) for v in ((0, -0.01, 1.05), (0.07, -0.01, 1.18), (-0.05, -0.01, 1.24), (0.06, -0.01, 1.4), (-0.02, -0.01, 1.47))], 0.035, "Duck_BoltGlow", sides=5, taper=0.6)
# 다리 · 물갈퀴(인형처럼 짧게 — 몸 아래로 살짝)
for s, sd in ((1, "L"), (-1, "R")):
    l = B_(f"leg.{sd}"); l.cyl((s * 0.24, -0.05, 0.12), (s * 0.24, -0.06, 0.04), 0.07, "Duck_Bill", seg=10)
    l.sphere((s * 0.24, -0.22, 0.035), (0.17, 0.22, 0.035), "Duck_Bill", seg=16, rings=6)
objs = []
for bone, bld in PARTS.items():
    o = bld.done("D_" + bone); vg = o.vertex_groups.new(name=bone); vg.add(list(range(len(o.data.vertices))), 1.0, "REPLACE"); objs.append(o)
duck = join(objs, "ThunderDuck"); bind(duck, arm)

# ── 애니메이션
def R(bone, *pairs):
    W = Matrix.Identity(3)
    for ax, a in pairs: W = Matrix.Rotation(a, 3, ax) @ W
    Mb = arm.data.bones[bone].matrix_local.to_3x3(); return (Mb.inverted() @ W @ Mb).to_euler()
def anim(name, length, build):
    act = new_action(arm, name, length); build(); finish_action(arm, act); act.frame_start, act.frame_end = 1, length; return act
ALL = [x[0] for x in BONES]
def pose(f, loc=None, **kw):
    for bn in ALL:
        v = kw.get(bn.replace(".", "_")); key(arm, bn, f, rot=R(bn, *v) if v else None, loc=loc if (bn == "body" and loc is not None) else None)
def idle():
    for f, k in ((1, 0), (16, 1), (31, 0), (46, -1), (61, 0)):
        pose(f, body=[(Y, 0.04 * k)], head=[(Z, 0.08 * k), (X, -0.03 * abs(k))], wing_L=[(Y, -0.08 * abs(k))], wing_R=[(Y, 0.05 * abs(k))], tail=[(Z, 0.15 * k)])
def walk():
    for f in range(1, 32, 5):
        p = (f - 1) / 30 * 2 * math.pi; s_ = math.sin(p)
        pose(f, loc=Vector((0, 0.03 * abs(math.cos(p)), 0)), body=[(Y, 0.12 * s_)], leg_L=[(X, -0.45 * s_)], leg_R=[(X, 0.45 * s_)], head=[(Y, -0.06 * s_)], wing_L=[(Y, -0.2)], wing_R=[(Y, 0.2)], tail=[(Z, 0.3 * s_)])
def talk():
    for f, k in ((1, 0), (8, 1), (16, -0.5), (24, 1), (31, 0)):
        pose(f, head=[(X, 0.12 * k)], wing_L=[(Y, -0.6 * max(0, k)), (X, -0.4 * max(0, k))], body=[(X, 0.04 * k)])
def yes():
    for f, k in ((1, 0), (7, 1), (13, 0), (19, 1), (30, 0)): pose(f, head=[(X, 0.3 * k)], body=[(X, 0.05 * k)])
def no():
    for f, k in ((1, 0), (7, 1), (13, -1), (19, 1), (25, -1), (36, 0)): pose(f, head=[(Z, 0.35 * k)], wing_L=[(Y, -0.4 * abs(k))])
def laugh():   # 콰하하! 배를 내밀고 들썩
    for f, k in ((1, 0), (8, 1), (12, 0.6), (16, 1), (20, 0.6), (24, 1), (40, 0)):
        pose(f, loc=Vector((0, 0.05 * k, 0)), body=[(X, -0.15 * k)], head=[(X, -0.35 * k)], wing_L=[(Y, -0.9 * k)], wing_R=[(Y, 0.5 * k)], tail=[(Z, 0.3 * k)])
def thunder():   # 홀을 치켜들고 콰르릉!
    for f, k, s_ in ((1, 0, 0), (10, 1, 0), (16, 1, 1), (20, 1, 0.4), (30, 1, 0.3), (40, 0, 0)):
        pose(f, wing_R=[(Y, 0.5 * k), (X, -2.4 * k)], wing_L=[(Y, -0.7 * k)], head=[(X, -0.35 * k)], body=[(X, -0.1 * k), (Y, 0.05 * s_)], tail=[(Z, 0.4 * s_)])
A = {}
A["Idle"] = anim("Idle", 61, idle); A["Walk"] = anim("Walk", 31, walk); A["Talk"] = anim("Talk", 31, talk); A["Yes"] = anim("Yes", 30, yes)
A["No"] = anim("No", 36, no); A["Laugh"] = anim("Laugh", 40, laugh); A["Thunder"] = anim("Thunder", 40, thunder)
glb, fbx = export_all("ThunderDuck", OUT, [arm, duck])
os.makedirs(UNITY, exist_ok=True); shutil.copy(fbx, os.path.join(UNITY, "ThunderDuck.fbx")); print("EXPORTED ThunderDuck verts", len(duck.data.vertices))

def lights(sc, tgt):
    for loc, e in ((Vector((-1.5, -3.0, 3.0)), 150), (Vector((2.2, -1.0, 2.4)), 60), (Vector((0.5, 2.5, 3.0)), 90)):
        L_ = bpy.data.objects.new("L", bpy.data.lights.new("L", "AREA")); L_.data.energy = e; L_.data.size = 1.6; L_.location = loc; sc.collection.objects.link(L_)
        L_.rotation_euler = (tgt - loc).to_track_quat("-Z", "Y").to_euler()
if "--preview" in sys.argv:
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 40; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 720, 720
    w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.75, 0.95, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.7; sc.world = w
    lights(sc, Vector((0, 0, 1.1)))
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 50
    for n, loc, act, fr in (("thunder_duck_front.png", (1.2, -4.6, 1.6), "Idle", 1), ("thunder_duck_back.png", (-2.2, 4.0, 1.8), "Idle", 1), ("thunder_duck_thunder.png", (2.6, -3.8, 1.6), "Thunder", 18)):
        arm.animation_data_create(); arm.animation_data.action = A[act]; sc.frame_set(fr)
        cam.location = loc; cam.rotation_euler = (Vector((0, 0, 1.15)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = os.path.join(PRE, n); bpy.ops.render.render(write_still=True)
if "--portrait" in sys.argv:
    sc = bpy.context.scene
    for o in list(sc.objects):
        if o.type in ("CAMERA", "LIGHT"): bpy.data.objects.remove(o)
    arm.animation_data_create(); arm.animation_data.action = A["Idle"]; sc.frame_set(1)
    w = bpy.data.worlds.new("PW"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[1].default_value = 0.6; sc.world = w
    tgt = Vector((0, -0.2, 1.4)); lights(sc, tgt)
    cam = bpy.data.objects.new("PC", bpy.data.cameras.new("PC")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 50
    cam.location = tgt + Vector((-0.5, -2.6, 0.2)); cam.rotation_euler = (tgt - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.render.film_transparent = True
    sc.render.resolution_x, sc.render.resolution_y = 600, 720; sc.render.image_settings.color_mode = "RGBA"; sc.view_settings.view_transform = "Standard"
    sc.render.use_freestyle = True; sc.render.line_thickness_mode = "ABSOLUTE"; sc.render.line_thickness = 2.2
    fs = bpy.context.view_layer.freestyle_settings; ls = fs.linesets[0] if len(fs.linesets) else fs.linesets.new("L")
    ls.select_by_visibility = True; ls.select_silhouette = True; ls.select_border = True; ls.select_crease = False
    ls.linestyle = ls.linestyle or bpy.data.linestyles.new("Ink"); ls.linestyle.color = (0.15, 0.1, 0.05); ls.linestyle.thickness = 2.2
    sc.render.filepath = os.path.join(ROOT, "unity", "Assets", "Resources", "UI", "Portraits", "duck_normal.png"); bpy.ops.render.render(write_still=True); print("✔ duck portrait")
