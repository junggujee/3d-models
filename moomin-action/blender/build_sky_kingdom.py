"""천상국 — 구름 위에 뜬 섬 + 금빛 아르데코/바로크 성(사용자 참고 그림 docs/refs/sky_kingdom/01~09). 영주 = 천둥번개 오리(사용자 지정).
맵 좌표, 하늘(지형 레이 400m 보다 위):
  섬(OI = (-260, 260, 700)) — 구름 받침 섬 · 풀밭 · 대리석 길 · 열기구 착륙장(Mark_SkyPad) · 넓은 계단 · 성 외관(01: 흰 벽 + 금 테 아르데코 탑 둘 · 둥근 탑 위 오리 기사 석상 둘 · 금빛 기하학 대문 · 파란 깃발)
  실내(ON = (700, 700, 900), 바깥과 안 만나는 닫힌 공간 — 대문 ↔ 메인홀 정문은 문(SeaGate)으로):
    A 메인홀(02·03): 크림 대리석 · 바닥 둥근 상감 메달 · 2층 회랑(금 난간) · 가운데에서 양쪽으로 갈라지는 대계단(붉은 카펫 · 금 난간) · 크리스털 샹들리에 3 · 흉상 받침 · 금 격자 천장 + 하늘빛 천창
    B 복도(05·06·07): 남색 무늬 긴 카펫(금 테두리) · 하늘빛 유리 천장 · 금장식 벽 · 거울 · 커튼 창 · 촛대 · 흰 소파 · 꽃
    C 성 안 광장(04): 격자 대리석 · 금 기둥 줄 · 가운데 분수 · 초록 소파 응접 자리 · 큰 시계 · 끝 나무 문
    D 영주의 거처(08·09): 살구빛 벽 + 금 장식 · 가죽 소파 · 흰 대리석 탁자 · 붉은 융단 · 벽난로 + 둥근 거울 · 크리스털 샹들리에 · 촛대 · 당구대 · 그림 액자
표시: Mark_SkyPad · Mark_SkyArrive · Mark_SkyBalloon · Mark_GateFront · Mark_GateLook · Mark_IslandCenter /
      Mark_InArrive · Mark_InArriveLook · Mark_InExit · Mark_Lord · Mark_LordLook · Mark_HallCenter · Mark_Emperor · Mark_EmperorLook · Mark_EmperorArena · Mark_Light_* · Mark_Fountain · Mark_Fire · Mark_SkyLight_*
실행: <bpy 파이썬> blender/build_sky_kingdom.py [--preview]   → Resources/World/SkyKingdom.fbx"""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(__file__))
from lib import *
import bpy, bmesh
from mathutils import Vector, Matrix
from meshkit import Frame, Builder
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "World"); PRE = os.path.join(ROOT, "previews")
reset_scene(); random.seed(21)
def M_(n, c, rough=0.5, metal=0.0): m = mat(n, c, rough=rough, metal=metal); m.diffuse_color = (*c, 1); return m
MARBLE = M_("Sky_Marble", (0.93, 0.89, 0.8), 0.25); MARBLE2 = M_("Sky_Marble2", (0.8, 0.72, 0.6), 0.25); WHITE = M_("Sky_White", (0.95, 0.94, 0.92), 0.55)
GOLD = M_("Sky_Gold", (0.95, 0.74, 0.32), 0.3, 0.9); GOLDD = M_("Sky_GoldDeep", (0.7, 0.5, 0.2), 0.35, 0.9); BLUE = M_("Sky_Blue", (0.12, 0.25, 0.62), 0.45)
NAVY = M_("Sky_NavyCarpet", (0.12, 0.16, 0.34), 0.9); PALE = M_("Sky_CarpetPattern", (0.62, 0.68, 0.82), 0.9); RED = M_("Sky_RedCarpet", (0.58, 0.07, 0.1), 0.85)
CLOUD = M_("Sky_Cloud", (1.0, 1.0, 1.0), 1.0); GRASS = M_("Sky_Grass", (0.45, 0.72, 0.35), 0.9); STONE = M_("Sky_Statue", (0.86, 0.85, 0.82), 0.7)
WOOD = M_("Sky_Wood", (0.45, 0.27, 0.13), 0.5); PEACH = M_("Sky_Peach", (0.93, 0.7, 0.58), 0.6); LEATH = M_("Sky_Leather", (0.72, 0.42, 0.22), 0.45)
GREENS = M_("Sky_GreenSofa", (0.18, 0.42, 0.28), 0.7); FELT = M_("Sky_Felt", (0.1, 0.4, 0.22), 0.9); MIRROR = M_("Sky_Mirror", (0.82, 0.86, 0.9), 0.04, 1.0)
GLASSB = M_("Sky_WindowBlue", (0.45, 0.62, 0.85), 0.1); CURT = M_("Sky_Curtain", (0.35, 0.45, 0.72), 0.85); FLOWER = M_("Sky_Flower", (0.95, 0.5, 0.35), 0.8); LEAF = M_("Sky_Leaf", (0.3, 0.55, 0.25), 0.8)
CRYS = mat("Sky_CrystalGlow", (0.95, 0.95, 1.0), emit=(1.0, 0.95, 0.85), emit_strength=3.0); CANDLE = mat("Sky_CandleGlow", (1.0, 0.85, 0.55), emit=(1.0, 0.8, 0.45), emit_strength=6.0)
SKYG = mat("Sky_GlassGlow", (0.6, 0.82, 1.0), emit=(0.62, 0.84, 1.0), emit_strength=2.2); WATER = mat("Sky_WaterGlow", (0.55, 0.85, 1.0), emit=(0.5, 0.82, 1.0), emit_strength=1.4)
FIRE = mat("Sky_FireGlow", (1.0, 0.55, 0.2), emit=(1.0, 0.5, 0.15), emit_strength=7.0); BOLT = mat("Sky_BoltGlow", (1.0, 0.9, 0.3), emit=(1.0, 0.88, 0.25), emit_strength=4.0)
DARKC = M_("Sky_Canvas", (0.22, 0.18, 0.14), 0.8); BILL = M_("Sky_Ball", (0.9, 0.2, 0.15), 0.3)
MATS = [MARBLE, MARBLE2, WHITE, GOLD, GOLDD, BLUE, NAVY, PALE, RED, CLOUD, GRASS, STONE, WOOD, PEACH, LEATH, GREENS, FELT, MIRROR, GLASSB, CURT, FLOWER, LEAF, CRYS, CANDLE, SKYG, WATER, FIRE, BOLT, DARKC, BILL]
OI = Vector((-260.0, 260.0, 700.0)); ON = Vector((700.0, 700.0, 900.0))
FI = Frame(OI, (1, 0, 0), (0, 1, 0)); FN = Frame(ON, (1, 0, 0), (0, 1, 0))
b = Builder(MATS, FI); c = Builder(MATS, FI); bi = Builder(MATS, FN); ci = Builder(MATS, FN)
marks = []
def mark(n, F_, p): e = bpy.data.objects.new(n, None); e.location = F_.P(*p); bpy.context.collection.objects.link(e); marks.append(e)
LIGHTS = []
def light(F_, p, kind): LIGHTS.append((F_, p, kind))

