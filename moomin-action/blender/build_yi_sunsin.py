"""거북선 격투장 보스 — 수군 대장 이순신(실존 조선 장수를 역사 자료로 새로 디자인한 오리지널 3D 모델).
※ 다른 게임 캐릭터를 재현한 것이 아님: 두정갑·투구(상모·드림)·호심경·광다회·환도(실물 이순신 장검 약 197cm 비례)·각궁·동개는 조선 역사 장비.
   사용자 지정: 무기색 = 파랑(칼집·손잡이·술·활 줌통).
비율: 키 2.25m · 7.5등신(머리 0.30m). 앞 = -Y(Unity +Z), 왼쪽 = +X.
물체(모두 YiSunsinRig 에 뼈마다 100% 결합 — 조각마다 뼈 하나):
  YiSunsin_Body(얼굴·상투·망건·두정갑·견갑·호심경·광다회·갑옷 자락 4쪽·토시·목화) · YiSunsin_Helmet(투구: 검은 옻칠 · 금 테 · 차양 · 삼지창 · 붉은 상모 · 드림 — 빼면 상투 머리)
  YiSunsin_Sword(장검, 오른손) · YiSunsin_Scabbard(파란 칼집 + 멜빵, 등) · YiSunsin_Quiver(오른쪽 허리 시복 + 화살 7) · YiSunsin_BowCase(왼쪽 허리 궁대 + 꽂힌 각궁)
  YiSunsin_Gakgung(왼손 각궁 — 기본은 Unity 에서 숨기고 Shoot 때만 보임)
클립(30fps, 곰·인간형 적과 같은 타격 프레임): Idle 61 · Walk 31 · Run 21 · Windup 20 · Attack1 24(대각 베기, 11) · Attack2 24(가로 베기, 11) · Attack3 30(두 손 내려찍기, 14)
  · Guard 12 · Dodge 14 · Hit 18 · Death 40 · Shoot 30(각궁, 놓는 프레임 20)
실행: <bpy 파이썬> blender/build_yi_sunsin.py [--preview] [--portrait]
출력: exports/YiSunsin.{fbx,glb,blend} → unity/Assets/Models/YiSunsin.fbx · previews/yi_sunsin_*.png · Resources/UI/Portraits/yisunsin_normal.png"""
import sys, os, math, shutil
sys.path.insert(0, os.path.dirname(__file__))
from lib import *
import bpy, bmesh
from mathutils import Vector, Matrix, Euler
from meshkit import Frame, Builder
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "exports"); UNITY = os.path.join(ROOT, "unity", "Assets", "Models"); PRE = os.path.join(ROOT, "previews")
reset_scene()
def M_(n, c, rough=0.8, metal=0.0, sheen=0.0): m = mat(n, c, rough=rough, metal=metal, sheen=sheen); m.diffuse_color = (*c, 1); return m
SKIN = M_("Yi_Skin", (0.6, 0.4, 0.28), 0.6); HAIR = M_("Yi_Hair", (0.03, 0.03, 0.035), 0.55); EYEW = M_("Yi_EyeWhite", (0.92, 0.9, 0.86), 0.4); IRIS = M_("Yi_Iris", (0.09, 0.06, 0.04), 0.3)
LIP = M_("Yi_Lip", (0.45, 0.25, 0.2), 0.6)
NAVY = M_("Yi_Navy", (0.035, 0.06, 0.17), 0.7); NAVY2 = M_("Yi_NavyDeep", (0.02, 0.035, 0.1), 0.7); CREAM = M_("Yi_Trim", (0.74, 0.69, 0.58), 0.85)
BRASS = M_("Yi_Brass", (0.72, 0.53, 0.22), 0.38, 0.85); INNER = M_("Yi_Inner", (0.5, 0.56, 0.64), 0.85); BELT = M_("Yi_Belt", (0.82, 0.6, 0.18), 0.7)
LACQ = M_("Yi_Lacquer", (0.03, 0.03, 0.04), 0.28, 0.2); PLUME = M_("Yi_Plume", (0.66, 0.06, 0.06), 0.9); BOOT = M_("Yi_Boot", (0.05, 0.045, 0.045), 0.55)
LEATH = M_("Yi_Leather", (0.22, 0.13, 0.07), 0.7)
BLUE = M_("Yi_WeaponBlue", (0.06, 0.22, 0.62), 0.3, 0.1); BLUE2 = M_("Yi_WeaponBlueDark", (0.03, 0.1, 0.32), 0.4); STEEL = M_("Yi_Steel", (0.78, 0.8, 0.84), 0.18, 1.0)
WHITE = M_("Yi_Cord", (0.92, 0.92, 0.9), 0.7); BWOOD = M_("Yi_BowWood", (0.42, 0.24, 0.11), 0.5); HORN = M_("Yi_Horn", (0.09, 0.07, 0.06), 0.35); BARK = M_("Yi_Bark", (0.6, 0.34, 0.16), 0.8)
BONE = M_("Yi_BowTip", (0.85, 0.8, 0.68), 0.5); FLETCH = M_("Yi_Fletch", (0.85, 0.85, 0.82), 0.9); SHAFT = M_("Yi_Shaft", (0.62, 0.48, 0.3), 0.7)
MATS = [SKIN, HAIR, EYEW, IRIS, LIP, NAVY, NAVY2, CREAM, BRASS, INNER, BELT, LACQ, PLUME, BOOT, LEATH, BLUE, BLUE2, STEEL, WHITE, BWOOD, HORN, BARK, BONE, FLETCH, SHAFT]
F = Frame(Vector((0, 0, 0)), (1, 0, 0), (0, 1, 0)); X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)

# ── 뼈대(앞 = -Y, 왼쪽 = +X)
SH, EL, WR = (0.24, 0.0, 1.77), (0.30, -0.005, 1.43), (0.335, -0.03, 1.13)
HIP, KN, AN = (0.1, 0.0, 1.03), (0.115, -0.01, 0.58), (0.12, 0.005, 0.1)
def L(p, s): return Vector((p[0] * s, p[1], p[2]))
BONES = [("root", None, Vector((0, 0, 0)), Vector((0, 0, 0.25))), ("hips", "root", Vector((0, 0, 1.04)), Vector((0, 0, 1.28))),
         ("spine", "hips", Vector((0, 0, 1.28)), Vector((0, 0, 1.56))), ("chest", "spine", Vector((0, 0, 1.56)), Vector((0, 0, 1.84))),
         ("neck", "chest", Vector((0, 0, 1.84)), Vector((0, 0, 1.95))), ("head", "neck", Vector((0, 0, 1.95)), Vector((0, 0, 2.25)))]
for s, sd in ((1, "L"), (-1, "R")):
    BONES += [(f"upper_arm.{sd}", "chest", L(SH, s), L(EL, s)), (f"forearm.{sd}", f"upper_arm.{sd}", L(EL, s), L(WR, s)), (f"hand.{sd}", f"forearm.{sd}", L(WR, s), L((0.345, -0.04, 1.0), s)),
              (f"thigh.{sd}", "hips", L(HIP, s), L(KN, s)), (f"shin.{sd}", f"thigh.{sd}", L(KN, s), L(AN, s)), (f"foot.{sd}", f"shin.{sd}", L(AN, s), L((0.12, -0.15, 0.03), s))]
