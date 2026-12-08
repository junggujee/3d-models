"""천상국 황제 「황제오리 콰과광」(뇌황 雷皇) — 콰르릉 대공의 형, 천상국을 다스리는 황제(사용자 지정: 황제오리 · 기술은 감전).
모양: 노란 오리 인형(콰르릉 대공과 같은 몸 — docs/refs/thunder_duck_plush_ref.jpg)을 더 크게(키 약 2.6m) +
      흰 눈썹 깃(나이 든 황제) · 높은 황제관(금 띠 + 아치 넷 + 하늘빛 보석 + 꼭대기 구슬과 번개) · 바닥까지 끌리는 황제 망토(짙은 보랏빛 벨벳 + 흰 털 테두리 + 금 번개 자수 + 세운 깃) ·
      하늘색 어깨띠 + 금 훈장(번개) · 금 견장 · 오른 날개에 뇌정 삼지창(금 자루 · 먹구름 고리 · 빛나는 번개 날 셋).
뼈: root → body → head · wing.L/R · leg.L/R · tail · robe(망토 자락 흔들림)
애니메이션(30fps):
  대화 Idle61 Walk31 Talk31 Yes30 No36 Laugh40 Thunder40 Bow40(황제의 인사)
  전투 Windup24 Attack1 24(삼지창 찌르기, 타격 11) Attack2 24(옆으로 후려치기 11) Attack3 30(내려찍기 15) Smite40(뇌정 강림 — 창을 하늘로, 22)
       Storm36(번개 회오리 — 한 바퀴) Guard12 Dodge14 Hit18 Death50(뒤로 털썩 · 관이 기울어짐)
출력: exports/EmperorDuck.* → unity/Assets/Models/EmperorDuck.fbx · Resources/UI/Portraits/emperor_normal.png(--portrait) · previews/emperor_duck_*.png(--preview)
실행: <bpy 파이썬> blender/build_emperor_duck.py [--preview] [--portrait]"""
import sys, os, math, shutil
sys.path.insert(0, os.path.dirname(__file__))
from lib import *
import bpy, bmesh
from mathutils import Vector, Matrix
from meshkit import Frame, Builder
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "exports"); UNITY = os.path.join(ROOT, "unity", "Assets", "Models"); PRE = os.path.join(ROOT, "previews")
S = 1.24   # 대공(2.1m)보다 크게 → 약 2.6m
reset_scene()
def M_(n, c, rough=0.6, metal=0.0, sheen=0.0): m = mat(n, c, rough=rough, metal=metal, sheen=sheen); m.diffuse_color = (*c, 1); return m
FEATH = M_("Emp_Feather", (1.0, 0.76, 0.05), 0.8, sheen=0.25); BILL = M_("Emp_Bill", (1.0, 0.44, 0.06), 0.5)
EYEW = M_("Emp_EyeWhite", (0.98, 0.98, 0.96), 0.3); EYEB = M_("Emp_Pupil", (0.03, 0.03, 0.06), 0.2); BROW = M_("Emp_Brow", (0.97, 0.96, 0.92), 0.9, sheen=0.4)
ROBE = M_("Emp_Robe", (0.24, 0.1, 0.42), 0.75, sheen=0.5); ROBEIN = M_("Emp_RobeLining", (0.35, 0.65, 0.95), 0.7); FUR = M_("Emp_Ermine", (0.97, 0.96, 0.93), 0.95, sheen=0.6)
SPOT = M_("Emp_ErmineSpot", (0.05, 0.05, 0.07), 0.8); GOLD = M_("Emp_Gold", (0.96, 0.76, 0.3), 0.28, 0.95); SASH = M_("Emp_Sash", (0.4, 0.78, 1.0), 0.6, sheen=0.3)
BOLT = mat("Emp_BoltGlow", (0.75, 0.95, 1.0), emit=(0.55, 0.9, 1.0), emit_strength=6.0); CROWNG = mat("Emp_GemGlow", (0.5, 0.85, 1.0), emit=(0.4, 0.8, 1.0), emit_strength=2.5)
CLOUDM = M_("Emp_StormCloud", (0.36, 0.38, 0.5), 0.95)
MATS = [FEATH, BILL, EYEW, EYEB, BROW, ROBE, ROBEIN, FUR, SPOT, GOLD, SASH, BOLT, CROWNG, CLOUDM]
F = Frame(Vector((0, 0, 0)), (1, 0, 0), (0, 1, 0)); X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)
BONES = [("root", None, Vector((0, 0, 0)), Vector((0, 0, 0.2))), ("body", "root", Vector((0, 0, 0.25)), Vector((0, 0, 1.05))), ("head", "body", Vector((0, -0.12, 1.05)), Vector((0, -0.18, 1.95))),
         ("tail", "body", Vector((0, 0.7, 0.62)), Vector((0, 1.0, 0.95))), ("robe", "body", Vector((0, 0.55, 1.0)), Vector((0, 0.85, 0.1)))]