# ── 공용 소품 ─────────────────────────────────────────
def chandelier(B_, x, y, z, r=1.6, tiers=3):
    B_.cyl((x, y, z + 3.5), (x, y, z + 0.6), 0.04, "Sky_Gold", seg=6)
    for t in range(tiers):
        rr = r * (1 - 0.28 * t); zz = z + 0.55 * t
        B_.torus((x, y, zz), rr, 0.05, "Sky_Gold", seg=28, sides=6)
        n = int(10 + 6 * rr)
        for k in range(n):
            a = 2 * math.pi * k / n; px, py = x + math.cos(a) * rr, y + math.sin(a) * rr
            B_.cyl((px, py, zz), (px, py, zz - 0.35 - 0.15 * (k % 2)), 0.025, "Sky_CrystalGlow", seg=5, r1=0.005)
            if k % 2 == 0: B_.sphere((px, py, zz + 0.12), (0.05, 0.05, 0.08), "Sky_CandleGlow", seg=6, rings=4)
    B_.sphere((x, y, z - 0.4), (0.25, 0.25, 0.45), "Sky_CrystalGlow", seg=10, rings=8)
def column(B_, x, y, z0, h, r=0.45, body="Sky_White"):
    B_.box(x, y, z0 + 0.2, r * 2.6, r * 2.6, 0.4, "Sky_Marble"); B_.cyl((x, y, z0 + 0.4), (x, y, z0 + 0.6), r * 1.15, "Sky_Gold", seg=16)
    B_.cyl((x, y, z0 + 0.6), (x, y, z0 + h - 0.6), r, body, seg=16)
    for t in (0.33, 0.66): B_.torus((x, y, z0 + 0.6 + (h - 1.2) * t), r * 1.02, 0.04, "Sky_Gold", seg=16, sides=4)
    B_.cyl((x, y, z0 + h - 0.6), (x, y, z0 + h - 0.25), r, "Sky_Gold", r1=r * 1.5, seg=16); B_.box(x, y, z0 + h - 0.12, r * 3.2, r * 3.2, 0.25, "Sky_Gold")
def sofa(B_, x, y, rot, mat_n, L_=2.2, D=0.9):
    R_ = Matrix.Rotation(rot, 3, "Z")
    def P(lx, ly, lz): v = R_ @ Vector((lx, ly, lz)); return x + v.x, y + v.y, v.z
    p = P(0, 0, 0.25); B_.box(*p, L_, D, 0.5, mat_n, rot=rot)
    p = P(0, D * 0.42, 0.7); B_.box(*p, L_, 0.18, 0.9, mat_n, rot=rot)
    for s in (-1, 1): p = P(s * (L_ / 2 - 0.1), 0, 0.5); B_.box(*p, 0.2, D, 0.55, mat_n, rot=rot)
    for k in range(int(L_ / 0.45)):
        p = P(-L_ / 2 + 0.3 + k * 0.45, D * 0.33, 0.85); B_.sphere(p, (0.03, 0.03, 0.03), "Sky_GoldDeep", seg=6, rings=4)
    for sx in (-1, 1):
        for sy in (-1, 1): p = P(sx * (L_ / 2 - 0.1), sy * (D / 2 - 0.1), 0.0); B_.cyl(p, (p[0], p[1], 0.06), 0.05, "Sky_Gold", seg=6)
def candelabra(B_, x, y, z=0.0, h=1.8):
    B_.cyl((x, y, z), (x, y, z + 0.08), 0.22, "Sky_Gold", seg=10); B_.cyl((x, y, z + 0.08), (x, y, z + h), 0.04, "Sky_Gold", seg=8)
    for k in range(5):
        a = 2 * math.pi * k / 5; px, py = x + math.cos(a) * 0.25, y + math.sin(a) * 0.25
        B_.tube([(x, y, z + h - 0.25), (px, py, z + h - 0.1), (px, py, z + h)], 0.02, "Sky_Gold", sides=5)
        B_.cyl((px, py, z + h), (px, py, z + h + 0.18), 0.025, "Sky_White", seg=6); B_.sphere((px, py, z + h + 0.23), (0.03, 0.03, 0.05), "Sky_CandleGlow", seg=6, rings=4)
def vase(B_, x, y, z=0.0):
    B_.cyl((x, y, z), (x, y, z + 0.9), 0.18, "Sky_Marble", seg=10); B_.cyl((x, y, z + 0.9), (x, y, z + 1.0), 0.22, "Sky_Gold", seg=10)
    B_.cyl((x, y, z + 1.0), (x, y, z + 1.35), 0.12, "Sky_White", r1=0.17, seg=10)
    for k in range(9): a = k * 0.7; B_.sphere((x + 0.15 * math.cos(a), y + 0.15 * math.sin(a), z + 1.5 + 0.1 * (k % 3)), (0.09, 0.09, 0.08), "Sky_Flower" if k % 3 else "Sky_Leaf", seg=6, rings=4)
def frame_panel(B_, x, y, z, w, h, axis, inner="Sky_White", depth=0.05):
    """벽에 붙는 금 몰딩 액자 판(axis 'x' = x 방향 벽면, 'y' = y 방향 벽면)."""
    if axis == "x":
        B_.box(x, y, z, w, depth, h, inner)
        for dz in (-h / 2, h / 2): B_.box(x, y - depth, z + dz, w + 0.1, 0.06, 0.08, "Sky_Gold")
        for dx in (-w / 2, w / 2): B_.box(x + dx, y - depth, z, 0.08, 0.06, h + 0.1, "Sky_Gold")
    else:
        B_.box(x, y, z, depth, w, h, inner)
        for dz in (-h / 2, h / 2): B_.box(x - depth, y, z + dz, 0.06, w + 0.1, 0.08, "Sky_Gold")
        for dy in (-w / 2, w / 2): B_.box(x - depth, y + dy, z, 0.06, 0.08, h + 0.1, "Sky_Gold")
def checker(B_, x0, x1, y0, y1, z, t=2.0, m1="Sky_Marble", m2="Sky_Marble2"):
    nx, ny = int((x1 - x0) / t), int((y1 - y0) / t)
    for i in range(nx):
        for j in range(ny): B_.box(x0 + (i + 0.5) * t, y0 + (j + 0.5) * t, z - 0.05, t, t, 0.1, m1 if (i + j) % 2 == 0 else m2)
def duck_knight(B_, x, y, z, s, face):
    """오리 기사 석상(천상국 수호자): 둥근 몸 · 넓적 부리 · 깃 투구 · 방패 · 창."""
    R_ = Matrix.Rotation(face, 3, "Z")
    def P(lx, ly, lz): v = R_ @ Vector((lx * s, ly * s, lz * s)); return x + v.x, y + v.y, z + v.z
    B_.cyl(P(0, 0, 0), P(0, 0, 0.4), 1.1 * s, "Sky_Statue", seg=16)
    B_.sphere(P(0, 0, 1.6), (1.0 * s, 0.85 * s, 1.2 * s), "Sky_Statue", seg=18, rings=12)
    B_.sphere(P(0, -0.15, 3.0), (0.62 * s, 0.6 * s, 0.6 * s), "Sky_Statue", seg=16, rings=10)
    B_.sphere(P(0, -0.75, 2.85), (0.4 * s, 0.35 * s, 0.13 * s), "Sky_Statue", seg=12, rings=6)
    B_.sphere(P(0, -0.15, 3.25), (0.66 * s, 0.64 * s, 0.42 * s), "Sky_Statue", seg=16, rings=8)
    B_.cyl(P(0, -0.1, 3.6), P(0, 0.4, 4.4), 0.12 * s, "Sky_Statue", r1=0.02 * s, seg=8)
    B_.sphere(P(-0.95, -0.4, 1.7), (0.15 * s, 0.7 * s, 0.85 * s), "Sky_Statue", seg=12, rings=8)
    B_.cyl(P(0.95, -0.4, 0.2), P(0.95, -0.4, 5.0), 0.07 * s, "Sky_Statue", seg=8); B_.cyl(P(0.95, -0.4, 5.0), P(0.95, -0.4, 5.6), 0.18 * s, "Sky_Statue", r1=0.0, seg=8)
    for sg in (-1, 1): B_.sphere(P(sg * 0.85, 0.2, 1.5), (0.3 * s, 0.6 * s, 0.75 * s), "Sky_Statue", seg=12, rings=8)