arm = make_armature("YiSunsinRig", BONES)

# ── 조각 모으기: (물체, 뼈) → Builder
PARTS = {}
def B(obj, bone):
    k = (obj, bone)
    if k not in PARTS: PARTS[k] = Builder(MATS, F)
    return PARTS[k]
def dome(b, c, r, mat, rot=None, seg=28, rings=9):
    """위쪽 반타원체(아래는 평평한 뚜껑)."""
    R = rot if rot is not None else Matrix.Identity(3); c = Vector(c); bm = b.bm; mi = b.M(mat); rows = []
    for j in range(rings):
        ph = (math.pi / 2) * j / rings
        rows.append([bm.verts.new(c + R @ Vector((r[0] * math.cos(ph) * math.cos(t), r[1] * math.cos(ph) * math.sin(t), r[2] * math.sin(ph)))) for t in [2 * math.pi * i / seg for i in range(seg)]])
    top = bm.verts.new(c + R @ Vector((0, 0, r[2])))
    for j in range(rings - 1):
        for i in range(seg): f = bm.faces.new((rows[j][i], rows[j][(i + 1) % seg], rows[j + 1][(i + 1) % seg], rows[j + 1][i])); f.material_index = mi; f.smooth = True
    for i in range(seg): f = bm.faces.new((rows[-1][i], rows[-1][(i + 1) % seg], top)); f.material_index = mi; f.smooth = True
    f = bm.faces.new(list(reversed(rows[0]))); f.material_index = mi
def loft(b, secs, mat, seg=30):
    """secs: (z, cx, cy, rx, ry) 아래 → 위. 위아래 막음."""
    bm = b.bm; mi = b.M(mat); rings = [[bm.verts.new((cx + rx * math.cos(t), cy + ry * math.sin(t), z)) for t in [2 * math.pi * i / seg for i in range(seg)]] for z, cx, cy, rx, ry in secs]
    for j in range(len(rings) - 1):
        for i in range(seg): f = bm.faces.new((rings[j][i], rings[j][(i + 1) % seg], rings[j + 1][(i + 1) % seg], rings[j + 1][i])); f.material_index = mi; f.smooth = True
    bm.faces.new(list(reversed(rings[0]))).material_index = mi; bm.faces.new(rings[-1]).material_index = mi
def ring_path(cx, cy, z, rx, ry, n=36): return [(cx + rx * math.cos(2 * math.pi * i / n), cy + ry * math.sin(2 * math.pi * i / n), z) for i in range(n + 1)]
def stud(b, p, r=0.011): b.sphere(tuple(p), (r, r, r * 0.8), "Yi_Brass", seg=8, rings=5)

# ══ 몸통(두정갑) ══════════════════════════════════════
TORSO = [(1.04, 0, 0.0, 0.17, 0.12), (1.12, 0, 0.0, 0.19, 0.13), (1.22, 0, 0.0, 0.185, 0.125), (1.30, 0, 0.0, 0.175, 0.12), (1.42, 0, -0.005, 0.185, 0.125),
         (1.52, 0, -0.01, 0.205, 0.135), (1.62, 0, -0.012, 0.225, 0.145), (1.72, 0, -0.008, 0.235, 0.14), (1.80, 0, 0.0, 0.22, 0.125), (1.86, 0, 0.005, 0.15, 0.09), (1.89, 0, 0.005, 0.07, 0.06)]
def sec_at(z):
    for a, c in zip(TORSO, TORSO[1:]):
        if a[0] <= z <= c[0]: t = (z - a[0]) / (c[0] - a[0]); return tuple(a[i] + (c[i] - a[i]) * t for i in range(5))
    return TORSO[0] if z < TORSO[0][0] else TORSO[-1]
def torso_pt(z, th, off=0.0):
    _, cx, cy, rx, ry = sec_at(z); return Vector((cx + (rx + off) * math.cos(th), cy + (ry + off) * math.sin(th), z))
def front_y(x, z, off=0.012):
    _, cx, cy, rx, ry = sec_at(z); q = max(0.05, 1 - ((x - cx) / rx) ** 2); return cy - ry * math.sqrt(q) - off
loft(B("Body", "hips"), [s for s in TORSO if s[0] <= 1.30], "Yi_Navy")
loft(B("Body", "spine"), [s for s in TORSO if 1.30 <= s[0] <= 1.62], "Yi_Navy")
loft(B("Body", "chest"), [s for s in TORSO if s[0] >= 1.62], "Yi_Navy")
for z in [1.10 + 0.075 * k for k in range(10)]:                                                  # 놋쇠 징(앞 여밈 자리 빼고)
    bone = "hips" if z < 1.3 else "spine" if z < 1.62 else "chest"
    for k in range(16):
        th = 2 * math.pi * (k + 0.5 * ((round((z - 1.1) / 0.075)) % 2)) / 16
        if abs(math.degrees(th) % 360 - 270) < 16: continue
        if z > 1.6 and abs(math.degrees(th) % 360 - 270) < 45: continue                         # 호심경 자리
        stud(B("Body", bone), torso_pt(z, th, 0.004))
for z in [1.08 + 0.02 * k for k in range(40)]:                                                    # 앞 여밈 테(크림)
    bone = "hips" if z < 1.3 else "spine" if z < 1.62 else "chest"
    if z > 1.86: break
    B("Body", bone).box(0.0, front_y(0.0, z, 0.002), z, 0.035, 0.012, 0.022, "Yi_Trim")
b = B("Body", "chest")
b.cyl((0, front_y(0, 1.665, -0.004), 1.665), (0, front_y(0, 1.665, 0.008), 1.665), 0.075, "Yi_Brass", seg=32)    # 호심경
b.torus((0, front_y(0, 1.665, 0.009), 1.665), 0.07, 0.007, "Yi_Brass", axis=(0, 1, 0), seg=32, sides=6)
b.torus((0, front_y(0, 1.665, 0.009), 1.665), 0.04, 0.005, "Yi_Brass", axis=(0, 1, 0), seg=24, sides=6)
b.sphere((0, front_y(0, 1.665, 0.012), 1.665), (0.018, 0.008, 0.018), "Yi_Brass", seg=12, rings=6)
for k in range(8): a = k * math.pi / 4; stud(b, (0.056 * math.cos(a), front_y(0, 1.665, 0.012), 1.665 + 0.056 * math.sin(a)), 0.006)
b.torus((0, 0.005, 1.875), 0.078, 0.02, "Yi_Trim", seg=28, sides=8)                              # 깃
for s in (-1, 1): b.box(s * 0.035, front_y(s * 0.035, 1.84, 0.0), 1.84, 0.05, 0.01, 0.08, "Yi_Inner", rot=0.0, tilt=Matrix.Rotation(s * 0.5, 3, "Y"))
B("Body", "spine").tube(ring_path(0, 0.0, 1.275, 0.188, 0.129), 0.022, "Yi_Belt", sides=8)       # 광다회
bb = B("Body", "hips"); kx = 0.07
bb.sphere((kx, front_y(kx, 1.26, 0.03), 1.26), (0.035, 0.025, 0.03), "Yi_Belt", seg=12, rings=8)
for dx in (-0.015, 0.02):
    bb.tube([(kx + dx, front_y(kx, 1.25, 0.03), 1.24), (kx + dx * 1.5, front_y(kx, 1.15, 0.04), 1.12), (kx + dx * 2, front_y(kx, 1.05, 0.05), 0.98)], 0.008, "Yi_Belt", sides=6)
    bb.cyl((kx + dx * 2, front_y(kx, 1.05, 0.05), 0.985), (kx + dx * 2, front_y(kx, 1.05, 0.05), 0.92), 0.014, "Yi_Belt", r1=0.022, seg=10)