for s, sd in ((1, "L"), (-1, "R")):
    BONES += [(f"wing.{sd}", "body", Vector((s * 0.58, 0.0, 0.92)), Vector((s * 0.7, 0.05, 0.5))), (f"leg.{sd}", "root", Vector((s * 0.24, -0.05, 0.14)), Vector((s * 0.24, -0.06, 0.0)))]
BONES = [(n, p, h * S, t * S) for n, p, h, t in BONES]
arm = make_armature("EmperorRig", BONES)
PARTS = {}
def B_(bone):
    if bone not in PARTS: PARTS[bone] = Builder(MATS, F)
    return PARTS[bone]

# ── 몸(노란 오리 인형)
b = B_("body"); b.sphere((0, 0.08, 0.62), (0.66, 0.74, 0.6), "Emp_Feather", seg=36, rings=24)
b.sphere((0, -0.1, 0.5), (0.6, 0.6, 0.5), "Emp_Feather", seg=30, rings=20)
# 하늘색 어깨띠(왼어깨 → 오른허리) + 금 훈장
pts = []
for k in range(21):
    t = k / 20; ang = math.radians(-90) + (0.5 - t) * 1.9; zz = 1.0 - 0.5 * t
    r = 0.66 if zz > 0.7 else 0.7
    pts.append((r * math.cos(ang) * 0.98, -0.1 + r * math.sin(ang) * 0.96 - 0.02, zz))
b.tube(pts, 0.06, "Emp_Sash", sides=6)
b.cyl((0.08, -0.74, 0.74), (0.08, -0.78, 0.74), 0.12, "Emp_Gold", seg=20)
b.tube([(0.08 + 0.05 * dx, -0.785, 0.74 + dz) for dx, dz in ((-0.3, 0.09), (0.6, 0.01), (-0.5, -0.01), (0.3, -0.09))], 0.018, "Emp_BoltGlow", sides=5)
for k in range(8):
    a = 2 * math.pi * k / 8; b.sphere((0.08 + 0.13 * math.cos(a), -0.76, 0.74 + 0.13 * math.sin(a)), (0.025, 0.02, 0.025), "Emp_Gold", seg=6, rings=4)
# 금 견장(어깨) + 술
for s in (-1, 1):
    b.sphere((s * 0.5, -0.02, 1.05), (0.2, 0.22, 0.07), "Emp_Gold", seg=18, rings=8)
    for k in range(7):
        a = math.radians(-60 + 120 * k / 6); px, py = s * (0.5 + 0.2 * math.cos(a) * 0.9), -0.02 + 0.2 * math.sin(a)
        b.cyl((px, py, 1.02), (px * 1.03, py, 0.9), 0.014, "Emp_Gold", seg=5)