# ══ 섬 ════════════════════════════════════════════════
R_IS = 58.0
b.cyl((0, 0, -3.0), (0, 0, 0.0), R_IS, "Sky_Grass", seg=64); c.cyl((0, 0, -3.0), (0, 0, 0.0), R_IS, "Sky_Grass", seg=32)
for k in range(46):                                                                                  # 구름 받침
    a = 2 * math.pi * k / 46 + random.uniform(-0.05, 0.05); rr = R_IS * random.uniform(0.55, 1.02); r_ = random.uniform(7, 14)
    b.sphere((math.cos(a) * rr, math.sin(a) * rr, -4 - random.uniform(0, 7)), (r_ * 1.2, r_ * 1.2, r_ * 0.7), "Sky_Cloud", seg=14, rings=9)
for k in range(14): b.sphere((random.uniform(-30, 30), random.uniform(-30, 30), -12 - random.uniform(0, 8)), (16, 16, 8), "Sky_Cloud", seg=14, rings=9)
for k in range(24):
    a = 2 * math.pi * k / 24; b.sphere((math.cos(a) * (R_IS - 1), math.sin(a) * (R_IS - 1), -0.6), (4.2, 4.2, 2.4), "Sky_Cloud", seg=12, rings=8)
for k in range(7):                                                                                   # 떠다니는 작은 구름 섬
    a = 2 * math.pi * k / 7 + 0.3; rr = R_IS + 24 + 8 * (k % 3); cx, cy, cz = math.cos(a) * rr, math.sin(a) * rr, random.uniform(-10, 14)
    for j in range(5): b.sphere((cx + random.uniform(-4, 4), cy + random.uniform(-4, 4), cz + random.uniform(-1, 1)), (5, 5, 2.6), "Sky_Cloud", seg=12, rings=8)
b.box(0, -28, 0.03, 8, 24, 0.08, "Sky_Marble"); b.box(0, -28, 0.04, 8.4, 24, 0.06, "Sky_Gold"); b.box(0, -28, 0.07, 7.4, 24, 0.06, "Sky_Marble")
b.cyl((0, -44, 0.0), (0, -44, 0.3), 7.0, "Sky_Marble", seg=40); b.torus((0, -44, 0.3), 6.6, 0.12, "Sky_Gold", seg=48, sides=6)   # 열기구 착륙장
for k in range(8): a = k * math.pi / 4; b.box(math.cos(a) * 3.2, -44 + math.sin(a) * 3.2, 0.32, 3.6, 0.35, 0.04, "Sky_Blue", rot=a)
b.cyl((0, -44, 0.3), (0, -44, 0.36), 1.0, "Sky_Gold", seg=24); c.cyl((0, -44, 0.0), (0, -44, 0.3), 7.0, "Sky_Marble", seg=24)
for s in (-1, 1):                                                                                    # 길가 꽃밭 · 가로등
    for y in (-38, -30, -22): candelabra(b, s * 5.5, y, 0.0, 3.0); vase(b, s * 6.8, y + 4, 0.0)
# 성 받침단 + 넓은 계단
b.box(0, 6, 1.0, 54, 44, 2.0, "Sky_Marble"); c.box(0, 6, 1.0, 54, 44, 2.0, "Sky_Marble")
b.box(0, 6, 2.02, 54.2, 44.2, 0.06, "Sky_Gold")
for i in range(10):
    y = -20 + i * 0.5; b.box(0, y, 0.1 + i * 0.2, 20, 0.5, 0.2 + i * 0.4 * 0 + 0.2, "Sky_Marble")
    b.box(0, y - 0.24, 0.2 + i * 0.2, 20, 0.04, 0.03, "Sky_Gold")
c.box(0, -17.5, 1.0, 20, 5.6, 0.4, "Sky_Marble", tilt=Matrix.Rotation(math.atan2(2.0, 5.0), 3, "X"))
for s in (-1, 1): b.box(s * 10.3, -17.5, 1.3, 0.5, 5.2, 0.6, "Sky_Gold", tilt=Matrix.Rotation(math.atan2(2.0, 5.0), 3, "X"))
# 성 본채(흰 벽 + 금 띠)
Z0 = 2.0
b.box(0, 6, Z0 + 9, 40, 36, 18, "Sky_White"); c.box(0, 6, Z0 + 9, 40, 36, 18, "Sky_White")
for z in (6, 12, 18): b.box(0, -12.05, Z0 + z, 40.2, 0.15, 0.3, "Sky_Gold")
for x in range(-18, 19, 6):
    if abs(x) < 9: continue
    b.box(x, -12.08, Z0 + 9, 0.5, 0.2, 18, "Sky_Gold")
    for zz in (3.5, 9.5, 15.0): b.box(x + 3, -12.1, Z0 + zz, 1.6, 0.12, 3.6, "Sky_WindowBlue"); b.box(x + 3, -12.12, Z0 + zz, 1.8, 0.08, 0.15, "Sky_Gold")
for s in (-1, 1):                                                                                    # 양 날개(낮음)
    b.box(s * 23, 6, Z0 + 6, 6, 30, 12, "Sky_White"); c.box(s * 23, 6, Z0 + 6, 6, 30, 12, "Sky_White")
    b.box(s * 23, -9.05, Z0 + 12.1, 6.2, 0.2, 0.3, "Sky_Gold")
    for zz in (3.5, 8.5): b.box(s * 23, -9.1, Z0 + zz, 2.0, 0.12, 3.0, "Sky_WindowBlue")
    # 둥근 탑 + 돔 + 오리 기사 석상(어깨 위 거대한 기사 석상)
    tx, ty = s * 17.5, -9.0
    b.cyl((tx, ty, Z0), (tx, ty, Z0 + 22), 4.0, "Sky_White", seg=28); c.cyl((tx, ty, Z0), (tx, ty, Z0 + 22), 4.0, "Sky_White", seg=12)
    for z in (5, 11, 17, 22): b.torus((tx, ty, Z0 + z), 4.05, 0.15, "Sky_Gold", seg=32, sides=5)
    for k in range(8): a = k * math.pi / 4; b.box(tx + math.cos(a) * 4.02, ty + math.sin(a) * 4.02, Z0 + 11, 0.3, 0.3, 21, "Sky_Gold", rot=a)
    b.sphere((tx, ty, Z0 + 22), (4.2, 4.2, 3.0), "Sky_White", seg=24, rings=12)
    duck_knight(b, tx, ty, Z0 + 24.6, 1.6, 0.0)
    b.cyl((tx + s * 2.5, ty, Z0 + 22), (tx + s * 2.5, ty, Z0 + 31), 0.1, "Sky_Gold", seg=6)        # 파란 깃발
    b.box(tx + s * 2.5 + s * 1.3, ty, Z0 + 29.6, 2.6, 0.06, 2.4, "Sky_Blue"); b.box(tx + s * 2.5 + s * 1.3, ty - 0.05, Z0 + 29.6, 0.9, 0.04, 0.9, "Sky_BoltGlow", rot=0.0)