# 갑옷 자락 4쪽(허벅지 뼈에) + 앞 틈의 안감
def rxf(z): t = (1.24 - z) / 0.84; return 0.2 + 0.14 * t
def ryf(z): t = (1.24 - z) / 0.84; return 0.135 + 0.13 * t
def panel(b, a0, a1, ztop, zbot, thick=0.016, NA=10, NZ=14, inner_mat=None):
    bm = b.bm; outer, inner = [], []
    for j in range(NZ + 1):
        z = ztop + (zbot - ztop) * j / NZ; ro, ri = [], []
        for i in range(NA + 1):
            a = math.radians(a0 + (a1 - a0) * i / NA); rx, ry = rxf(z), ryf(z)
            ro.append(bm.verts.new((rx * math.cos(a), ry * math.sin(a), z))); ri.append(bm.verts.new(((rx - thick) * math.cos(a), (ry - thick) * math.sin(a), z)))
        outer.append(ro); inner.append(ri)
    nav, trim, inn = b.M("Yi_Navy"), b.M("Yi_Trim"), b.M(inner_mat or "Yi_NavyDeep")
    for j in range(NZ):
        for i in range(NA):
            m_ = trim if (j >= NZ - 1 or i == 0 or i == NA - 1) else nav
            f = bm.faces.new((outer[j][i], outer[j][i + 1], outer[j + 1][i + 1], outer[j + 1][i])); f.material_index = m_; f.smooth = True
            f = bm.faces.new((inner[j + 1][i], inner[j + 1][i + 1], inner[j][i + 1], inner[j][i])); f.material_index = inn; f.smooth = True
    for j in range(NZ):
        for col in (0, NA): bm.faces.new((outer[j][col], outer[j + 1][col], inner[j + 1][col], inner[j][col])).material_index = trim
    for i in range(NA):
        bm.faces.new((outer[0][i], inner[0][i], inner[0][i + 1], outer[0][i + 1])).material_index = nav
        bm.faces.new((outer[NZ][i], outer[NZ][i + 1], inner[NZ][i + 1], inner[NZ][i])).material_index = trim
    for j in range(1, NZ - 1, 2):                                                               # 징
        z = ztop + (zbot - ztop) * (j + 0.5) / NZ
        for i in range(1, NA - 1, 2):
            a = math.radians(a0 + (a1 - a0) * (i + 0.5 + 0.5 * (j // 2 % 2)) / NA); stud(b, (rxf(z) * math.cos(a) * 1.01, ryf(z) * math.sin(a) * 1.01, z), 0.01)
for (a0, a1, bone) in ((276, 357, "thigh.L"), (3, 88, "thigh.L"), (92, 177, "thigh.R"), (183, 264, "thigh.R")):
    panel(B("Body", bone), a0, a1, 1.245, 0.40)
panel(B("Body", "hips"), 262, 278, 1.2, 0.42, thick=0.01, NA=4, NZ=10, inner_mat="Yi_Inner")       # 앞 틈 안감(철릭)
for m_ in [f for f in []]: pass
# 견갑
for s, sd in ((1, "L"), (-1, "R")):
    b = B("Body", f"upper_arm.{sd}"); c = L((0.255, 0.0, 1.775), s); rot = Matrix.Rotation(-s * 0.45, 3, "Y")
    dome(b, c, (0.115, 0.13, 0.075), "Yi_Navy", rot=rot)
    pts = [c + rot @ Vector((0.115 * math.cos(t), 0.13 * math.sin(t), 0.0)) for t in [2 * math.pi * i / 32 for i in range(33)]]
    b.tube([tuple(p) for p in pts], 0.012, "Yi_Trim", sides=6)
    for k in range(10):
        t = 2 * math.pi * k / 10; stud(b, c + rot @ Vector((0.08 * math.cos(t), 0.09 * math.sin(t), 0.05)), 0.009)
    stud(b, c + rot @ Vector((0, 0, 0.078)), 0.014)
    fl = c + Vector((s * 0.09, 0, -0.1)); b.box(fl.x, fl.y, fl.z, 0.03, 0.22, 0.16, "Yi_Navy", tilt=Matrix.Rotation(-s * 0.35, 3, "Y"))   # 어깨 아래 드림
    b.box(fl.x + s * 0.004, fl.y, fl.z - 0.085, 0.034, 0.224, 0.02, "Yi_Trim", tilt=Matrix.Rotation(-s * 0.35, 3, "Y"))
    for zz in (-0.04, 0.02):
        for yy in (-0.07, 0.0, 0.07): stud(b, (fl.x + s * 0.02, fl.y + yy, fl.z + zz), 0.008)
    # 팔: 소매(남색) · 팔꿈치 · 토시(가죽 + 놋쇠 띠) · 손
    ua = B("Body", f"upper_arm.{sd}"); ua.tube([tuple(L(SH, s) + Vector((0, 0, -0.03))), tuple(L(EL, s))], 0.062, "Yi_Navy", sides=14, taper=0.08)
    for t in (0.35, 0.7): stud(ua, L(SH, s).lerp(L(EL, s), t) + Vector((s * 0.06, 0, 0)), 0.009)
    fa = B("Body", f"forearm.{sd}"); fa.sphere(tuple(L(EL, s)), (0.06, 0.06, 0.06), "Yi_Navy", seg=14, rings=9)
    fa.tube([tuple(L(EL, s)), tuple(L(WR, s))], 0.056, "Yi_NavyDeep", sides=14, taper=0.18)
    for t in (0.2, 0.55, 0.9): p = L(EL, s).lerp(L(WR, s), t); fa.torus(tuple(p), 0.054 - 0.008 * t, 0.006, "Yi_Brass", axis=tuple((L(WR, s) - L(EL, s)).normalized()), seg=18, sides=5)
    fa.torus(tuple(L(WR, s)), 0.045, 0.012, "Yi_Trim", axis=tuple((L(WR, s) - L(EL, s)).normalized()), seg=18, sides=6)
    h = B("Body", f"hand.{sd}")
    if sd == "L":
        h.sphere((0.345, -0.035, 1.065), (0.034, 0.046, 0.06), "Yi_Skin", seg=16, rings=10); h.sphere((0.34, -0.065, 1.03), (0.012, 0.012, 0.03), "Yi_Skin", seg=8, rings=6)
    else:
        h.sphere((-0.345, -0.055, 1.07), (0.042, 0.05, 0.055), "Yi_Skin", seg=16, rings=10)
# 다리: 바지(안감색) · 목화(검은 가죽 장화)
for s, sd in ((1, "L"), (-1, "R")):
    B("Body", f"thigh.{sd}").tube([tuple(L(HIP, s)), tuple(L(KN, s))], 0.085, "Yi_Inner", sides=14, taper=0.22)
    sh = B("Body", f"shin.{sd}"); sh.sphere(tuple(L(KN, s)), (0.066, 0.066, 0.066), "Yi_Inner", seg=12, rings=8)
    sh.tube([tuple(L(KN, s)), tuple(L((0.118, -0.002, 0.5), s))], 0.064, "Yi_Inner", sides=14, taper=0.05)
    sh.tube([tuple(L((0.118, -0.002, 0.52), s)), tuple(L(AN, s))], 0.068, "Yi_Boot", sides=16, taper=0.18)
    sh.torus(tuple(L((0.118, -0.002, 0.515), s)), 0.07, 0.012, "Yi_Boot", seg=18, sides=6)
    ft = B("Body", f"foot.{sd}"); ft.sphere(tuple(L((0.12, -0.055, 0.045), s)), (0.058, 0.125, 0.048), "Yi_Boot", seg=18, rings=10)
    ft.box(L((0.12, -0.04, 0.008), s).x, -0.04, 0.008, 0.11, 0.25, 0.016, "Yi_Leather")

# ══ 머리 · 얼굴 ═══════════════════════════════════════
h = B("Body", "head"); HC = (0, -0.005, 2.085)
h.sphere(HC, (0.1, 0.115, 0.13), "Yi_Skin", seg=28, rings=18)
h.sphere((0, -0.035, 2.0), (0.08, 0.085, 0.07), "Yi_Skin", seg=22, rings=14)
h.sphere((0, -0.122, 2.065), (0.018, 0.03, 0.035), "Yi_Skin", seg=12, rings=8); h.sphere((0, -0.135, 2.045), (0.021, 0.02, 0.018), "Yi_Skin", seg=12, rings=8)
for s in (-1, 1):
    ex = s * 0.04; h.sphere((ex, -0.103, 2.102), (0.022, 0.009, 0.0105), "Yi_EyeWhite", seg=14, rings=8)
    h.sphere((ex, -0.109, 2.102), (0.0105, 0.006, 0.0105), "Yi_Iris", seg=12, rings=8)
    h.box(ex, -0.108, 2.112, 0.048, 0.008, 0.006, "Yi_Hair", rot=0.0, tilt=Matrix.Rotation(s * 0.12, 3, "Y"))           # 윗눈꺼풀 선
    h.tube([(s * 0.016, -0.114, 2.124), (s * 0.04, -0.113, 2.133), (s * 0.072, -0.1, 2.138)], 0.0085, "Yi_Hair", sides=6)   # 짙은 눈썹(미간 쪽이 낮음 — 엄격)
    h.sphere((s * 0.1, 0.0, 2.08), (0.018, 0.028, 0.04), "Yi_Skin", seg=10, rings=8)                                  # 귀
    h.tube([(s * 0.006, -0.135, 2.032), (s * 0.032, -0.127, 2.025), (s * 0.056, -0.11, 2.0)], 0.009, "Yi_Hair", sides=6, taper=0.6)   # 콧수염
    h.box(s * 0.094, -0.03, 2.1, 0.012, 0.05, 0.09, "Yi_Hair")                                                       # 구레나룻
h.box(0, -0.113, 2.012, 0.042, 0.006, 0.005, "Yi_Lip")
h.tube([(0, -0.1, 1.975), (0, -0.108, 1.93), (0, -0.098, 1.87), (0, -0.085, 1.83)], 0.024, "Yi_Hair", sides=10, taper=0.75)   # 턱수염
h.sphere((0, -0.085, 1.96), (0.05, 0.04, 0.03), "Yi_Hair", seg=14, rings=8)
h.sphere((0, 0.03, 2.13), (0.104, 0.11, 0.11), "Yi_Hair", seg=24, rings=14)                                          # 머리(투구 아래)
h.torus((0, 0.0, 2.158), 0.108, 0.01, "Yi_Hair", seg=28, sides=6)                                                    # 망건
h.sphere((0, 0.02, 2.262), (0.035, 0.035, 0.045), "Yi_Hair", seg=14, rings=8)                                        # 상투
B("Body", "neck").cyl((0, 0.0, 1.85), (0, -0.005, 1.97), 0.05, "Yi_Skin", seg=16)

# ══ 투구(따로) ═══════════════════════════════════════
t = B("Helmet", "head"); TC = (0, 0.005, 2.135)
dome(t, TC, (0.128, 0.138, 0.14), "Yi_Lacquer", seg=32, rings=10)
for a in (45, 135, 225, 315, 90, 270):
    pts = []
    for j in range(11):
        ph = (math.pi / 2) * j / 10 * 0.92; pts.append((0.131 * math.cos(ph) * math.cos(math.radians(a)), TC[1] + 0.141 * math.cos(ph) * math.sin(math.radians(a)), TC[2] + 0.143 * math.sin(ph)))
    t.tube(pts, 0.007, "Yi_Brass", sides=6)
t.tube(ring_path(0, TC[1], TC[2] + 0.004, 0.132, 0.142), 0.012, "Yi_Brass", sides=8)
for k in range(9):                                                                                         # 차양
    a = math.radians(225 + 90 * k / 8); r_ = 0.155
    t.box(r_ * math.cos(a) * 1.0, TC[1] + r_ * 1.06 * math.sin(a), TC[2] - 0.004, 0.045, 0.05, 0.008, "Yi_Lacquer", rot=a - math.pi / 2, tilt=Matrix.Rotation(-0.25, 3, "X"))
t.tube([(0.175 * math.cos(math.radians(a)), TC[1] + 0.183 * math.sin(math.radians(a)), TC[2] - 0.016) for a in range(225, 316, 6)], 0.005, "Yi_Brass", sides=5)
t.cyl((0, TC[1], TC[2] + 0.13), (0, TC[1], TC[2] + 0.185), 0.024, "Yi_Brass", r1=0.016, seg=14)                       # 정자
t.torus((0, TC[1], TC[2] + 0.19), 0.03, 0.008, "Yi_Brass", seg=18, sides=6)
t.cyl((0, TC[1], TC[2] + 0.19), (0, TC[1], TC[2] + 0.3), 0.008, "Yi_Brass", r1=0.002, seg=8)                          # 삼지창
for s in (-1, 1): t.tube([(0, TC[1], TC[2] + 0.22), (s * 0.03, TC[1], TC[2] + 0.235), (s * 0.034, TC[1], TC[2] + 0.27)], 0.004, "Yi_Brass", sides=5)
for k in range(28):                                                                                        # 붉은 상모(빽빽한 털 다발이 사방으로 늘어짐)
    a = 2 * math.pi * k / 28 + 0.13 * (k % 3); d = Vector((math.cos(a), math.sin(a), 0)); st = Vector((0, TC[1], TC[2] + 0.2)); ln = 0.12 + 0.035 * (k % 4)
    up_ = 0.06 + 0.02 * (k % 2)
    t.tube([tuple(st), tuple(st + d * 0.035 + Vector((0, 0, up_))), tuple(st + d * ln * 0.6 + Vector((0, 0, up_ * 0.5))), tuple(st + d * ln + Vector((0, 0, -0.1)))], 0.015, "Yi_Plume", sides=6, taper=0.75)
t.sphere((0, TC[1], TC[2] + 0.235), (0.045, 0.045, 0.04), "Yi_Plume", seg=14, rings=8)
for k in range(15):                                                                                        # 드림(옆·뒤 목 가리개 — 얼굴은 가리지 않음, 징 박음)
    a_deg = -12 + 204 * k / 14; a = math.radians(a_deg); r_ = 0.152
    cx, cy = r_ * math.cos(a), TC[1] + r_ * 1.05 * math.sin(a)
    tilt = Matrix.Rotation(0.32, 3, "X")
    t.box(cx, cy, 2.045, 0.07, 0.012, 0.17, "Yi_Navy", rot=a - math.pi / 2, tilt=tilt)
    t.box(cx * 1.16, TC[1] + (cy - TC[1]) * 1.16, 1.965, 0.072, 0.014, 0.02, "Yi_Trim", rot=a - math.pi / 2, tilt=tilt)
    if k % 2 == 0:
        for zz, sc_r in ((2.09, 1.03), (2.02, 1.12)): stud(t, Vector((cx * sc_r, TC[1] + (cy - TC[1]) * sc_r, zz)) + Vector((cx, cy - TC[1], 0)).normalized() * 0.012, 0.007)

# ══ 장검(오른손, 파란 칼집 · 파란 손잡이 · 파란 술) ════════
G = Vector((-0.345, -0.055, 1.07)); D = Vector((0.03, -0.72, -0.66)).normalized()
DOWN = Vector((0, 0, -1)); E = (DOWN - D * DOWN.dot(D)).normalized(); N = D.cross(E)
w = B("Sword", "hand.R"); POM, GUARD = G - D * 0.27, G + D * 0.15; BLADE = 1.45
w.cyl(tuple(POM), tuple(GUARD - D * 0.02), 0.019, "Yi_WeaponBlue", seg=12)                                  # 손잡이(파란 끈)
for k in range(7):
    p = POM + D * (0.04 + 0.055 * k)
    w.torus(tuple(p), 0.02, 0.004, "Yi_WeaponBlueDark", axis=tuple(D), seg=14, sides=4)
    for sg in (-1, 1): w.sphere(tuple(p + D * 0.027 + N * sg * 0.017), (0.008, 0.004, 0.014), "Yi_Cord", seg=8, rings=4, rot=Matrix((E, N, D)).transposed() if False else None)
w.cyl(tuple(POM - D * 0.025), tuple(POM + D * 0.005), 0.023, "Yi_Brass", seg=14)                              # 병두
w.cyl(tuple(GUARD - D * 0.012), tuple(GUARD + D * 0.004), 0.052, "Yi_Brass", seg=24)                          # 코등이
w.cyl(tuple(GUARD), tuple(GUARD + D * 0.04), 0.02, "Yi_Brass", seg=10)                                       # 칼집 입 쇠
tas = POM - D * 0.03; w.tube([tuple(tas), tuple(tas + Vector((0, 0.01, -0.06))), tuple(tas + Vector((0, 0.02, -0.12)))], 0.004, "Yi_WeaponBlue", sides=5)
w.cyl(tuple(tas + Vector((0, 0.02, -0.12))), tuple(tas + Vector((0, 0.025, -0.2))), 0.008, "Yi_WeaponBlue", r1=0.02, seg=10)   # 파란 술
bm = w.bm; mi = w.M("Yi_Steel"); NS = 24; rings = []
for i in range(NS + 1):
    u = i / NS; c = GUARD + D * (0.04 + BLADE * u) - E * 0.07 * u * u; wd = 0.048 * (1 - 0.25 * u) if u < 0.93 else 0.048 * 0.75 * (1 - (u - 0.93) / 0.07) + 0.002
    th = 0.008 * (1 - 0.4 * u); sec = [(-wd * 0.5, th), (-wd * 0.5, -th), (wd * 0.1, -th * 0.7), (wd * 0.5, 0.0), (wd * 0.1, th * 0.7)]
    rings.append([bm.verts.new(c + E * a + N * b_) for a, b_ in sec])
for i in range(NS):
    for k in range(5): f = bm.faces.new((rings[i][k], rings[i][(k + 1) % 5], rings[i + 1][(k + 1) % 5], rings[i + 1][k])); f.material_index = mi
bm.faces.new(list(reversed(rings[0]))).material_index = mi; bm.faces.new(rings[-1]).material_index = mi
w.tube([tuple(GUARD + D * (0.06 + BLADE * u) - E * (0.07 * u * u + 0.018) + N * 0.0085) for u in [k / 12 * 0.85 for k in range(13)]], 0.0025, "Yi_WeaponBlueDark", sides=4)   # 혈조 선

# ══ 칼집(등, 파랑) + 멜빵 ══════════════════════════════
sc = B("Scabbard", "chest"); UP, LO = Vector((-0.2, 0.17, 1.93)), Vector((0.27, 0.21, 0.6))
SD = (LO - UP).normalized(); bend = Vector((0, 0.04, 0))
spts = [UP.lerp(LO, k / 16) + bend * math.sin(math.pi * k / 16) for k in range(17)]
sc.tube([tuple(p) for p in spts], 0.032, "Yi_WeaponBlue", sides=12, taper=0.25)
for k, rr in ((0, 0.036), (3, 0.034), (6, 0.033)): sc.torus(tuple(spts[k]), rr, 0.008, "Yi_Brass", axis=tuple(SD), seg=18, sides=5)
for k in (3, 6): sc.torus(tuple(spts[k] + Vector((0, -0.035, 0))), 0.016, 0.004, "Yi_Brass", axis=(1, 0, 0), seg=12, sides=4)
sc.cyl(tuple(spts[-2]), tuple(spts[-1] + SD * 0.04), 0.027, "Yi_Brass", r1=0.012, seg=12)
sc.tube([tuple(spts[3] + Vector((0, 0.035, 0))), tuple(spts[5] + Vector((0.03, 0.05, 0))), tuple(spts[6] + Vector((0, 0.035, 0)))], 0.005, "Yi_WeaponBlueDark", sides=5)   # 칼집 끈
strap = []
for (x, z) in ((-0.2, 1.84), (-0.17, 1.76), (-0.12, 1.66), (-0.05, 1.55), (0.04, 1.45), (0.12, 1.36), (0.17, 1.3)):
    strap.append((x, front_y(x, z, 0.016), z))
strap = [(-0.2, 0.12, 1.88), (-0.215, 0.0, 1.875)] + strap + [(0.2, 0.0, 1.27), (0.24, 0.15, 1.27)]
sc.tube(strap, 0.014, "Yi_Leather", sides=6)
for p in strap[3:8:2]: stud(sc, Vector(p) + Vector((0, -0.012, 0)), 0.009)

# ══ 시복(오른쪽 허리) + 화살 · 궁대(왼쪽 허리) + 각궁 ═══════
q = B("Quiver", "hips"); QT, QB = Vector((-0.255, -0.02, 1.2)), Vector((-0.3, 0.05, 0.8))
QD = (QB - QT).normalized(); QM = (QT + QB) / 2; ang = math.atan2(QD.y, -QD.z)
tiltq = Matrix.Rotation(ang, 3, "X") @ Matrix.Rotation(-0.12, 3, "Y")
q.box(QM.x, QM.y, QM.z, 0.075, 0.13, 0.42, "Yi_NavyDeep", tilt=tiltq)
for frac in (-0.4, 0.0, 0.38):
    p = QM - QD * frac * 0.42; q.box(p.x - 0.004, p.y, p.z, 0.083, 0.137, 0.03, "Yi_Brass", tilt=tiltq)
q.box(QM.x - 0.04, QM.y, QM.z + 0.02, 0.006, 0.09, 0.2, "Yi_Brass", tilt=tiltq)
for k in range(3): stud(q, QM + Vector((-0.045, -0.035 + 0.035 * k, 0.12)), 0.011)
for k in range(7):
    base = QT + Vector((0.01 * (k % 3 - 1), -0.04 + 0.014 * k, 0.0)); top_ = base + Vector((-0.02 + 0.006 * k, -0.02 + 0.008 * k, 0.4))
    q.cyl(tuple(base), tuple(top_), 0.0055, "Yi_Shaft", seg=6)
    for v in range(3):
        a = 2 * math.pi * v / 3 + 0.3 * k; o = Vector((math.cos(a), math.sin(a), 0)) * 0.016
        q.box((top_.x + o.x) - 0.0, top_.y + o.y, top_.z - 0.06, 0.003 + abs(o.x) * 0.9, 0.003 + abs(o.y) * 0.9, 0.1, "Yi_Fletch")
    q.cyl(tuple(top_), tuple(top_ + Vector((0, 0, 0.015))), 0.007, "Yi_Brass", seg=6)
q.tube([(-0.2, -0.02, 1.27), (-0.26, -0.03, 1.25), (-0.27, -0.03, 1.2)], 0.008, "Yi_Leather", sides=5)
def gakgung(b, grip, A, S, scale=1.0, mat_grip="Yi_WeaponBlue"):
    """각궁: 줌통(grip) 기준, A = 활 길이 방향, S = 시위 쪽. 양냥고자(끝)가 바깥으로 젖혀짐."""
    prof = [(0.0, 0.0), (0.12, 0.012), (0.26, 0.04), (0.4, 0.085), (0.52, 0.12), (0.6, 0.132), (0.66, 0.12), (0.71, 0.08)]
    for sgn in (-1, 1):
        pts = [grip + A * (sgn * u * scale) + S * (s_ * scale) for u, s_ in prof]
        b.tube([tuple(p) for p in pts], 0.016 * scale, "Yi_BowWood", sides=8, taper=0.45)
        b.tube([tuple(p + S * 0.006 * scale) for p in pts[1:6]], 0.012 * scale, "Yi_Horn", sides=6, taper=0.3)
        for u in (0.22, 0.45): pp = grip + A * (sgn * u * scale) + S * (dict(prof).get(u, 0.05) * scale); b.torus(tuple(pp), 0.017 * scale, 0.004 * scale, "Yi_Bark", axis=tuple(A), seg=12, sides=4)
        b.sphere(tuple(pts[-1]), (0.012 * scale, 0.012 * scale, 0.012 * scale), "Yi_BowTip", seg=8, rings=6)
    b.cyl(tuple(grip - A * 0.07 * scale), tuple(grip + A * 0.07 * scale), 0.021 * scale, mat_grip, seg=10)
    tips = [grip + A * (sgn * 0.71 * scale) + S * (0.08 * scale) for sgn in (-1, 1)]
    b.cyl(tuple(tips[0]), tuple(tips[1]), 0.0025 * scale, "Yi_Cord", seg=5)
cs = B("BowCase", "hips"); CT, CB = Vector((0.25, -0.01, 1.22)), Vector((0.31, 0.07, 0.78)); CD = (CB - CT).normalized(); CM = (CT + CB) / 2
tiltc = Matrix.Rotation(math.atan2(CD.y, -CD.z), 3, "X") @ Matrix.Rotation(0.12, 3, "Y")
cs.box(CM.x, CM.y, CM.z, 0.05, 0.26, 0.44, "Yi_NavyDeep", tilt=tiltc); cs.box(CM.x + 0.028, CM.y, CM.z, 0.006, 0.2, 0.32, "Yi_Brass", tilt=tiltc)
for k in range(4): stud(cs, CM + Vector((0.032, -0.08 + 0.055 * k, 0.1)), 0.01)
cs.tube([(0.2, -0.02, 1.27), (0.25, -0.03, 1.25), (0.26, -0.02, 1.2)], 0.008, "Yi_Leather", sides=5)
gakgung(cs, CM + Vector((0.0, -0.02, 0.05)), (-CD), Vector((0, -1, 0)), scale=0.95)
GG = B("Gakgung", "hand.L"); gakgung(GG, Vector((0.345, -0.035, 1.06)), Vector((0, -1, 0)), Vector((0, 0, 1)), scale=1.0)   # 손에 든 각궁(쉬는 자세에선 앞뒤로 누움 → 팔을 들면 세워짐)

# ══ 물체로 묶고 뼈에 결합 ════════════════════════════════
objs = {}
for (oname, bone), bld in PARTS.items():
    o = bld.done(f"{oname}_{bone}"); vg = o.vertex_groups.new(name=bone); vg.add(list(range(len(o.data.vertices))), 1.0, "REPLACE"); objs.setdefault(oname, []).append(o)
FINAL = []
for oname, lst in objs.items():
    o = join(lst, "YiSunsin_" + oname) if len(lst) > 1 else lst[0]; o.name = "YiSunsin_" + oname; bind(o, arm); FINAL.append(o)
byname = {o.name: o for o in FINAL}

# ══ 애니메이션 ═══════════════════════════════════════
def R(bone, *pairs):
    W = Matrix.Identity(3)
    for ax, a in pairs: W = Matrix.Rotation(a, 3, ax) @ W
    Mb = arm.data.bones[bone].matrix_local.to_3x3(); return (Mb.inverted() @ W @ Mb).to_euler()
def anim(name, length, build):
    act = new_action(arm, name, length); build(); finish_action(arm, act); act.frame_start, act.frame_end = 1, length; return act
ALLB = [bb_[0] for bb_ in BONES]
def pose(f, **kw):
    for bn in ALLB:
        v = kw.get(bn.replace(".", "_"))
        if v is None: key(arm, bn, f)
        elif isinstance(v, tuple) and len(v) == 2 and isinstance(v[1], Vector): key(arm, bn, f, rot=R(bn, *v[0]), loc=v[1])
        else: key(arm, bn, f, rot=R(bn, *v))
def idle():
    for f, b_ in ((1, 0), (31, 1), (61, 0)):
        pose(f, chest=[(X, 0.03 * b_)], head=[(X, -0.02 * b_)], upper_arm_L=[(Y, -0.04 * b_)], upper_arm_R=[(Y, 0.03 * b_)], spine=[(Z, 0.02 * b_)])
def walk(sp):
    def bld():
        n = 31 if sp < 1.3 else 21
        for f in range(1, n + 1, 5 if n == 31 else 4):
            ph = (f - 1) / (n - 1) * 2 * math.pi; sw = math.sin(ph); a = 0.42 * sp
            pose(f, thigh_L=[(X, -a * sw)], thigh_R=[(X, a * sw)], shin_L=[(X, 0.5 * sp * max(0, sw))], shin_R=[(X, 0.5 * sp * max(0, -sw))],
                 upper_arm_L=[(X, 0.3 * sp * sw)], upper_arm_R=[(X, -0.12 * sp * sw)], hips=[(Z, 0.08 * sw)], chest=[(Z, -0.1 * sw), (X, 0.05 * sp)])
        pose(n, thigh_L=[(X, 0)], thigh_R=[(X, 0)])
    return bld
def windup():
    for f, v in ((1, 0), (8, 1), (20, 1)):
        pose(f, upper_arm_R=[(X, -2.0 * v), (Y, 0.5 * v)], forearm_R=[(X, -0.9 * v)], chest=[(Z, -0.35 * v)], upper_arm_L=[(X, -0.4 * v)], thigh_R=[(X, 0.25 * v)], thigh_L=[(X, -0.15 * v)])
def attack1():   # 대각 베기(오른 어깨 위 → 왼쪽 아래), 타격 11
    for f, ax, ay, cz, fa in ((1, 0, 0, 0, 0), (6, -2.7, 0.45, -0.45, -0.6), (11, -0.85, -0.35, 0.5, 0.0), (16, -0.6, -0.45, 0.55, 0.0), (24, 0, 0, 0, 0)):
        pose(f, upper_arm_R=[(X, ax), (Y, ay)], forearm_R=[(X, fa)], chest=[(Z, cz)], spine=[(Z, cz * 0.4)], upper_arm_L=[(X, -0.3 * (ax != 0))], thigh_L=[(X, -0.3 * (f in (11, 16)))])
def attack2():   # 가로 베기, 타격 11
    for f, ay, cz in ((1, 0, 0), (6, 1.0, -0.65), (11, -0.7, 0.65), (16, -0.85, 0.7), (24, 0, 0)):
        ax = -1.45 if f not in (1, 24) else 0
        pose(f, upper_arm_R=[(X, ax), (Y, ay)], chest=[(Z, cz)], spine=[(Z, cz * 0.4)], hips=[(Z, cz * 0.2)], upper_arm_L=[(Y, -0.4 * (ax != 0))])
def attack3():   # 두 손 내려찍기, 타격 14
    for f, ax, lean, kn in ((1, 0, 0, 0), (10, -3.0, -0.18, 0), (14, -0.75, 0.38, 1), (20, -0.7, 0.35, 1), (30, 0, 0, 0)):
        pose(f, upper_arm_R=[(X, ax)], upper_arm_L=[(X, ax), (Y, 0.35 * (ax != 0))], forearm_L=[(X, -0.3 * (ax != 0))], chest=[(X, lean)], spine=[(X, lean * 0.4)],
             thigh_L=[(X, -0.45 * kn)], shin_L=[(X, 0.5 * kn)], thigh_R=[(X, 0.3 * kn)], root=([(X, 0)], Vector((0, 0, -0.06 * kn))) if False else [(X, 0)])
def guard():
    for f, v in ((1, 0), (6, 1), (12, 0.95)):
        pose(f, upper_arm_R=[(X, -1.25 * v), (Y, -0.35 * v)], forearm_R=[(X, -0.7 * v)], upper_arm_L=[(X, -1.1 * v), (Y, 0.45 * v)], forearm_L=[(X, -0.6 * v)], chest=[(X, 0.1 * v)], thigh_L=[(X, -0.2 * v)], thigh_R=[(X, 0.2 * v)])
def dodge():
    for f, v in ((1, 0), (5, 1), (10, 0.6), (14, 0)):
        pose(f, hips=[(Y, 0.25 * v)], chest=[(X, -0.2 * v)], thigh_L=[(X, -0.5 * v)], thigh_R=[(X, 0.45 * v)], shin_R=[(X, 0.5 * v)], upper_arm_L=[(Y, -0.6 * v)])
def hit():
    for f, v in ((1, 0), (4, 1), (10, 0.5), (18, 0)):
        pose(f, chest=[(X, -0.3 * v)], head=[(X, -0.3 * v)], upper_arm_L=[(Y, -0.5 * v)], upper_arm_R=[(Y, 0.4 * v)], spine=[(X, -0.1 * v)])
def death():   # 무릎 꿇었다가 앞으로
    for f, k1, k2 in ((1, 0, 0), (12, 1, 0), (24, 1, 0.5), (40, 1, 1)):
        pose(f, thigh_L=[(X, -1.2 * k1)], thigh_R=[(X, -0.3 * k1)], shin_L=[(X, 1.6 * k1)], shin_R=[(X, 1.5 * k1)], chest=[(X, 0.5 * k2)], head=[(X, 0.4 * k2)],
             upper_arm_R=[(X, -0.4 * k1)], upper_arm_L=[(Y, -0.3 * k1)], spine=[(X, 0.35 * k2)])
def shoot():     # 각궁: 왼팔 앞으로(활이 세워짐) · 오른손 당김 · 놓기 20
    for f, v, dr in ((1, 0, 0), (8, 1, 0.3), (18, 1, 1), (20, 1, -0.3), (24, 1, -0.2), (30, 0, 0)):
        pose(f, upper_arm_L=[(X, -1.55 * v), (Y, -0.1 * v)], upper_arm_R=[(X, -1.45 * v), (Y, (-0.35 - 0.25 * dr) * v)], forearm_R=[(X, -1.2 * max(0, dr) * v)], chest=[(Z, -0.75 * v)], head=[(Z, 0.6 * v)], spine=[(Z, -0.2 * v)])
A = {}
A["Idle"] = anim("Idle", 61, idle); A["Walk"] = anim("Walk", 31, walk(1.0)); A["Run"] = anim("Run", 21, walk(1.6)); A["Windup"] = anim("Windup", 20, windup)
A["Attack1"] = anim("Attack1", 24, attack1); A["Attack2"] = anim("Attack2", 24, attack2); A["Attack3"] = anim("Attack3", 30, attack3); A["Guard"] = anim("Guard", 12, guard)
A["Dodge"] = anim("Dodge", 14, dodge); A["Hit"] = anim("Hit", 18, hit); A["Death"] = anim("Death", 40, death); A["Shoot"] = anim("Shoot", 30, shoot)

glb, fbx = export_all("YiSunsin", OUT, [arm] + FINAL)
os.makedirs(UNITY, exist_ok=True); shutil.copy(fbx, os.path.join(UNITY, "YiSunsin.fbx"))
print("EXPORTED", fbx, "verts", sum(len(o.data.vertices) for o in FINAL), [o.name for o in FINAL])

# ══ 미리보기: 3면도 · 상세 · 동작 ══════════════════════════
if "--preview" in sys.argv:
    sc_ = bpy.context.scene; sc_.render.engine = "CYCLES"; sc_.cycles.samples = 40; sc_.cycles.device = "CPU"; sc_.cycles.use_denoising = True; sc_.view_settings.view_transform = "Standard"
    wld = bpy.data.worlds.new("W"); wld.use_nodes = True; wld.node_tree.nodes["Background"].inputs[0].default_value = (0.16, 0.17, 0.2, 1); wld.node_tree.nodes["Background"].inputs[1].default_value = 0.9; sc_.world = wld
    for loc, e, sz in (((-2.2, -3.0, 3.4), 420, 2.5), ((2.8, -1.2, 2.2), 160, 2.0), ((0.5, 3.2, 3.0), 260, 2.0)):
        Lt = bpy.data.objects.new("L", bpy.data.lights.new("L", "AREA")); Lt.data.energy = e; Lt.data.size = sz; Lt.location = loc; sc_.collection.objects.link(Lt)
        Lt.rotation_euler = (Vector((0, 0, 1.2)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    flo = bpy.data.objects.new("Floor", bpy.data.meshes.new("Floor")); bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=6); bm.to_mesh(flo.data); flo.data.materials.append(M_("FloorM", (0.12, 0.12, 0.13), 0.9)); sc_.collection.objects.link(flo)
    byname["YiSunsin_Gakgung"].hide_render = True
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc_.collection.objects.link(cam); sc_.camera = cam
    def shot(n, loc, tgt, lens=50, w_=640, h_=960, act=None, fr=1):
        if act is not None: arm.animation_data_create(); arm.animation_data.action = act; sc_.frame_set(fr)
        else:
            if arm.animation_data: arm.animation_data.action = None
            for pb in arm.pose.bones: pb.rotation_euler = (0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
        sc_.render.resolution_x, sc_.render.resolution_y = w_, h_; cam.location = loc; cam.data.lens = lens
        cam.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc_.render.filepath = os.path.join(PRE, "_yi", n); bpy.ops.render.render(write_still=True)
    os.makedirs(os.path.join(PRE, "_yi"), exist_ok=True); C = (0, 0, 1.12)
    shot("front.png", (0, -7.2, 1.25), C, 55); shot("side.png", (7.2, -0.3, 1.25), C, 55); shot("back.png", (0, 7.2, 1.25), C, 55); shot("tq.png", (4.6, -5.6, 1.7), C, 55)
    shot("face.png", (0.12, -0.95, 2.1), (0, 0, 2.07), 85, 640, 640); shot("chest.png", (0.35, -1.35, 1.6), (0, 0, 1.55), 70, 640, 640)
    shot("waist.png", (0.55, -1.9, 1.05), (0, 0, 0.95), 55, 640, 640); shot("sword.png", (-1.7, -1.35, 1.0), (-0.25, -0.65, 0.6), 50, 640, 640)
    shot("bowcase.png", (1.4, -0.7, 1.15), (0.27, 0.03, 1.02), 70, 640, 640); shot("quiver.png", (-1.4, -0.6, 1.3), (-0.27, 0.0, 1.1), 70, 640, 640)
    shot("helmet.png", (0.6, -0.8, 2.35), (0, 0, 2.2), 70, 640, 640)
    shot("atk1.png", (3.2, -4.2, 1.5), C, 50, 640, 640, A["Attack1"], 11); shot("atk3.png", (3.2, -4.2, 1.5), C, 50, 640, 640, A["Attack3"], 14)
    shot("guard.png", (3.2, -4.2, 1.5), C, 50, 640, 640, A["Guard"], 8)
    byname["YiSunsin_Gakgung"].hide_render = False; shot("shoot.png", (3.6, -3.6, 1.6), C, 50, 640, 640, A["Shoot"], 18)
    from PIL import Image, ImageDraw, ImageFont
    fp = "/usr/share/fonts/truetype/nanum/NanumGothicBold.ttf"; font = ImageFont.truetype(fp, 28) if os.path.exists(fp) else ImageFont.load_default()
    def sheet(name, items, cols, cw, ch):
        rows = (len(items) + cols - 1) // cols; S = Image.new("RGB", (cols * cw, rows * (ch + 44)), (20, 20, 24)); d = ImageDraw.Draw(S)
        for i, (fn, cap) in enumerate(items):
            im = Image.open(os.path.join(PRE, "_yi", fn)).convert("RGB").resize((cw, ch)); x, y = (i % cols) * cw, (i // cols) * (ch + 44); S.paste(im, (x, y + 44)); d.text((x + 12, y + 6), cap, fill=(240, 210, 150), font=font)
        S.save(os.path.join(PRE, name))
    sheet("yi_sunsin_turnaround.png", [("front.png", "앞"), ("side.png", "옆(왼쪽)"), ("back.png", "뒤"), ("tq.png", "3/4")], 4, 480, 720)
    sheet("yi_sunsin_details.png", [("face.png", "얼굴 · 수염 · 망건"), ("helmet.png", "투구 · 상모 · 드림"), ("chest.png", "두정갑 · 호심경 · 견갑"), ("waist.png", "광다회 · 갑옷 자락"),
                                     ("sword.png", "장검(파란 손잡이 · 술)"), ("quiver.png", "시복 · 화살"), ("bowcase.png", "궁대 · 각궁"), ("atk1.png", "Attack1 대각 베기"),
                                     ("atk3.png", "Attack3 내려찍기"), ("guard.png", "Guard"), ("shoot.png", "Shoot 각궁")], 4, 400, 400)
    shutil.rmtree(os.path.join(PRE, "_yi"), ignore_errors=True)

if "--portrait" in sys.argv:   # 대화 초상화(실제 모델 · 외곽선) → Resources/UI/Portraits/yisunsin_normal.png
    sc_ = bpy.context.scene
    for o in list(sc_.objects):
        if o.type in ("CAMERA", "LIGHT") or o.name in ("Floor",): bpy.data.objects.remove(o)
    if arm.animation_data: arm.animation_data.action = None
    for pb in arm.pose.bones: pb.rotation_euler = (0, 0, 0); pb.location = (0, 0, 0)
    byname["YiSunsin_Gakgung"].hide_render = True
    wld = bpy.data.worlds.new("PW"); wld.use_nodes = True; wld.node_tree.nodes["Background"].inputs[1].default_value = 0.6; sc_.world = wld
    tgt = Vector((0, 0, 1.96))
    for loc, e in ((Vector((-1.2, -2.0, 2.6)), 160), (Vector((1.5, -0.6, 2.2)), 60), (Vector((0.3, 1.8, 2.6)), 90)):
        Lt = bpy.data.objects.new("L", bpy.data.lights.new("L", "AREA")); Lt.data.energy = e; Lt.data.size = 1.4; Lt.location = loc; sc_.collection.objects.link(Lt)
        Lt.rotation_euler = (tgt - loc).to_track_quat("-Z", "Y").to_euler()
    cam = bpy.data.objects.new("PC", bpy.data.cameras.new("PC")); sc_.collection.objects.link(cam); sc_.camera = cam; cam.data.lens = 50
    cam.location = tgt + Vector((-0.3, -1.42, 0.08)); cam.rotation_euler = (tgt - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc_.render.engine = "CYCLES"; sc_.cycles.samples = 48; sc_.cycles.device = "CPU"; sc_.cycles.use_denoising = True; sc_.render.film_transparent = True
    sc_.render.resolution_x, sc_.render.resolution_y = 600, 720; sc_.render.image_settings.color_mode = "RGBA"; sc_.view_settings.view_transform = "Standard"
    sc_.render.use_freestyle = True; sc_.render.line_thickness_mode = "ABSOLUTE"; sc_.render.line_thickness = 2.0
    fs = bpy.context.view_layer.freestyle_settings; ls = fs.linesets[0] if len(fs.linesets) else fs.linesets.new("L")
    ls.select_by_visibility = True; ls.select_silhouette = True; ls.select_border = True; ls.select_crease = False
    ls.linestyle = ls.linestyle or bpy.data.linestyles.new("Ink"); ls.linestyle.color = (0.08, 0.06, 0.05); ls.linestyle.thickness = 2.0
    P = os.path.join(ROOT, "unity", "Assets", "Resources", "UI", "Portraits", "yisunsin_normal.png"); sc_.render.filepath = P; bpy.ops.render.render(write_still=True); print("✔ portrait", P)