# ── 황제 망토(robe 뼈): 어깨에서 바닥까지, 뒤로 끌림 — 바깥 보랏빛 벨벳 · 안 하늘색 · 흰 털 테두리(검은 점) · 금 번개 자수 · 세운 깃
r_ = B_("robe")
RX = lambda t: 0.7 + 0.3 * t
RY = lambda t: 0.64 + 0.46 * t
def rz(t): return 1.13 - 1.08 * t
cbm = bmesh.new(); NU, NV = 32, 16; rows = []
for j in range(NV + 1):
    t_ = j / NV; r__ = []
    for i in range(NU + 1):
        a = math.radians(6 + 168 * i / NU); rx, ry = RX(t_), RY(t_)
        trail = 0.35 * t_ ** 2 * max(0.0, math.sin(a))   # 뒤쪽 자락이 끌림
        r__.append(cbm.verts.new((rx * math.cos(a), 0.08 + (ry + trail) * math.sin(a), rz(t_) + 0.015 * math.sin(a * 6) * t_)))
    rows.append(r__)
for j in range(NV):
    for i in range(NU):
        f_ = cbm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i])); f_.material_index = MATS.index(ROBEIN); f_.smooth = True
        c_ = f_.calc_center_median()
        if f_.normal.dot(c_ - Vector((0, 0.08, c_.z))) < 0: f_.normal_flip()
cme = bpy.data.meshes.new("robe"); cbm.to_mesh(cme); cbm.free(); cob = bpy.data.objects.new("robe_tmp", cme); bpy.context.collection.objects.link(cob)
for m_ in MATS: cme.materials.append(m_)
sm = cob.modifiers.new("S", "SOLIDIFY"); sm.thickness = 0.03; sm.offset = 1; sm.use_rim = True; sm.material_offset = -1   # 바깥 = ROBE(안감 앞 칸)
dg = bpy.context.evaluated_depsgraph_get(); me2 = bpy.data.meshes.new_from_object(cob.evaluated_get(dg)); bpy.data.objects.remove(cob)
tb = bmesh.new(); tb.from_mesh(me2); r_.merge(tb)
def robe_pt(a_deg, t, off=0.04):
    a = math.radians(a_deg); trail = 0.35 * t ** 2 * max(0.0, math.sin(a))
    return ((RX(t) + off) * math.cos(a), 0.08 + (RY(t) + off + trail) * math.sin(a), rz(t) + 0.015 * math.sin(a * 6) * t)
# 흰 털 테두리: 아랫단 + 앞섶 두 줄
hem = [robe_pt(a, 1.0, 0.02) for a in range(6, 175, 6)]
r_.tube(hem, 0.07, "Emp_Ermine", sides=8)
for a0 in (6, 174):
    r_.tube([robe_pt(a0, t / 10, 0.03) for t in range(0, 11)], 0.065, "Emp_Ermine", sides=8)
for k, p in enumerate(hem[::2]):
    if k % 2 == 0: r_.sphere((p[0] * 1.03, p[1] + (0.02 if p[1] > 0.08 else -0.02), p[2] + 0.01), (0.022, 0.022, 0.04), "Emp_ErmineSpot", seg=6, rings=4)
# 금 번개 자수(등 쪽 세 줄기) + 금 테
for a0 in (60, 90, 120):
    r_.tube([robe_pt(a0 + d, t) for d, t in ((0, 0.18), (9, 0.4), (-7, 0.52), (8, 0.74), (-3, 0.92))], 0.024, "Emp_Gold", sides=5)
r_.tube([robe_pt(a, 0.0, 0.03) for a in range(6, 175, 8)], 0.02, "Emp_Gold", sides=5)
# 세운 깃(흰 털 · 머리 뒤로 부채꼴)
for i in range(13):
    a = math.radians(-10 + 200 * i / 12); px, py = 0.5 * math.cos(a), 0.08 + 0.46 * math.sin(a)
    r_.sphere((px, py, 1.2), (0.09, 0.09, 0.16), "Emp_Ermine", seg=10, rings=8)
r_.sphere((0, -0.48, 1.1), (0.1, 0.06, 0.1), "Emp_Gold", seg=12, rings=8); r_.sphere((0, -0.53, 1.1), (0.055, 0.03, 0.055), "Emp_GemGlow", seg=10, rings=6)   # 망토 고리

# 꽁지는 망토 속(뼈만 둠 — 망토 밖으로 뚫고 나오지 않게)