# 가운데: 아르데코 탑 둘 + 금빛 대문
for s in (-1, 1):
    x = s * 7.0
    for (z0, z1, w) in ((Z0, Z0 + 28, 5.4), (Z0 + 28, Z0 + 34, 4.2), (Z0 + 34, Z0 + 39, 3.0)):
        b.box(x, -12.5, (z0 + z1) / 2, w, 6.5, z1 - z0, "Sky_White"); c.box(x, -12.5, (z0 + z1) / 2, w, 6.5, z1 - z0, "Sky_White")
        for sx in (-1, 1): b.box(x + sx * w / 2, -15.8, (z0 + z1) / 2, 0.35, 0.35, z1 - z0, "Sky_Gold")
        b.box(x, -15.8, z1, w + 0.3, 0.4, 0.35, "Sky_Gold")
    b.box(x, -15.8, Z0 + 18, 2.2, 0.15, 14, "Sky_Blue"); b.box(x, -15.85, Z0 + 18, 0.3, 0.12, 14, "Sky_Gold")
    b.cyl((x, -12.5, Z0 + 39), (x, -12.5, Z0 + 44), 0.6, "Sky_Gold", r1=0.0, seg=10)
b.box(0, -12.6, Z0 + 15, 8.6, 6.8, 30, "Sky_White"); c.box(0, -12.6, Z0 + 15, 8.6, 6.8, 30, "Sky_White")
b.box(0, -16.05, Z0 + 5.5, 6.2, 0.3, 11, "Sky_Gold")                                               # 금빛 대문(기하학 무늬)
for k in range(-3, 4):
    b.box(k * 0.8, -16.25, Z0 + 5.5, 0.08, 0.1, 10.6, "Sky_GoldDeep")
for zz in (2.0, 4.5, 7.0, 9.5): b.box(0, -16.25, Z0 + zz, 6.0, 0.1, 0.08, "Sky_GoldDeep")
for k in range(4):
    for sg in (-1, 1): b.box(0, -16.3, Z0 + 3.2 + 2.4 * k, 1.6, 0.08, 0.08, "Sky_Gold", tilt=Matrix.Rotation(sg * math.pi / 4, 3, "Y"))
b.box(0, -16.1, Z0 + 13, 6.2, 0.2, 3.0, "Sky_Blue"); b.cyl((0, -16.2, Z0 + 13), (0, -16.35, Z0 + 13), 1.1, "Sky_Gold", seg=24)   # 대문 위 문장(번개)
b.box(0, -16.4, Z0 + 13, 0.35, 0.06, 1.6, "Sky_BoltGlow", tilt=Matrix.Rotation(0.35, 3, "Y"))
for zz in (17, 21, 25): b.box(0, -16.05, Z0 + zz, 3.0, 0.12, 2.4, "Sky_WindowBlue"); b.box(0, -16.08, Z0 + zz - 1.25, 3.2, 0.1, 0.15, "Sky_Gold")
mark("Mark_SkyPad", FI, (0, -44, 0.35)); mark("Mark_SkyArrive", FI, (3.5, -37, 0.1)); mark("Mark_SkyBalloon", FI, (0, -44, 0.35))
mark("Mark_GateFront", FI, (0, -18.6, Z0 + 0.05)); mark("Mark_GateLook", FI, (0, -30, Z0)); mark("Mark_IslandCenter", FI, (0, 0, 0))

# ══ 실내 ═════════════════════════════════════════════
# A 메인홀: x -15..15, y 0..40, 높이 18, 2층 회랑 z 7
HX, HY0, HY1, HH, GZ = 15.0, 0.0, 40.0, 18.0, 7.0
checker(bi, -HX, HX, HY0, HY1, 0.0, 2.5); ci.box(0, 20, -0.25, 30, 40, 0.5, "Sky_Marble")
for r_, w_ in ((5.0, 0.18), (4.2, 0.1), (3.2, 0.14), (1.8, 0.1)): bi.torus((0, 12, 0.02), r_, w_, "Sky_Gold", seg=56, sides=4)
bi.cyl((0, 12, 0.0), (0, 12, 0.03), 4.9, "Sky_Marble", seg=48); bi.cyl((0, 12, 0.0), (0, 12, 0.04), 1.7, "Sky_Blue", seg=32)
for k in range(16): a = k * math.pi / 8; bi.box(math.cos(a) * 3.4, 12 + math.sin(a) * 3.4, 0.045, 1.8, 0.12, 0.02, "Sky_GoldDeep", rot=a)
bi.box(0, 12, 0.06, 0.4, 2.6, 0.02, "Sky_BoltGlow", rot=0.35)
def wall_x(B_, C_, x, y0, y1, z0, z1, gaps=()):
    """x 고정 벽(y0..y1), gaps = [(y_a, y_b, 높이)] 문 구멍."""
    ys = [y0]; [ys.extend([g[0], g[1]]) for g in gaps]; ys.append(y1)
    for i in range(0, len(ys), 2):
        ya, yb = ys[i], ys[i + 1]
        if yb - ya > 0.01: B_.box(x, (ya + yb) / 2, (z0 + z1) / 2, 0.5, yb - ya, z1 - z0, "Sky_White"); C_.box(x, (ya + yb) / 2, (z0 + z1) / 2, 0.6, yb - ya, z1 - z0, "Sky_White")
    for g in gaps:
        B_.box(x, (g[0] + g[1]) / 2, (g[2] + z1) / 2, 0.5, g[1] - g[0], z1 - g[2], "Sky_White"); C_.box(x, (g[0] + g[1]) / 2, (g[2] + z1) / 2, 0.6, g[1] - g[0], z1 - g[2], "Sky_White")
def wall_y(B_, C_, y, x0, x1, z0, z1, gaps=()):
    xs = [x0]; [xs.extend([g[0], g[1]]) for g in gaps]; xs.append(x1)
    for i in range(0, len(xs), 2):
        xa, xb = xs[i], xs[i + 1]
        if xb - xa > 0.01: B_.box((xa + xb) / 2, y, (z0 + z1) / 2, xb - xa, 0.5, z1 - z0, "Sky_White"); C_.box((xa + xb) / 2, y, (z0 + z1) / 2, xb - xa, 0.6, z1 - z0, "Sky_White")
    for g in gaps:
        B_.box((g[0] + g[1]) / 2, y, (g[2] + z1) / 2, g[1] - g[0], 0.5, z1 - g[2], "Sky_White"); C_.box((g[0] + g[1]) / 2, y, (g[2] + z1) / 2, g[1] - g[0], 0.6, z1 - g[2], "Sky_White")