# ── 머리: 둥근 머리 · 부리 · 점 눈 · 흰 눈썹 깃(나이 든 황제) · 높은 황제관
h = B_("head"); HC = (0, -0.18, 1.45)
h.sphere(HC, (0.5, 0.5, 0.49), "Emp_Feather", seg=34, rings=22)
h.sphere((0, -0.72, 1.36), (0.21, 0.27, 0.085), "Emp_Bill", seg=24, rings=12, rot=Matrix.Rotation(-0.18, 3, "X"))
h.sphere((0, -0.66, 1.27), (0.18, 0.22, 0.065), "Emp_Bill", seg=22, rings=10, rot=Matrix.Rotation(0.1, 3, "X"))
for s in (-1, 1):
    ex = s * 0.3; h.sphere((ex, -0.53, 1.55), (0.07, 0.04, 0.075), "Emp_Pupil", seg=16, rings=10, rot=Matrix.Rotation(-s * 0.55, 3, "Z"))
    h.sphere((ex - s * 0.012, -0.565, 1.575), (0.016, 0.008, 0.016), "Emp_EyeWhite", seg=8, rings=5)
    # 흰 눈썹 깃: 눈 위에서 바깥으로 길게 늘어짐(엄숙한 노황제)
    h.tube([(s * 0.16, -0.6, 1.68), (s * 0.3, -0.6, 1.7), (s * 0.44, -0.52, 1.68), (s * 0.56, -0.4, 1.6)], 0.035, "Emp_Brow", sides=6, taper=0.4)
# 황제관: 금 띠 + 아치 넷 + 보석 + 꼭대기 구슬 + 번개
CB = Vector((0, -0.2, 1.86)); CR = 0.27
h.cyl(tuple(CB), tuple(CB + Vector((0, 0, 0.16))), CR, "Emp_Gold", seg=28); h.torus(tuple(CB), CR, 0.025, "Emp_Ermine", seg=28, sides=6)
h.torus(tuple(CB + Vector((0, 0, 0.16))), CR, 0.02, "Emp_Gold", seg=28, sides=5)
h.sphere(tuple(CB + Vector((0, 0, 0.2))), (CR * 0.92, CR * 0.92, 0.2), "Emp_Robe", seg=20, rings=10)   # 관 안 벨벳 모자
for k in range(4):
    a = math.pi / 4 + k * math.pi / 2; d = Vector((math.cos(a), math.sin(a), 0))
    h.tube([tuple(CB + d * CR + Vector((0, 0, 0.16))), tuple(CB + d * CR * 0.85 + Vector((0, 0, 0.36))), tuple(CB + d * CR * 0.4 + Vector((0, 0, 0.46))), tuple(CB + Vector((0, 0, 0.48)))], 0.022, "Emp_Gold", sides=5)
for k in range(8):
    a = 2 * math.pi * k / 8; p = CB + Vector((math.cos(a) * CR * 1.02, math.sin(a) * CR * 1.02, 0.08))
    h.sphere(tuple(p), (0.035, 0.03, 0.04), "Emp_GemGlow" if k % 2 == 0 else "Emp_Gold", seg=8, rings=6)
top = CB + Vector((0, 0, 0.52)); h.sphere(tuple(top), (0.07, 0.07, 0.07), "Emp_Gold", seg=14, rings=10)
h.tube([tuple(top + Vector(v)) for v in ((0, 0, 0.05), (0.05, 0, 0.14), (-0.04, 0, 0.18), (0.04, 0, 0.3))], 0.025, "Emp_BoltGlow", sides=5, taper=0.5)

# ── 날개(오른 날개 = 뇌정 삼지창)
for s, sd in ((1, "L"), (-1, "R")):
    w = B_(f"wing.{sd}"); w.sphere((s * 0.64, 0.05, 0.72), (0.12, 0.34, 0.26), "Emp_Feather", seg=18, rings=12, rot=Matrix.Rotation(-s * 0.25, 3, "Y"))
sp = B_("wing.R"); G = Vector((-0.76, -0.18, 0.62))
sp.cyl(tuple(G + Vector((0, 0, -0.58))), tuple(G + Vector((0, 0, 1.15))), 0.034, "Emp_Gold", seg=10)
for t in (-0.5, -0.1, 0.4, 0.8): sp.torus(tuple(G + Vector((0, 0, t))), 0.042, 0.012, "Emp_Gold", seg=10, sides=4)
for k in range(7): sp.sphere(tuple(G + Vector((0.1 * math.cos(k * 0.9), 0.1 * math.sin(k * 0.9), 1.12 + 0.03 * (k % 2)))), (0.11, 0.11, 0.08), "Emp_StormCloud", seg=10, rings=6)
sp.cyl(tuple(G + Vector((-0.2, 0, 1.2))), tuple(G + Vector((0.2, 0, 1.2))), 0.03, "Emp_Gold", seg=8)   # 가로대
for dx, ln in ((-0.19, 0.32), (0.0, 0.48), (0.19, 0.32)):                                                       # 번개 날 셋
    base = G + Vector((dx, 0, 1.2))
    sp.tube([tuple(base + Vector(v)) for v in ((0, 0, 0), (0.05, 0, ln * 0.35), (-0.05, 0, ln * 0.55), (0.04, 0, ln * 0.8), (0, 0, ln))], 0.04, "Emp_BoltGlow", sides=5, taper=0.85)

# ── 다리 · 물갈퀴
for s, sd in ((1, "L"), (-1, "R")):
    l = B_(f"leg.{sd}"); l.cyl((s * 0.24, -0.05, 0.12), (s * 0.24, -0.06, 0.04), 0.07, "Emp_Bill", seg=10)
    l.sphere((s * 0.24, -0.22, 0.035), (0.17, 0.22, 0.035), "Emp_Bill", seg=16, rings=6)

objs = []
for bone, bld in PARTS.items():
    o = bld.done("E_" + bone); o.data.transform(Matrix.Scale(S, 4))
    vg = o.vertex_groups.new(name=bone); vg.add(list(range(len(o.data.vertices))), 1.0, "REPLACE"); objs.append(o)
duck = join(objs, "EmperorDuck"); bind(duck, arm)

# ── 애니메이션
def R(bone, *pairs):
    W = Matrix.Identity(3)
    for ax, a in pairs: W = Matrix.Rotation(a, 3, ax) @ W
    Mb = arm.data.bones[bone].matrix_local.to_3x3(); return (Mb.inverted() @ W @ Mb).to_euler()
def anim(name, length, build):
    act = new_action(arm, name, length); build(); finish_action(arm, act); act.frame_start, act.frame_end = 1, length; return act
ALL = [x[0] for x in BONES]
def pose(f, loc=None, rootrot=None, **kw):
    for bn in ALL:
        v = kw.get(bn.replace(".", "_"))
        if bn == "root" and rootrot is not None: v = rootrot
        key(arm, bn, f, rot=R(bn, *v) if v else None, loc=(loc * S) if (bn == "body" and loc is not None) else None)
V = Vector
def idle():
    for f, k in ((1, 0), (16, 1), (31, 0), (46, -1), (61, 0)):
        pose(f, body=[(Y, 0.03 * k)], head=[(Z, 0.06 * k), (X, -0.05)], wing_L=[(Y, -0.06 * abs(k))], wing_R=[(Y, 0.04 * abs(k))], tail=[(Z, 0.12 * k)], robe=[(Z, -0.04 * k)])
def walk():
    for f in range(1, 32, 5):
        p = (f - 1) / 30 * 2 * math.pi; s_ = math.sin(p)
        pose(f, loc=V((0, 0.02 * abs(math.cos(p)), 0)), body=[(Y, 0.08 * s_)], leg_L=[(X, -0.4 * s_)], leg_R=[(X, 0.4 * s_)], head=[(Y, -0.05 * s_)], wing_R=[(Y, 0.15)], tail=[(Z, 0.25 * s_)], robe=[(X, 0.08 + 0.04 * abs(s_)), (Z, -0.1 * s_)])