wall_x(bi, ci, -HX, HY0, HY1, 0, HH, gaps=[(8.0, 12.0, 4.5)]); wall_x(bi, ci, HX, HY0, HY1, 0, HH)
wall_y(bi, ci, HY0, -HX, HX, 0, HH); wall_y(bi, ci, HY1, -HX, HX, 0, HH)
bi.box(0, 20, HH + 0.25, 30.5, 40.5, 0.5, "Sky_Marble"); ci.box(0, 20, HH + 0.25, 30.5, 40.5, 0.5, "Sky_Marble")
for x in range(-12, 13, 4): bi.box(x, 20, HH - 0.2, 0.35, 40, 0.4, "Sky_Gold")                        # 금 격자 천장
for y in range(4, 40, 4): bi.box(0, y, HH - 0.2, 30, 0.35, 0.4, "Sky_Gold")
bi.box(0, 20, HH - 0.05, 8, 16, 0.1, "Sky_GlassGlow")                                                # 하늘빛 천창
for z in (3.0, 10.5, 14.5):                                                                          # 벽 금 몰딩 판
    for y in range(4, 40, 6):
        if z < GZ and 7 < y < 13: continue
        frame_panel(bi, HX - 0.3, y, z, 3.6, 2.6 if z < GZ else 3.0, "y", "Sky_Marble"); frame_panel(bi, -HX + 0.3, y, z, 3.6, 2.6 if z < GZ else 3.0, "y", "Sky_Marble") if not (z < GZ and 7 < y < 13) else None
for x in range(-12, 13, 6): frame_panel(bi, x, HY1 - 0.3, 12, 3.6, 4, "x", "Sky_Marble")
# 2층 회랑(양옆 + 뒤) + 금 난간 + 받침 기둥
for s in (-1, 1):
    bi.box(s * (HX - 2), 20, GZ - 0.2, 4, 40, 0.4, "Sky_Marble"); ci.box(s * (HX - 2), 20, GZ - 0.2, 4, 40, 0.4, "Sky_Marble")
    bi.box(s * (HX - 4), 20, GZ - 0.45, 0.2, 40, 0.5, "Sky_Gold")
    for y in range(2, 40, 1):
        if 21 < y < 31: continue
        bi.cyl((s * (HX - 4.1), y, GZ), (s * (HX - 4.1), y, GZ + 1.0), 0.05, "Sky_Gold", seg=6)
    bi.box(s * (HX - 4.1), 11, GZ + 1.05, 0.12, 18, 0.1, "Sky_Gold"); bi.box(s * (HX - 4.1), 35.5, GZ + 1.05, 0.12, 9, 0.1, "Sky_Gold")
    ci.box(s * (HX - 4.1), 11, GZ + 0.6, 0.2, 18, 1.2, "Sky_Gold"); ci.box(s * (HX - 4.1), 35.5, GZ + 0.6, 0.2, 9, 1.2, "Sky_Gold")
    for y in (1.0, 10.0, 22.0, 34.0): column(bi, s * (HX - 4.1), y, 0.0, GZ - 0.4, 0.4)   # 벽화(y 4 · 16, World/SkyMural.cs) 앞을 가리지 않는 자리
bi.box(0, HY1 - 2, GZ - 0.2, 22, 4, 0.4, "Sky_Marble"); ci.box(0, HY1 - 2, GZ - 0.2, 22, 4, 0.4, "Sky_Marble")
# 대계단: 가운데 한 줄 → 층계참 → 양쪽으로 갈라져 앞으로 올라가 회랑으로
for i in range(12):
    y = 20 + i * 0.6; z = (i + 1) * 3.5 / 12; bi.box(0, y + 0.3, z / 2, 8, 0.6, z, "Sky_Marble"); bi.box(0, y + 0.3, z + 0.01, 4.2, 0.6, 0.02, "Sky_RedCarpet")
bi.box(0, 29.5, 3.5 / 2, 16, 4.0, 3.5, "Sky_Marble"); bi.box(0, 29.5, 3.52, 12, 3.4, 0.03, "Sky_RedCarpet")
ci.box(0, 23.6, 1.75, 8, 8.0, 0.4, "Sky_Marble", tilt=Matrix.Rotation(-math.atan2(3.5, 7.2), 3, "X")); ci.box(0, 29.5, 1.75, 16, 4.0, 3.5, "Sky_Marble")
for s in (-1, 1):
    for i in range(12):
        y = 31.5 - (i + 1) * 0.8; z = 3.5 + (i + 1) * 3.5 / 12
        bi.box(s * 9.5, y + 0.4, z / 2 + 1.75 * 0, 3.5, 0.8, z, "Sky_Marble"); bi.box(s * 9.5, y + 0.4, z + 0.01, 2.2, 0.8, 0.02, "Sky_RedCarpet")
    ci.box(s * 9.5, 26.7, 5.25, 3.5, 10.2, 0.4, "Sky_Marble", tilt=Matrix.Rotation(math.atan2(3.5, 9.6), 3, "X"))
    for xr in (s * 7.6, s * 11.4):                                                                    # 금 난간
        bi.tube([(xr, 31.3, 4.6), (xr, 21.7, 8.1)], 0.07, "Sky_Gold", sides=6)
        for k in range(6): yy = 31 - k * 1.8; bi.cyl((xr, yy, 3.5 + (31.3 - yy) / 9.6 * 3.5), (xr, yy, 4.5 + (31.3 - yy) / 9.6 * 3.5), 0.04, "Sky_Gold", seg=6)
    bi.tube([(s * 4.2, 20.0, 1.0), (s * 4.2, 27.4, 4.6)], 0.07, "Sky_Gold", sides=6)
    ci.box(s * 4.3, 23.7, 2.8, 0.2, 7.4, 2.4, "Sky_Gold", tilt=Matrix.Rotation(-math.atan2(3.5, 7.2), 3, "X"))
    for xr in (s * 7.6, s * 11.4): ci.box(xr, 26.5, 6.3, 0.2, 10, 1.2, "Sky_Gold", tilt=Matrix.Rotation(math.atan2(3.5, 9.6), 3, "X"))
    bi.cyl((s * 4.2, 19.6, 0), (s * 4.2, 19.6, 1.4), 0.35, "Sky_Marble", seg=12); bi.sphere((s * 4.2, 19.6, 1.6), (0.3, 0.3, 0.3), "Sky_Gold", seg=10, rings=6)
    bi.box(s * 6.5, 15, 0.7, 1.0, 1.0, 1.4, "Sky_Marble"); bi.sphere((s * 6.5, 15, 1.75), (0.35, 0.3, 0.45), "Sky_Statue", seg=12, rings=8); bi.sphere((s * 6.5, 14.7, 1.7), (0.18, 0.2, 0.06), "Sky_Statue", seg=8, rings=4)   # 흉상(오리)
    candelabra(bi, s * 9.0, 4.0, 0.0, 2.2); vase(bi, s * 12.5, 2.0)
bi.box(0, 39.6, 9.5, 4.5, 0.2, 5, "Sky_Blue"); bi.cyl((0, 39.4, 10.5), (0, 39.3, 10.5), 1.3, "Sky_Gold", seg=24); bi.box(0, 39.25, 10.5, 0.4, 0.06, 1.9, "Sky_BoltGlow", tilt=Matrix.Rotation(0.35, 3, "Y"))
bi.box(0, 0.3, 3, 4.4, 0.2, 6, "Sky_Wood"); bi.box(0, 0.4, 6.1, 4.8, 0.2, 0.3, "Sky_Gold")                 # 정문
for k, (x, y, z) in enumerate(((0, 8, 13.5), (0, 20, 13.5), (0, 33, 14.0))): chandelier(bi, x, y, z, 2.0); light(FN, (x, y, z - 0.5), "chandelier")
# 황제오리(뇌황)의 옥좌: 층계참 위 금 옥좌 + 등받이 번개 문장 — 황제는 계단 아래(Mark_Emperor)에 서서 정문 쪽을 봄, 메인홀 바닥이 시련(전투) 자리
bi.box(0, 30.9, 3.5 + 0.35, 2.4, 1.6, 0.7, "Sky_Gold"); bi.box(0, 31.5, 3.5 + 1.9, 2.4, 0.35, 3.2, "Sky_Gold"); bi.box(0, 31.3, 3.5 + 1.9, 1.9, 0.1, 2.6, "Sky_Blue")
bi.box(0, 31.24, 3.5 + 2.1, 0.35, 0.06, 1.6, "Sky_BoltGlow", tilt=Matrix.Rotation(0.35, 3, "Y")); bi.sphere((0, 31.5, 3.5 + 3.65), (0.35, 0.35, 0.35), "Sky_Gold", seg=14, rings=8)
for s_ in (-1, 1): bi.box(s_ * 1.3, 30.9, 3.5 + 1.0, 0.25, 1.6, 0.9, "Sky_Gold"); bi.sphere((s_ * 1.3, 31.6, 3.5 + 3.4), (0.22, 0.22, 0.22), "Sky_Gold", seg=10, rings=6)
mark("Mark_Emperor", FN, (0, 17.4, 0.06)); mark("Mark_EmperorLook", FN, (0, 6, 0.06)); mark("Mark_EmperorArena", FN, (0, 11, 0.06))
mark("Mark_InArrive", FN, (0, 3.0, 0.06)); mark("Mark_InArriveLook", FN, (0, 20, 0.06)); mark("Mark_InExit", FN, (0, 1.2, 0.06)); mark("Mark_HallCenter", FN, (0, 20, 0.06))
# B 복도: x -15 → -70, y 7..13, 높이 8
CY0, CY1, CX0, CX1, CHt = 7.0, 13.0, -70.0, -15.0, 8.0
bi.box((CX0 + CX1) / 2, 10, -0.05, CX1 - CX0, 6, 0.1, "Sky_Marble"); ci.box((CX0 + CX1) / 2, 10, -0.25, CX1 - CX0, 6, 0.5, "Sky_Marble")
bi.box((CX0 + CX1) / 2, 10, 0.012, CX1 - CX0 - 1, 2.6, 0.02, "Sky_Gold"); bi.box((CX0 + CX1) / 2, 10, 0.02, CX1 - CX0 - 1.2, 2.3, 0.02, "Sky_NavyCarpet")
for k in range(int((CX1 - CX0 - 2) / 1.2)):
    x = CX0 + 1.6 + k * 1.2; bi.box(x, 10, 0.035, 0.5, 0.5, 0.01, "Sky_CarpetPattern", rot=math.pi / 4)
wall_y(bi, ci, CY0, CX0, CX1, 0, CHt); wall_y(bi, ci, CY1, CX0, CX1, 0, CHt)
bi.box((CX0 + CX1) / 2, 10, CHt + 0.25, CX1 - CX0, 6.5, 0.5, "Sky_White"); ci.box((CX0 + CX1) / 2, 10, CHt + 0.25, CX1 - CX0, 6.5, 0.5, "Sky_White")
for i, x in enumerate(range(int(CX1) - 4, int(CX0), -6)):
    bi.box(x, 10, CHt - 0.02, 4.0, 4.0, 0.06, "Sky_GlassGlow"); bi.box(x, 10, CHt - 0.06, 4.3, 4.3, 0.05, "Sky_Gold")   # 하늘빛 유리 천장
    if i % 2 == 0: light(FN, (x, 10, CHt - 1.0), "sky")
    frame_panel(bi, x, CY1 - 0.3, 3.2, 1.6, 3.4, "x", "Sky_Mirror")                                   # 거울
    bi.box(x - 3, CY0 + 0.3, 3.4, 1.8, 0.1, 3.6, "Sky_WindowBlue"); bi.box(x - 3 - 1.1, CY0 + 0.45, 3.4, 0.5, 0.2, 4.2, "Sky_Curtain"); bi.box(x - 3 + 1.1, CY0 + 0.45, 3.4, 0.5, 0.2, 4.2, "Sky_Curtain")
    candelabra(bi, x - 1.5, CY1 - 0.6, 0.0, 1.6); vase(bi, x + 1.5, CY1 - 0.6)
    if i % 2 == 1: sofa(bi, x, CY0 + 0.9, 0.0 + math.pi, "Sky_White", 2.0, 0.8)
    for z in (6.4,): bi.box(x, CY0 + 0.27, z, 5.6, 0.06, 0.25, "Sky_Gold"); bi.box(x, CY1 - 0.27, z, 5.6, 0.06, 0.25, "Sky_Gold")
chandelier(bi, -42, 10, 6.0, 0.9, 2); light(FN, (-42, 10, 5.5), "chandelier")
# C 성 안 광장: x -110..-70, y -8..28, 높이 14
PX0, PX1, PY0, PY1, PH = -110.0, -70.0, -8.0, 28.0, 14.0
checker(bi, PX0, PX1, PY0, PY1, 0.0, 2.0); ci.box((PX0 + PX1) / 2, (PY0 + PY1) / 2, -0.25, PX1 - PX0, PY1 - PY0, 0.5, "Sky_Marble")
wall_x(bi, ci, PX1, PY0, PY1, 0, PH, gaps=[(CY0 + 0.5, CY1 - 0.5, 6.5)]); wall_x(bi, ci, PX0, PY0, PY1, 0, PH, gaps=[(7.5, 12.5, 5.0)])
wall_y(bi, ci, PY0, PX0, PX1, 0, PH); wall_y(bi, ci, PY1, PX0, PX1, 0, PH)
bi.box((PX0 + PX1) / 2, (PY0 + PY1) / 2, PH + 0.25, 40.5, 36.5, 0.5, "Sky_White"); ci.box((PX0 + PX1) / 2, (PY0 + PY1) / 2, PH + 0.25, 40.5, 36.5, 0.5, "Sky_White")
for x in range(-106, -73, 8):
    for y in (-4, 24): column(bi, x, y, 0.0, PH - 0.3, 0.5, "Sky_Gold")
for y in range(0, 24, 6): frame_panel(bi, PX1 + 0.3 if False else PX0 + 0.3, y + 2, 7, 3, 6, "y", "Sky_Marble") if not 6 < y + 2 < 14 else None
for x in range(-104, -74, 6): bi.box(x, (PY0 + PY1) / 2, PH - 0.05, 4, 30, 0.08, "Sky_GlassGlow"); bi.box(x, (PY0 + PY1) / 2, PH - 0.1, 0.4, 36, 0.3, "Sky_Gold")
FX, FY = -90.0, 10.0                                                                                 # 분수
bi.cyl((FX, FY, 0), (FX, FY, 0.7), 4.2, "Sky_Marble", seg=40); bi.cyl((FX, FY, 0.6), (FX, FY, 0.66), 3.9, "Sky_WaterGlow", seg=40); bi.torus((FX, FY, 0.72), 4.15, 0.1, "Sky_Gold", seg=48, sides=5)
ci.cyl((FX, FY, 0), (FX, FY, 0.8), 4.2, "Sky_Marble", seg=20)
bi.cyl((FX, FY, 0.6), (FX, FY, 2.4), 0.5, "Sky_Marble", seg=16); bi.cyl((FX, FY, 2.3), (FX, FY, 2.6), 1.8, "Sky_Marble", r1=1.4, seg=28); bi.cyl((FX, FY, 2.5), (FX, FY, 2.56), 1.6, "Sky_WaterGlow", seg=28)
bi.cyl((FX, FY, 2.6), (FX, FY, 3.6), 0.25, "Sky_Gold", seg=12); bi.sphere((FX, FY, 3.8), (0.35, 0.35, 0.35), "Sky_Gold", seg=12, rings=8)
for k in range(12):
    a = k * math.pi / 6; bi.tube([(FX, FY, 3.7), (FX + math.cos(a) * 1.0, FY + math.sin(a) * 1.0, 4.4), (FX + math.cos(a) * 1.7, FY + math.sin(a) * 1.7, 2.7)], 0.05, "Sky_WaterGlow", sides=5)
    bi.tube([(FX + math.cos(a) * 1.6, FY + math.sin(a) * 1.6, 2.6), (FX + math.cos(a) * 2.7, FY + math.sin(a) * 2.7, 1.8), (FX + math.cos(a) * 3.4, FY + math.sin(a) * 3.4, 0.7)], 0.045, "Sky_WaterGlow", sides=5)