def talk():
    for f, k in ((1, 0), (8, 1), (16, -0.5), (24, 1), (31, 0)):
        pose(f, head=[(X, 0.1 * k)], wing_L=[(Y, -0.6 * max(0, k)), (X, -0.4 * max(0, k))], body=[(X, 0.03 * k)])
def yes():
    for f, k in ((1, 0), (8, 1), (16, 0), (30, 0)): pose(f, head=[(X, 0.28 * k)], body=[(X, 0.04 * k)])
def no():
    for f, k in ((1, 0), (7, 1), (13, -1), (19, 1), (25, -1), (36, 0)): pose(f, head=[(Z, 0.3 * k)], wing_L=[(Y, -0.3 * abs(k))])
def laugh():
    for f, k in ((1, 0), (8, 1), (12, 0.6), (16, 1), (20, 0.6), (24, 1), (40, 0)):
        pose(f, loc=V((0, 0.04 * k, 0)), body=[(X, -0.14 * k)], head=[(X, -0.35 * k)], wing_L=[(Y, -0.9 * k)], tail=[(Z, 0.3 * k)], robe=[(X, 0.06 * k)])
def thunder():
    for f, k, s_ in ((1, 0, 0), (10, 1, 0), (16, 1, 1), (20, 1, 0.4), (30, 1, 0.3), (40, 0, 0)):
        pose(f, wing_R=[(Y, 0.5 * k), (X, -2.3 * k)], wing_L=[(Y, -0.7 * k)], head=[(X, -0.3 * k)], body=[(X, -0.1 * k), (Y, 0.04 * s_)], robe=[(X, 0.15 * s_)])
def bow():      # 황제의 인사: 창을 세우고 고개를 깊이 — 위엄 있게
    for f, k in ((1, 0), (12, 1), (26, 1), (40, 0)):
        pose(f, body=[(X, 0.22 * k)], head=[(X, 0.3 * k)], wing_L=[(X, 0.6 * k), (Y, -0.2 * k)], robe=[(X, -0.12 * k)])
def windup():   # 창을 뒤로 당겨 번개를 모음
    for f, k in ((1, 0), (12, 1), (24, 1)):
        pose(f, body=[(Z, 0.35 * k), (X, -0.08 * k)], wing_R=[(X, -1.0 * k), (Y, 0.4 * k)], wing_L=[(Y, -0.5 * k)], head=[(Z, -0.25 * k)], robe=[(Z, -0.15 * k)])
def attack1():  # 찌르기(타격 11)
    for f, l, k in ((1, 0, 0.4), (8, -0.02, 0.8), (11, 0.12, -0.4), (16, 0.1, -0.3), (24, 0, 0)):
        pose(f, loc=V((0, -l, 0)), body=[(Z, 0.3 * k), (X, 0.1 * max(0, -k))], wing_R=[(X, -1.4 + 0.2 * k), (Z, -0.6 * max(0, -k))], head=[(Z, -0.15 * k)], robe=[(X, 0.12 * max(0, -k))])
def attack2():  # 옆으로 후려치기(타격 11)
    for f, k in ((1, 0), (7, 1), (11, -1), (16, -1.1), (24, 0)):
        pose(f, body=[(Z, 0.5 * k)], wing_R=[(Y, 0.9 * abs(k)), (X, -0.8 * abs(k)), (Z, 0.6 * k)], wing_L=[(Y, -0.4 * abs(k))], head=[(Z, -0.2 * k)], robe=[(Z, -0.3 * k)], tail=[(Z, 0.4 * k)])
def attack3():  # 내려찍기(타격 15)
    for f, k, l in ((1, 0, 0), (9, 1, 0.06), (15, -1, -0.04), (22, -1, -0.04), (30, 0, 0)):
        pose(f, loc=V((0, 0, l)), body=[(X, -0.2 * k)], wing_R=[(X, -2.6 if k > 0 else -0.6 if k < 0 else 0)], head=[(X, -0.25 * k)], robe=[(X, 0.15 * abs(k))])
def smite():    # 뇌정 강림: 창을 하늘로 높이 → 번개가 떨어짐(타격 22)
    for f, k, s_ in ((1, 0, 0), (10, 1, 0), (18, 1.1, 0.3), (22, 1.1, 1), (26, 1, 0.5), (34, 0.6, 0.2), (40, 0, 0)):
        pose(f, loc=V((0, 0, 0.08 * k)), wing_R=[(Y, 0.3 * k), (X, -2.8 * min(1, k))], wing_L=[(Y, -1.1 * k), (X, -0.6 * k)], head=[(X, -0.45 * k)], body=[(X, -0.15 * k), (Z, 0.05 * s_)], robe=[(X, 0.3 * s_)], tail=[(Z, 0.4 * s_)])
def storm():    # 번개 회오리: 창을 옆으로 뻗고 한 바퀴
    for f in range(1, 37, 3):
        t = (f - 1) / 35; ang = -2 * math.pi * min(1, max(0, (t - 0.1) / 0.75))
        k = math.sin(math.pi * min(1, t / 0.9))
        pose(f, rootrot=[(Z, ang)], wing_R=[(Y, 1.3 * k), (X, -0.6 * k)], wing_L=[(Y, -1.0 * k)], robe=[(Z, 0.35 * k)], tail=[(Z, -0.4 * k)], head=[(X, -0.1 * k)])
def guard():
    for f in (1, 12): pose(f, body=[(X, 0.08)], wing_R=[(X, -1.2), (Z, -1.1)], wing_L=[(Y, -0.6), (X, -0.6)], head=[(X, 0.15)])
def dodge():
    for f, l in ((1, 0), (6, 1), (14, 0)): pose(f, loc=V((0.3 * l, 0, -0.05 * l)), body=[(Y, -0.3 * l)], robe=[(Y, 0.3 * l)], head=[(Y, 0.15 * l)])
def hit():
    for f, k in ((1, 0), (4, 1), (10, 0.5), (18, 0)): pose(f, loc=V((0, 0.06 * k, 0)), body=[(X, -0.22 * k)], head=[(X, -0.35 * k)], wing_L=[(Y, -0.5 * k)], wing_R=[(Y, 0.4 * k)], robe=[(X, 0.12 * k)])
def death():    # 비틀 → 뒤로 털썩, 관이 기울고 창이 떨어짐
    for f, k, d in ((1, 0, 0), (10, 0.5, 0), (20, 0.2, 0.4), (34, 0, 1), (50, 0, 1)):
        pose(f, loc=V((0, 0.2 * d, -0.2 * d)), body=[(X, -1.3 * d), (Y, 0.15 * k)], head=[(X, -0.4 * d), (Z, 0.4 * k)], wing_R=[(Y, 1.3 * d), (X, 0.4 * d)], wing_L=[(Y, -1.3 * d)],
             leg_L=[(X, -0.8 * d)], leg_R=[(X, -0.6 * d)], robe=[(X, 0.6 * d)], tail=[(X, 0.3 * d)])
A = {}
for nm, ln, fn in (("Idle", 61, idle), ("Walk", 31, walk), ("Talk", 31, talk), ("Yes", 30, yes), ("No", 36, no), ("Laugh", 40, laugh), ("Thunder", 40, thunder), ("Bow", 40, bow),
                   ("Windup", 24, windup), ("Attack1", 24, attack1), ("Attack2", 24, attack2), ("Attack3", 30, attack3), ("Smite", 40, smite), ("Storm", 36, storm),
                   ("Guard", 12, guard), ("Dodge", 14, dodge), ("Hit", 18, hit), ("Death", 50, death)):
    A[nm] = anim(nm, ln, fn)
glb, fbx = export_all("EmperorDuck", OUT, [arm, duck])
os.makedirs(UNITY, exist_ok=True); shutil.copy(fbx, os.path.join(UNITY, "EmperorDuck.fbx")); print("EXPORTED EmperorDuck verts", len(duck.data.vertices))