light(FN, (FX, FY, 3.0), "fountain"); mark("Mark_Fountain", FN, (FX, FY, 0.8))
bi.box(FX, FY - 8.5, 0.015, 9, 5.5, 0.03, "Sky_RedCarpet"); bi.box(FX, FY - 8.5, 0.01, 9.4, 5.9, 0.02, "Sky_Gold")
for (dx, dy, rot) in ((0, -10.6, 0.0), (-3.6, -8.5, math.pi / 2), (3.6, -8.5, -math.pi / 2)): sofa(bi, FX + dx, FY + dy, rot, "Sky_GreenSofa", 2.6, 0.95)
bi.cyl((FX, FY - 8.4, 0), (FX, FY - 8.4, 0.5), 0.9, "Sky_Marble", seg=20); bi.torus((FX, FY - 8.4, 0.5), 0.9, 0.04, "Sky_Gold", seg=24, sides=4)
for (dx, dy, rot) in ((0, 10.6, math.pi), ): sofa(bi, FX + dx, FY + dy, rot, "Sky_GreenSofa", 2.6, 0.95)
bi.cyl((FX, PY1 - 0.3, 9.5), (FX, PY1 - 0.55, 9.5), 2.4, "Sky_Gold", seg=40); bi.cyl((FX, PY1 - 0.55, 9.5), (FX, PY1 - 0.6, 9.5), 2.0, "Sky_Marble", seg=40)   # 큰 시계
for k in range(12): a = k * math.pi / 6; bi.box(FX + math.cos(a) * 1.7, PY1 - 0.65, 9.5 + math.sin(a) * 1.7, 0.12, 0.04, 0.3, "Sky_GoldDeep", rot=0.0, tilt=Matrix.Rotation(-a + math.pi / 2, 3, "Y"))
bi.box(FX + 0.4, PY1 - 0.7, 9.9, 0.1, 0.04, 1.1, "Sky_GoldDeep", tilt=Matrix.Rotation(-0.8, 3, "Y")); bi.box(FX - 0.3, PY1 - 0.72, 9.4, 0.08, 0.04, 1.5, "Sky_GoldDeep", tilt=Matrix.Rotation(0.4, 3, "Y"))
bi.box(PX0 + 0.3, 10, 2.5, 0.2, 4.4, 5.0, "Sky_Wood"); bi.box(PX0 + 0.4, 10, 5.1, 0.2, 4.8, 0.3, "Sky_Gold")   # 끝 나무 문(영주의 거처)
for y in (8.9, 11.1): bi.sphere((PX0 + 0.45, y, 2.5), (0.08, 0.08, 0.08), "Sky_Gold", seg=8, rings=5)
for x in (-100, -80):
    for y in (2, 18): chandelier(bi, x, y, 11.0, 1.4, 2); light(FN, (x, y, 10.5), "chandelier")
for (x, y) in ((-108, -6), (-108, 26), (-72, -6), (-72, 26)): candelabra(bi, x, y, 0.0, 2.2); vase(bi, x + (1.5 if x < -90 else -1.5), y)
# D 영주의 거처: x -134..-110, y 2..18, 높이 8
RX0, RX1, RY0, RY1, RH = -134.0, -110.0, 2.0, 18.0, 8.0
bi.box((RX0 + RX1) / 2, 10, -0.05, 24, 16, 0.1, "Sky_Wood"); ci.box((RX0 + RX1) / 2, 10, -0.25, 24, 16, 0.5, "Sky_Wood")
for k in range(12): bi.box(RX0 + 1 + k * 2, 10, 0.005, 0.05, 16, 0.02, "Sky_GoldDeep")
for (x0, x1, y, ax) in ((RX0, RX1, RY0, "x"), (RX0, RX1, RY1, "x")):
    bi.box((x0 + x1) / 2, y, RH / 2, x1 - x0, 0.5, RH, "Sky_Peach"); ci.box((x0 + x1) / 2, y, RH / 2, x1 - x0, 0.6, RH, "Sky_Peach")
bi.box(RX0, 10, RH / 2, 0.5, 16, RH, "Sky_Peach"); ci.box(RX0, 10, RH / 2, 0.6, 16, RH, "Sky_Peach")
bi.box(RX1 - 0.3, 10, (5.0 + RH) / 2 * 0 + 6.5, 0.4, 5, 3, "Sky_Peach")
bi.box((RX0 + RX1) / 2, 10, RH + 0.25, 24.5, 16.5, 0.5, "Sky_White"); ci.box((RX0 + RX1) / 2, 10, RH + 0.25, 24.5, 16.5, 0.5, "Sky_White")
for x in range(-131, -112, 4):
    for yw, sg in ((RY0 + 0.3, 1), (RY1 - 0.3, -1)):
        frame_panel(bi, x, yw, 3.4, 2.4, 4.2, "x", "Sky_Peach")
        bi.box(x + 2, yw, RH / 2, 0.35, 0.3, RH, "Sky_White"); bi.box(x + 2, yw, RH - 0.3, 0.5, 0.35, 0.3, "Sky_Gold")
for x in (-129, -121, -115):                                                                         # 그림 액자
    bi.box(x, RY1 - 0.35, 4.0, 1.6, 0.05, 1.2, "Sky_Canvas"); frame_panel(bi, x, RY1 - 0.32, 4.0, 1.7, 1.3, "x", "Sky_Canvas", 0.03)
bi.box(RX0 + 0.6, 10, 0.9, 0.8, 4.0, 1.8, "Sky_Marble"); bi.box(RX0 + 0.9, 10, 1.9, 1.3, 4.6, 0.25, "Sky_Marble")   # 벽난로
bi.box(RX0 + 0.75, 10, 0.7, 0.4, 2.2, 1.2, "Sky_Canvas"); bi.sphere((RX0 + 0.95, 10, 0.5), (0.3, 0.8, 0.35), "Sky_FireGlow", seg=12, rings=6)
light(FN, (RX0 + 1.6, 10, 0.9), "fire"); mark("Mark_Fire", FN, (RX0 + 1.0, 10, 0.6))
bi.cyl((RX0 + 0.3, 10, 4.1), (RX0 + 0.45, 10, 4.1), 1.3, "Sky_Gold", seg=40); bi.cyl((RX0 + 0.45, 10, 4.1), (RX0 + 0.5, 10, 4.1), 1.1, "Sky_Mirror", seg=40)   # 둥근 거울
for s in (-1, 1): candelabra(bi, RX0 + 1.0, 10 + s * 2.7, 2.05, 0.9)
bi.box(-124, 9.5, 0.015, 9, 7, 0.03, "Sky_RedCarpet"); bi.box(-124, 9.5, 0.01, 9.4, 7.4, 0.02, "Sky_Gold")
for (dx, dy, rot) in ((0, -2.6, 0.0), (0, 2.6, math.pi), (-3.4, 0, math.pi / 2)): sofa(bi, -124 + dx, 9.5 + dy, rot, "Sky_Leather", 2.6, 1.0)
bi.box(-124, 9.5, 0.4, 2.2, 1.2, 0.08, "Sky_Marble"); bi.box(-124, 9.5, 0.2, 2.0, 1.0, 0.35, "Sky_Gold"); vase(bi, -124, 9.5, 0.44)
bi.box(-115, 15.0, 0.75, 2.6, 1.5, 0.16, "Sky_Felt"); bi.box(-115, 15.0, 0.6, 2.8, 1.7, 0.2, "Sky_Wood")   # 당구대
for sx in (-1, 1):
    for sy in (-1, 1): bi.box(-115 + sx * 1.2, 15 + sy * 0.7, 0.3, 0.2, 0.2, 0.6, "Sky_Wood")