def lights(sc, tgt):
    for loc, e in ((Vector((-1.8, -3.6, 3.6)), 200), (Vector((2.6, -1.2, 3.0)), 80), (Vector((0.5, 3.0, 3.6)), 120)):
        L_ = bpy.data.objects.new("L", bpy.data.lights.new("L", "AREA")); L_.data.energy = e; L_.data.size = 1.8; L_.location = loc; sc.collection.objects.link(L_)
        L_.rotation_euler = (tgt - loc).to_track_quat("-Z", "Y").to_euler()
if "--preview" in sys.argv:
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 36; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 640, 720
    w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.75, 0.95, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.7; sc.world = w
    lights(sc, Vector((0, 0, 1.4)))
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 50
    shots = (("emperor_duck_front.png", (1.6, -6.0, 2.0), "Idle", 1), ("emperor_duck_back.png", (-2.8, 5.2, 2.2), "Idle", 1),
             ("emperor_duck_smite.png", (3.4, -5.0, 2.0), "Smite", 22), ("emperor_duck_attack1.png", (4.6, -3.6, 1.8), "Attack1", 11),
             ("emperor_duck_attack2.png", (1.0, -6.0, 2.0), "Attack2", 11), ("emperor_duck_attack3.png", (4.8, -3.0, 2.0), "Attack3", 9),
             ("emperor_duck_storm.png", (2.0, -5.6, 2.2), "Storm", 16), ("emperor_duck_death.png", (4.6, -3.8, 2.6), "Death", 50), ("emperor_duck_bow.png", (3.6, -4.6, 1.8), "Bow", 20))
    for n, loc, act, fr in shots:
        arm.animation_data_create(); arm.animation_data.action = A[act]; sc.frame_set(fr)
        cam.location = loc; tg = Vector((0, 0, 1.35 if act not in ("Death",) else 0.6)); cam.rotation_euler = (tg - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(PRE, n); bpy.ops.render.render(write_still=True)
if "--portrait" in sys.argv:
    sc = bpy.context.scene
    for o in list(sc.objects):
        if o.type in ("CAMERA", "LIGHT"): bpy.data.objects.remove(o)
    for nm, act, fr in (("emperor_normal.png", "Idle", 1), ("emperor_angry.png", "Thunder", 18), ("emperor_happy.png", "Laugh", 16)):
        arm.animation_data_create(); arm.animation_data.action = A[act]; sc.frame_set(fr)
        w = bpy.data.worlds.new("PW"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[1].default_value = 0.6; sc.world = w
        tgt = Vector((0, -0.25, 1.85)); lights(sc, tgt)
        cam = bpy.data.objects.new("PC", bpy.data.cameras.new("PC")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 50
        cam.location = tgt + Vector((-0.6, -3.4, 0.25)); cam.rotation_euler = (tgt - cam.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.engine = "CYCLES"; sc.cycles.samples = 40; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.render.film_transparent = True
        sc.render.resolution_x, sc.render.resolution_y = 600, 720; sc.render.image_settings.color_mode = "RGBA"; sc.view_settings.view_transform = "Standard"
        sc.render.use_freestyle = True; sc.render.line_thickness_mode = "ABSOLUTE"; sc.render.line_thickness = 2.2
        fs = bpy.context.view_layer.freestyle_settings; ls = fs.linesets[0] if len(fs.linesets) else fs.linesets.new("L")
        ls.select_by_visibility = True; ls.select_silhouette = True; ls.select_border = True; ls.select_crease = False
        ls.linestyle = ls.linestyle or bpy.data.linestyles.new("Ink"); ls.linestyle.color = (0.15, 0.1, 0.05); ls.linestyle.thickness = 2.2
        sc.render.filepath = os.path.join(ROOT, "unity", "Assets", "Resources", "UI", "Portraits", nm); bpy.ops.render.render(write_still=True); print("✔", nm)
        for o in list(sc.objects):
            if o.type in ("CAMERA", "LIGHT"): bpy.data.objects.remove(o)