for k in range(6): bi.sphere((-115.6 + 0.2 * k, 15 + 0.1 * (k % 2), 0.88), (0.05, 0.05, 0.05), "Sky_Ball" if k % 2 else "Sky_White", seg=8, rings=5)
for (x, y) in ((-131, 4), (-131, 16), (-112, 4)): candelabra(bi, x, y, 0.0, 1.8)
chandelier(bi, -124, 10, 6.2, 1.3, 2); light(FN, (-124, 10, 5.6), "chandelier")
mark("Mark_Lord", FN, (-129.5, 10, 0.06)); mark("Mark_LordLook", FN, (-118, 10, 0.06))
for i, (F_, p, kind) in enumerate(LIGHTS): mark(f"Mark_Light_{kind}_{i + 1}", F_, p)

# ══ 구름 쉼터(열기구 길 중간 — 날파리 고래 · 미니 오리 정찰대가 막아서는 전투 자리) ══
OW = Vector((-150.0, 150.0, 460.0)); FW = Frame(OW, (1, 0, 0), (0, 1, 0)); bw = Builder(MATS, FW); cw = Builder(MATS, FW)
bw.cyl((0, 0, -1.6), (0, 0, 0.0), 17.0, "Sky_Cloud", seg=48); cw.cyl((0, 0, -1.6), (0, 0, 0.0), 17.0, "Sky_Cloud", seg=24)
for k in range(30):
    a = 2 * math.pi * k / 30; bw.sphere((math.cos(a) * 16.5, math.sin(a) * 16.5, -0.9), (3.6, 3.6, 2.2), "Sky_Cloud", seg=12, rings=8)
for k in range(16): bw.sphere((random.uniform(-11, 11), random.uniform(-11, 11), -4.5 - random.uniform(0, 3)), (8, 8, 4), "Sky_Cloud", seg=12, rings=8)
for k in range(10):                                                                                  # 발판 위 구름 둔덕(엄폐)
    a = 2 * math.pi * k / 10 + 0.3; r_ = 9.5 + (k % 2) * 2.5; bw.sphere((math.cos(a) * r_, math.sin(a) * r_, 0.2), (1.4, 1.4, 0.9), "Sky_Cloud", seg=10, rings=6)
bw.cyl((0, -11, 0), (0, -11, 3.0), 0.18, "Sky_Gold", seg=8); bw.torus((0, -11, 3.0), 0.35, 0.06, "Sky_Gold", axis=(1, 0, 0), seg=14, sides=4)   # 열기구 매는 기둥
bw.box(0.9, -11, 2.6, 1.6, 0.06, 1.0, "Sky_Blue"); bw.box(0.9, -11.05, 2.6, 0.4, 0.04, 0.6, "Sky_BoltGlow")   # 천상국 경계 깃발
mark("Mark_WPDock", FW, (0, -13.5, 0.05)); mark("Mark_WPCenter", FW, (0, 0, 0.05)); mark("Mark_WPArrive", FW, (0, -9.5, 0.05))
for k in range(8): a = 2 * math.pi * k / 8; mark(f"Mark_WPSpawn_{k + 1}", FW, (math.cos(a) * 12.5, math.sin(a) * 12.5, 0.05))
island = b.done("SkyIsland"); island_col = c.done("SkyIsland_Collision"); inner = bi.done("SkyCastle"); inner_col = ci.done("SkyCastle_Collision")
os.makedirs(OUT, exist_ok=True)
way = bw.done("SkyWaypoint"); way_col = cw.done("SkyWaypoint_Collision")
# 질감용 UV(솜구름 · 금빛 번개 장식 · 구름결 대리석) — tools/sky_texture_art.py 의 TILE_M 과 같게
SKY_TILES = {"Sky_Cloud": 3.0, "Sky_Gold": 1.0, "Sky_GoldDeep": 1.0, "Sky_Marble": 3.0, "Sky_White": 3.0, "Sky_Statue": 3.0}
for o in (island, inner, way): box_uv_mats(o, SKY_TILES)
ALL = [island, island_col, inner, inner_col, way, way_col] + marks
bpy.ops.object.select_all(action="DESELECT")
for o in ALL: o.select_set(True)
fbx = os.path.join(OUT, "SkyKingdom.fbx")
bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"MESH", "EMPTY"}, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE")
print("EXPORTED SkyKingdom", f"{os.path.getsize(fbx) / 1e6:.2f} MB", "faces", len(island.data.polygons) + len(inner.data.polygons))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "exports", "SkyKingdom.blend"))

if "--preview" in sys.argv:
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 28; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 1100, 660
    island_col.hide_render = inner_col.hide_render = way_col.hide_render = True
    for m_ in marks: m_.hide_render = True
    w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.75, 0.98, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1.0; sc.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3.0; sun.rotation_euler = (0.75, 0.2, -0.5); sc.collection.objects.link(sun)
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam
    def shot(n, F_, loc, tgt, lens=30): cam.location = F_.P(*loc); cam.data.lens = lens; cam.rotation_euler = (F_.P(*tgt) - F_.P(*loc)).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = os.path.join(PRE, n); bpy.ops.render.render(write_still=True)
    shot("sky_exterior.png", FI, (14, -70, 10), (0, -10, 16), 32)
    shot("sky_island.png", FI, (90, -110, 50), (0, 0, 5), 32)
    shot("sky_waypoint.png", FW, (30, -38, 18), (0, 0, 0), 30)
    for (F_, p, kind) in LIGHTS:
        L_ = bpy.data.objects.new("L", bpy.data.lights.new("L", "POINT")); L_.data.energy = {"chandelier": 3400, "sky": 900, "fountain": 900, "fire": 500}[kind]
        L_.data.color = {"chandelier": (1, 0.88, 0.7), "sky": (0.75, 0.88, 1), "fountain": (0.6, 0.85, 1), "fire": (1, 0.55, 0.25)}[kind]; L_.location = F_.P(*p); sc.collection.objects.link(L_)
    sun.data.energy = 0.0; w.node_tree.nodes["Background"].inputs[1].default_value = 0.55
    shot("sky_hall.png", FN, (0, 3.5, 3.2), (0, 26, 5.0), 22)
    shot("sky_corridor.png", FN, (-17, 10, 2.6), (-60, 10, 2.4), 24)
    shot("sky_plaza.png", FN, (-78, -1.5, 5.0), (-93, 14, 1.2), 22)
    shot("sky_lord_room.png", FN, (-112, 4.5, 3.0), (-128, 11, 1.6), 22)
