"""곰곰이의 동굴(거대한 곰의 동지) — 사용자 그림 2장: 숲속 만화풍 동굴 입구 + 단면 설계도(입구 → 채석장 → 하강 → 종간 → 보스의 방, 0m → -50m).
  ① BearCaveMouth.fbx(로컬 — 원점 = 입구 바닥 가운데, 앞 = -Y): 둥근 돌무더기 아치(밝은 회갈색 + 짙은 얼룩) · 까만 입 · 둘레 덤불 · 앞 돌멩이
     → Unity 가 숲속 자리(SpawnPoints nature, 남동쪽 숲)에 세움
  ② BearCave.fbx(맵 좌표 — 하늘 z 520m 에서 아래로 내려가는 닫힌 실내):
     1 동굴 입구 방(x 0~14, 0m): 바위벽 · 위 틈으로 햇빛 · 풀·이끼 · 나무 계단으로 내려감
     2 채석장(x 22~54, -8m 턱 → -15m 바닥): 넓은 구덩이 · 나무 비계 · 레일 + 광차 · 도르래 · 등불 · 광석 바위 자리 많음
     3 하강 구역(x 54~80, -15 → -30m): 좁은 통로(폭 3.4m) + 긴 돌계단 · 등불
     4 종간 구역(x 80~112, -30 → -42m): 종유석·석순 · 계단식 청록 물웅덩이 + 작은 폭포(발광) · 나무 다리 · 가시 함정 자리
     5 보스의 방(x 124~160, -50m): 둥근 큰 방(반지름 16m) · 동심원 새김 바닥 · 둘레 횃불 · 벽의 거대한 곰 부조 · 곰곰이 잠자리(짚더미)
  표시: Mark_CaveArrive · Mark_CaveArriveLook · Mark_CaveExit · Mark_BearBoss · Mark_BearLook · Mark_CaveCenter_1..5 · Mark_CaveRock_* · Mark_Trap_* · Mark_CaveLamp_* · Mark_CaveTorch_* · Mark_Sky
  ③ OreRock.fbx — 캘 수 있는 광석 바위(동굴 · 산·숲 공용, World/MineRock)
실행: <bpy 파이썬> blender/build_bear_cave.py [--preview]"""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(__file__))
from lib import *
import bpy, bmesh
from mathutils import Vector, Matrix, noise
from meshkit import Frame, Builder
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "World"); PRE = os.path.join(ROOT, "previews")
reset_scene(); random.seed(11)
def M_(n, c, rough=0.9, metal=0.0): m = mat(n, c, rough=rough, metal=metal); m.diffuse_color = (*c, 1); return m
ROCK = M_("Cave_Rock", (0.5, 0.42, 0.36)); ROCKD = M_("Cave_RockDark", (0.32, 0.26, 0.22)); DIRT = M_("Cave_Dirt", (0.46, 0.34, 0.24), 1.0)
WOOD = M_("Cave_Wood", (0.45, 0.28, 0.14)); WOODD = M_("Cave_WoodDark", (0.3, 0.18, 0.09)); IRON = M_("Cave_Iron", (0.18, 0.17, 0.19), 0.45, 0.8)
MOSS = M_("Cave_Moss", (0.25, 0.42, 0.18), 1.0); GRASS = M_("Cave_Grass", (0.33, 0.55, 0.2), 1.0); STRAW = M_("Cave_Straw", (0.85, 0.7, 0.36), 1.0)
LANT = mat("Cave_LanternGlow", (1.0, 0.72, 0.36), emit=(1.0, 0.68, 0.3), emit_strength=6.0); FIRE = mat("Cave_FlameGlow", (1.0, 0.52, 0.16), emit=(1.0, 0.48, 0.12), emit_strength=8.0)
WATER = mat("Cave_WaterGlow", (0.25, 0.85, 0.85), emit=(0.2, 0.75, 0.8), emit_strength=1.8); SKYG = mat("Cave_SkyGlow", (0.85, 0.95, 0.75), emit=(0.9, 1.0, 0.8), emit_strength=4.0)
ORE_CU = M_("Cave_OreCopper", (0.85, 0.45, 0.2), 0.4, 0.6); ORE_AG = M_("Cave_OreSilver", (0.85, 0.87, 0.92), 0.25, 0.9); HONEY = M_("Cave_Honey", (1.0, 0.65, 0.1), 0.15)
DSTONE = mat("Cave_DolphinGlow", (0.3, 0.6, 1.0), emit=(0.3, 0.6, 1.0), emit_strength=1.5); CARVE = M_("Cave_Carve", (0.62, 0.52, 0.4), 0.85)
QUILT1 = M_("Cave_Quilt1", (0.82, 0.32, 0.28), 1.0); QUILT2 = M_("Cave_Quilt2", (0.96, 0.86, 0.62), 1.0); MATT = M_("Cave_Mattress", (0.95, 0.92, 0.85), 1.0); PILLOW = M_("Cave_Pillow", (1.0, 0.97, 0.9), 1.0)
STONE_M = M_("CaveMouth_Stone", (0.58, 0.52, 0.45), 0.95); STONE_P = M_("CaveMouth_Patch", (0.47, 0.43, 0.4), 0.95); DARK = M_("CaveMouth_Dark", (0.08, 0.08, 0.08), 1.0)
BUSH = M_("CaveMouth_Bush", (0.3, 0.58, 0.22), 1.0); BUSHD = M_("CaveMouth_BushDark", (0.2, 0.42, 0.15), 1.0)
MATS = [QUILT1, QUILT2, MATT, PILLOW, ROCK, ROCKD, DIRT, WOOD, WOODD, IRON, MOSS, GRASS, STRAW, LANT, FIRE, WATER, SKYG, ORE_CU, ORE_AG, HONEY, DSTONE, CARVE, STONE_M, STONE_P, DARK, BUSH, BUSHD]
def blob(b_, c, r, mi, seed=0, sub=2, amp=0.25, flat=0.0):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
    for v in bm.verts:
        n = noise.noise(v.co * 1.7 + Vector((seed * 0.37, seed * 0.11, 0))); v.co = v.co * (1 + amp * n)
        v.co = Vector((v.co.x * r[0], v.co.y * r[1], v.co.z * r[2] * (1 - flat * (v.co.z < 0))))
    bmesh.ops.transform(bm, matrix=Matrix.Translation(b_.f.P(*c)), verts=bm.verts[:])
    for f in bm.faces: f.material_index = b_.M(mi)
    b_.merge(bm)

# ══ ③ 광석 바위(로컬) ══════════════════════════════════════
rb = Builder(MATS, Frame(Vector((0, 0, 0)), (1, 0, 0), (0, 1, 0)))
blob(rb, (0, 0, 0.42), (0.85, 0.75, 0.55), "Cave_Rock", seed=3, amp=0.3)
for k, mi in enumerate(["Cave_OreCopper", "Cave_OreSilver", "Cave_OreCopper", "Cave_Honey", "Cave_DolphinGlow", "Cave_OreCopper"]):
    a = k * 1.1; rb.sphere((0.62 * math.cos(a), 0.52 * math.sin(a), 0.48 + 0.2 * math.sin(k * 2.3)), (0.13, 0.13, 0.1), mi, seg=6, rings=4)
orerock = rb.done("OreRock")
# ══ ① 동굴 입구(로컬, 앞 = -Y) ═══════════════════════════════
m_ = Builder(MATS, Frame(Vector((0, 0, 0)), (1, 0, 0), (0, 1, 0)))
ARCH = [(-3.4, 0.0, 1.2, 1.5), (-3.1, 0.0, 2.9, 1.3), (-2.3, 0.0, 4.3, 1.3), (-0.9, 0.0, 5.1, 1.4), (0.9, 0.0, 5.1, 1.4), (2.3, 0.0, 4.3, 1.3), (3.1, 0.0, 2.9, 1.3), (3.4, 0.0, 1.2, 1.5),
        (-4.3, 0.9, 0.9, 1.1), (4.3, 0.9, 0.9, 1.1), (0.0, 1.4, 5.6, 1.6), (-1.9, 1.2, 4.9, 1.4), (1.9, 1.2, 4.9, 1.4)]
for k, (x, y, z, r) in enumerate(ARCH):
    blob(m_, (x, y, z), (r * 1.05, r * 0.95, r), "CaveMouth_Stone", seed=k, sub=2, amp=0.12)
    for j in range(2): blob(m_, (x + random.uniform(-0.4, 0.4) * r, y - r * 0.75, z + random.uniform(-0.3, 0.4) * r), (r * 0.45, r * 0.22, r * 0.35), "CaveMouth_Patch", seed=k * 7 + j, sub=1, amp=0.2)
for (x, z, r) in ((-3.0, 0.4, 0.9), (3.0, 0.4, 0.9)): blob(m_, (x, -1.4, z), (r, r * 0.8, r * 0.75), "CaveMouth_Stone", seed=int(x * 10), amp=0.12)
bm = bmesh.new(); pts = [(-2.3, 0.0), (-2.4, 2.0), (-2.0, 3.4), (-1.0, 4.2), (0.0, 4.35), (1.0, 4.2), (2.0, 3.4), (2.4, 2.0), (2.3, 0.0)]   # 까만 입
vs = [bm.verts.new(m_.f.P(x, -0.35, z)) for x, z in pts]; bm.faces.new(vs).material_index = m_.M("CaveMouth_Dark"); m_.merge(bm)
m_.box(0, 1.5, 2.2, 4.8, 2.4, 4.6, "CaveMouth_Dark")
for k in range(26):                                                                                     # 덤불(뒤·옆)
    a = math.pi * (0.0 + k / 25.0); rr = random.uniform(5.2, 6.4)
    x, y = rr * math.cos(a), 1.4 + rr * 0.45 * math.sin(a); z = random.uniform(0.6, 1.0) + 3.6 * math.sin(a) ** 2
    blob(m_, (x, y, z), (1.4, 1.1, 1.2), "CaveMouth_Bush" if k % 2 else "CaveMouth_BushDark", seed=k + 40, sub=2, amp=0.35)
for s in (-1, 1): blob(m_, (s * 5.3, -0.6, 0.6), (1.1, 0.9, 0.8), "CaveMouth_Bush", seed=90 + s, amp=0.35)
mouth = m_.done("BearCaveMouth")
mc = Builder(MATS, Frame(Vector((0, 0, 0)), (1, 0, 0), (0, 1, 0)))
for s in (-1, 1): mc.box(s * 3.6, 0.3, 2.5, 2.2, 2.6, 5.0, "CaveMouth_Stone")
mc.box(0, 0.6, 5.4, 7.0, 3.0, 1.4, "CaveMouth_Stone"); mc.box(0, 2.0, 2.5, 5.0, 1.0, 5.0, "CaveMouth_Stone")
mouth_col = mc.done("BearCaveMouth_Collision")
mouth_mark = bpy.data.objects.new("Mark_CaveEnter", None); mouth_mark.location = (0, -1.2, 0.05); bpy.context.collection.objects.link(mouth_mark)

# ══ ② 동굴 내부(맵 좌표 하늘) ═══════════════════════════════
O = Vector((150.0, -250.0, 520.0))   # 하늘 높이(지형 레이 400m 보다 위 — MapPlaces.BlenderToWorld 가 동굴을 맞히지 않게)
F = Frame(O, (1, 0, 0), (0, 1, 0)); b = Builder(MATS, F)
PROF = [(0, 0), (14, 0), (22, -8), (30, -8), (36, -15), (54, -15), (80, -30), (88, -32), (90, -35), (98, -36), (100, -39), (112, -42), (124, -50), (162, -50)]
def zf(x):
    for (x0, z0), (x1, z1) in zip(PROF, PROF[1:]):
        if x <= x1: return z0 + (z1 - z0) * (x - x0) / (x1 - x0)
    return PROF[-1][1]
def halfw(x):
    if x < 14: return 5.5
    if x < 22: return 2.4
    if x < 54: return 12.0 if x > 30 else 6.0
    if x < 80: return 1.7
    if x < 112: return 8.5
    if x < 124: return 1.6
    return 16.5 if 126 < x < 160 else 4.0
def boss_hw(x):                                                                                        # 둥근 보스 방
    cx, R = 143.0, 16.5; d = abs(x - cx); return math.sqrt(max(0.0, R * R - d * d)) if d < R else 2.0
def hw(x): return max(boss_hw(x), 1.6) if x >= 124 else halfw(x)
HEIGHT = lambda x: 7.0 if x < 14 else 3.6 if x < 22 else 12.0 if x < 54 else 4.2 if x < 80 else 13.0 if x < 112 else 4.0 if x < 124 else 15.0
# 바닥(흙 띠 — 보이는 바닥 + 충돌)
XS = [x * 0.5 for x in range(0, 325)]
fb = bmesh.new(); rows = []
for x in XS:
    w_ = hw(x) + 0.6; z = zf(x); rows.append([fb.verts.new(F.P(x, -w_, z)), fb.verts.new(F.P(x, 0.0, z)), fb.verts.new(F.P(x, w_, z))])
for i in range(len(rows) - 1):
    for j in range(2):
        f = fb.faces.new((rows[i][j], rows[i + 1][j], rows[i + 1][j + 1], rows[i][j + 1]))
        x = XS[i]; f.material_index = MATS.index(GRASS if x < 12 else DIRT if x < 54 or x >= 124 else ROCKD)
fb_me = bpy.data.meshes.new("CaveFloor"); fb.to_mesh(fb_me); fb.free(); floor = bpy.data.objects.new("BearCave_Floor", fb_me); bpy.context.collection.objects.link(floor)
for m in MATS: fb_me.materials.append(m)
# 벽·천장 바위(구역 폭·높이 따라)
for k, x in enumerate([x * 1.4 for x in range(0, 116)]):
    w_, h_, z = hw(x), HEIGHT(x), zf(x)
    for s in (-1, 1): blob(b, (x, s * (w_ + 1.2), z + h_ * 0.45), (1.6, 1.4, h_ * 0.62), "Cave_Rock" if k % 3 else "Cave_RockDark", seed=k * 2 + (s > 0), amp=0.3)
    blob(b, (x, random.uniform(-w_ * 0.4, w_ * 0.4), z + h_ + 1.0), (1.8, w_ + 1.6, 1.6), "Cave_RockDark" if k % 2 else "Cave_Rock", seed=k + 500, amp=0.3)
for xe in (-1.5, 163.5): blob(b, (xe, 0, zf(max(0, min(162, xe))) + 6), (2.0, 18, 10), "Cave_Rock", seed=int(xe) + 900, amp=0.2)
# 구역이 바뀌는 곳(폭·천장 높이가 갑자기 달라짐)의 막음벽 — 하늘이 보이거나 밖으로 걸어 나가지 않게(보이는 바위 + 아래 충돌 상자)
SEAMS = [14, 22, 30, 54, 80, 112, 124]
def seam_parts(x):
    wa, wb, ha, hb = hw(x - 0.3), hw(x + 0.3), HEIGHT(x - 0.3), HEIGHT(x + 0.3); z = zf(x)
    w0, w1, h0, h1 = min(wa, wb), max(wa, wb) + 2.0, min(ha, hb), max(ha, hb) + 2.0
    parts = [(x, s_ * (w0 + w1) / 2, z + h1 / 2 - 0.5, 1.2, w1 - w0, h1 + 1.0) for s_ in (-1, 1)]
    if h1 - h0 > 2.1: parts.append((x, 0.0, z + (h0 + h1) / 2, 1.2, 2 * w1, h1 - h0))
    return parts
for k, x in enumerate(SEAMS):
    for (px, py, pz, sx, sy, sz) in seam_parts(x):
        ny, nz = max(1, int(sy / 2.4)), max(1, int(sz / 2.4))
        for i in range(ny):
            for j in range(nz):
                yy = py - sy / 2 + (i + 0.5) * sy / ny; zz = pz - sz / 2 + (j + 0.5) * sz / nz
                blob(b, (px, yy, zz), (1.3, sy / ny * 0.75 + 0.5, sz / nz * 0.75 + 0.5), "Cave_Rock" if (i + j) % 2 else "Cave_RockDark", seed=k * 97 + i * 7 + j, amp=0.25)
# 1 입구 방: 위 틈 햇빛 · 풀 · 이끼 · 나무 계단
b.box(5.0, 0, 7.6, 4.0, 2.4, 0.1, "Cave_SkyGlow")
for k in range(14): blob(b, (random.uniform(1, 13), random.uniform(-4.5, 4.5), 0.05), (0.5, 0.5, 0.18), "Cave_Moss" if k % 2 else "Cave_Grass", seed=k + 700, sub=1)
for i in range(16):
    x = 14.2 + i * 0.5; b.box(x + 0.25, 0, zf(x + 0.25) + 0.05, 0.48, 3.8, 0.12, "Cave_Wood")
for s in (-1, 1): b.tube([(14, s * 2.1, 1.0), (22, s * 2.1, -7.0)], 0.06, "Cave_WoodDark", sides=5)
# 2 채석장: 턱 · 비계 · 레일 · 광차 · 도르래 · 등불
for x in range(24, 54, 4):
    for y in (-8.5, 8.5): b.box(x, y, -11.5, 0.3, 0.3, 7.0, "Cave_Wood")
b.box(39, -8.5, -8.1, 30, 2.4, 0.2, "Cave_Wood"); b.box(39, 8.5, -8.1, 30, 2.4, 0.2, "Cave_Wood")
for x in range(24, 54, 1): b.box(x, -9.6, -7.5, 0.07, 0.07, 1.0, "Cave_WoodDark"); b.box(x, 9.6, -7.5, 0.07, 0.07, 1.0, "Cave_WoodDark")
for s in (-0.5, 0.5): b.box(45, 3.0 + s, -14.9, 18, 0.1, 0.12, "Cave_Iron")
for x in range(37, 54): b.box(x, 3.0, -14.95, 0.3, 1.5, 0.08, "Cave_WoodDark")
for cx in (41.0, 49.0):
    b.box(cx, 3.0, -14.25, 1.7, 1.1, 0.9, "Cave_Wood")
    for k in range(6): blob(b, (cx - 0.5 + 0.35 * (k % 3), 2.8 + 0.4 * (k // 3), -13.75), (0.28, 0.28, 0.2), "Cave_OreCopper" if k % 3 == 1 else "Cave_Rock", seed=k + int(cx), sub=1)
for dx in (-1, 1):
    for dy in (-1, 1): b.box(33 + dx, -4 + dy, -10.5, 0.3, 0.3, 9.0, "Cave_WoodDark")
b.box(31, -4, -6.0, 5, 0.3, 0.3, "Cave_Wood"); b.tube([(29, -4, -6.1), (29, -4, -10)], 0.05, "Cave_Iron", sides=5); b.cyl((29, -4, -11), (29, -4, -10.1), 0.5, "Cave_Wood", r1=0.65, seg=12)
LAMPS = [(6, -4.5, 2.5), (12, 4.5, 2.5), (26, -6, -12.5), (34, 7.5, -12.5), (44, -9, -12.5), (52, 6, -12.5), (60, 1.4, zf(60) + 2.2), (68, -1.4, zf(68) + 2.2), (76, 1.4, zf(76) + 2.2),
         (84, -7, zf(84) + 2.5), (96, -7.5, zf(96) + 2.5), (108, -7, zf(108) + 2.5), (118, 1.3, zf(118) + 2.0)]
for (lx, ly, lz) in LAMPS:
    b.box(lx, ly, lz + 0.3, 0.08, 0.08, 0.5, "Cave_Iron"); b.box(lx, ly, lz, 0.3, 0.3, 0.4, "Cave_LanternGlow"); b.box(lx, ly, lz + 0.22, 0.36, 0.36, 0.06, "Cave_Iron")
# 3 하강 구역: 돌계단 + 받침목
for i in range(52):
    x = 54 + i * 0.5; b.box(x + 0.25, 0, zf(x + 0.25) + 0.02, 0.5, 3.2, 0.12, "Cave_RockDark")
for x in range(56, 80, 3):
    for s in (-1, 1): b.box(x, s * 1.6, zf(x) + 2.0, 0.25, 0.25, 4.0, "Cave_WoodDark")
    b.box(x, 0, zf(x) + 4.0, 0.25, 3.4, 0.25, "Cave_WoodDark")
# 4 종간 구역: 종유석·석순 · 청록 물웅덩이(계단식) + 폭포 · 나무 다리 · 함정 자리
for k in range(46):
    x = random.uniform(81, 111); y = random.uniform(-8, 8); top = zf(x) + HEIGHT(x)
    L_ = random.uniform(1.0, 4.0); b.cyl((x, y, top), (x, y, top - L_), random.uniform(0.25, 0.55), "Cave_Rock", r1=0.02, seg=7)
    if k % 2 == 0 and y < 0:
        L2 = random.uniform(0.6, 2.2); b.cyl((x + 0.6, y, zf(x)), (x + 0.6, y, zf(x) + L2), random.uniform(0.3, 0.6), "Cave_RockDark", r1=0.03, seg=7)
for (x0, x1, zt) in ((82, 90, -31.0), (90, 100, -35.4), (100, 111, -39.6)):
    b.box((x0 + x1) / 2, 4.6, zt - 0.4, x1 - x0, 7.0, 0.15, "Cave_WaterGlow")
    b.box((x0 + x1) / 2, 1.0, zt - 0.2, x1 - x0, 0.6, 0.8, "Cave_Rock")
for xf in (90.0, 100.0): b.box(xf, 4.6, zf(xf) - 1.0, 0.25, 6.6, 3.2, "Cave_WaterGlow")
for x0 in (86.0, 96.0, 106.0):
    b.box(x0, 4.6, zf(x0) + 0.25, 1.6, 7.6, 0.18, "Cave_Wood")
    for s in (-1, 1): b.box(x0 + s * 0.75, 4.6, zf(x0) + 0.75, 0.08, 7.6, 0.08, "Cave_WoodDark")
TRAPS = [(85.0, -3.5), (93.0, -4.0), (103.5, -3.5), (109.0, -4.5)]
for (tx, ty) in TRAPS:
    b.box(tx, ty, zf(tx) + 0.02, 1.4, 1.4, 0.05, "Cave_Iron")
    for k in range(9): b.box(tx - 0.45 + 0.45 * (k % 3), ty - 0.45 + 0.45 * (k // 3), zf(tx) + 0.05, 0.12, 0.12, 0.06, "Cave_RockDark")
# 5 보스의 방: 동심원 바닥 · 횃불 · 곰 부조 · 짚더미
BX, BZ = 143.0, -50.0
for r_, w_ in ((3.0, 0.15), (6.5, 0.18), (10.0, 0.2), (13.5, 0.22)): b.torus((BX, 0, BZ + 0.03), r_, w_, "Cave_Carve", seg=64, sides=4)
for k in range(12):
    a = k * math.pi / 6; b.box(BX + 8.2 * math.cos(a), 8.2 * math.sin(a), BZ + 0.04, 2.6, 0.18, 0.04, "Cave_Carve", rot=a)
TORCH = []
for k in range(10):
    a = math.pi * 2 * k / 10 + 0.3; tx, ty = BX + 15.0 * math.cos(a), 15.0 * math.sin(a)
    if abs(ty) < 2.5 and tx < BX: continue
    b.cyl((tx, ty, BZ), (tx, ty, BZ + 2.2), 0.12, "Cave_WoodDark", seg=8); b.cyl((tx, ty, BZ + 2.2), (tx, ty, BZ + 2.5), 0.2, "Cave_Iron", r1=0.26, seg=8)
    b.sphere((tx, ty, BZ + 2.75), (0.2, 0.2, 0.36), "Cave_FlameGlow", seg=10, rings=6); TORCH.append((tx, ty, BZ + 2.8))
GX = BX + 16.0                                                                                          # 벽의 거대한 곰 부조
blob(b, (GX, 0, BZ + 5.5), (1.2, 4.2, 4.6), "Cave_Carve", seed=31, amp=0.08)
blob(b, (GX - 0.6, 0, BZ + 10.6), (1.2, 3.0, 2.6), "Cave_Carve", seed=32, amp=0.08)
for s in (-1, 1):
    blob(b, (GX - 0.6, s * 2.4, BZ + 12.8), (0.8, 0.9, 0.9), "Cave_Carve", seed=33 + s, amp=0.08)
    blob(b, (GX - 1.4, s * 1.1, BZ + 10.9), (0.3, 0.3, 0.3), "Cave_RockDark", seed=36 + s, sub=1, amp=0.05)
    blob(b, (GX - 1.0, s * 3.6, BZ + 3.0), (1.2, 1.1, 2.4), "Cave_Carve", seed=38 + s, amp=0.1)
blob(b, (GX - 1.6, 0, BZ + 9.6), (0.7, 1.2, 0.7), "Cave_RockDark", seed=40, amp=0.05)
# 곰곰이의 큰 침대(사용자 요청: 짚더미 대신 큰 침대 + 이불) — 길이 6m(x) · 폭 4.4m · 매트리스 윗면 BZ+0.9 · 베개 = 벽(+x) 쪽
BED0, BED1, BEDW, BEDTOP = BX + 4.9, BX + 11.0, 2.2, BZ + 0.9
for (lx, ly) in ((BED0 + 0.2, -BEDW + 0.2), (BED0 + 0.2, BEDW - 0.2), (BED1 - 0.2, -BEDW + 0.2), (BED1 - 0.2, BEDW - 0.2)): b.box(lx, ly, BZ + 0.25, 0.35, 0.35, 0.5, "Cave_WoodDark")
b.box((BED0 + BED1) / 2, 0, BZ + 0.45, BED1 - BED0, 2 * BEDW, 0.3, "Cave_Wood")                                  # 침대 틀
blob(b, ((BED0 + BED1) / 2, 0, BZ + 0.72), ((BED1 - BED0) / 2 - 0.05, BEDW - 0.08, 0.22), "Cave_Mattress", seed=801, amp=0.04)   # 매트리스
b.box(BED1 + 0.15, 0, BZ + 1.3, 0.3, 2 * BEDW + 0.3, 2.6, "Cave_Wood"); b.box(BED1 + 0.15, 0, BZ + 2.65, 0.4, 2 * BEDW + 0.5, 0.18, "Cave_WoodDark")   # 머리판
for s_ in (-1, 1): b.cyl((BED1 + 0.15, s_ * 1.5, BZ + 2.7), (BED1 + 0.15, s_ * 1.5, BZ + 2.71), 0.01, "Cave_Wood"); blob(b, (BED1 + 0.15, s_ * 1.45, BZ + 3.05), (0.22, 0.62, 0.62), "Cave_Wood", seed=802 + s_, amp=0.02)   # 곰 귀 모양 장식
blob(b, (BED1 + 0.15, 0, BZ + 2.2), (0.24, 0.9, 0.75), "Cave_WoodDark", seed=805, amp=0.02); blob(b, (BED1 - 0.02, 0, BZ + 2.0), (0.12, 0.35, 0.25), "Cave_Mattress", seed=806, amp=0.02)   # 머리판의 곰 얼굴 부조
b.box(BED0 - 0.12, 0, BZ + 0.9, 0.25, 2 * BEDW + 0.2, 1.2, "Cave_Wood")                                             # 발판
blob(b, (BED1 - 0.75, 0, BEDTOP + 0.2), (0.6, 1.4, 0.24), "Cave_Pillow", seed=807, amp=0.06)                        # 큰 베개
# 이불(덮음 = 몸 모양으로 불룩 · 걷어참 = 발치에 둘둘) — Unity 가 잘 때 / 깼을 때 바꿔 보여 줌
BUMPX = BED1 - 2.75
def quilt(name, on):
    bm = bmesh.new(); NX, NY = 22, 18; x0, x1 = BED0 - 0.1, BED1 - 2.0
    rows = []
    for i in range(NX + 1):
        r_ = []
        for j in range(NY + 1):
            x = x0 + (x1 - x0) * i / NX; y = -(BEDW + 0.35) + 2 * (BEDW + 0.35) * j / NY
            z = BEDTOP + 0.28 + (0.85 * math.exp(-((x - BUMPX) / 1.25) ** 2 - (y / 0.95) ** 2) + 0.06 * math.sin(x * 3 + y * 2) if on else 0.0)
            if abs(y) > BEDW - 0.1: z = BEDTOP + 0.28 - (abs(y) - (BEDW - 0.1)) * 1.6
            if not on: z = BEDTOP + 0.05 if abs(y) <= BEDW - 0.1 else z
            r_.append(bm.verts.new(F.P(x, y, z)))
        rows.append(r_)
    for i in range(NX):
        for j in range(NY):
            f_ = bm.faces.new((rows[i][j], rows[i + 1][j], rows[i + 1][j + 1], rows[i][j + 1])); f_.material_index = MATS.index(QUILT1 if (i // 3 + j // 3) % 2 else QUILT2)
    if not on:                                                                                         # 걷어차서 발치에 둘둘 말린 이불
        bm.free(); tmp = Builder(MATS, F)
        tmp.cyl((BED0 + 0.9, -BEDW + 0.05, BEDTOP + 0.35), (BED0 + 0.9, BEDW - 0.05, BEDTOP + 0.35), 0.42, "Cave_Quilt1", seg=14)
        for y in (-1.2, 0.0, 1.2): tmp.torus((BED0 + 0.9, y, BEDTOP + 0.35), 0.43, 0.06, "Cave_Quilt2", axis=(0, 1, 0), seg=16, sides=5)
        o = tmp.done(name); return o
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    for m in MATS: me.materials.append(m)
    return o
for k in range(20):
    x = random.uniform(128, 158); y = random.uniform(-12, 12)
    if math.hypot(x - BX, y) > 14: continue
    b.cyl((x, y, BZ + 15), (x, y, BZ + 15 - random.uniform(1.5, 4.5)), random.uniform(0.3, 0.7), "Cave_Rock", r1=0.03, seg=7)
# 광석 바위 자리 · 함정 · 표시
ROCKS = [(26, -4), (28, 3), (38, -6), (40, 7), (45, -3), (47, 9), (51, -7), (52, 5), (83, -6), (92, -6.5), (99, -2.5), (104, -6.5), (110, -1.5), (132, -10), (155, 9)]
cave = b.done("BearCave")
blanket_on = quilt("BearCave_BlanketOn", True); blanket_off = quilt("BearCave_BlanketOff", False)
c = Builder(MATS, F)
for x in [x * 2.0 for x in range(0, 82)]:
    w_, h_, z = hw(x), HEIGHT(x), zf(x)
    for s in (-1, 1): c.box(x, s * (w_ + 0.9), z + h_ / 2, 2.2, 1.0, h_ + 4, "Cave_Rock")
    c.box(x, 0, z + h_ + 0.5, 2.2, w_ * 2 + 3, 1.0, "Cave_Rock")
c.box((BED0 + BED1) / 2 + 0.1, 0, BZ + 0.9, BED1 - BED0 + 0.6, 2 * BEDW + 0.2, 1.8, "Cave_Rock")   # 침대(못 지나감)
c.box(-0.8, 0, 3.5, 1.0, 14, 9, "Cave_Rock"); c.box(162.8, 0, -45, 1.0, 36, 16, "Cave_Rock")
for (x0, x1, zt) in ((82, 90, -31.0), (90, 100, -35.4), (100, 111, -39.6)): c.box((x0 + x1) / 2, 1.0, zt, x1 - x0, 0.6, 1.2, "Cave_Rock")
for x in SEAMS:
    for (px, py, pz, sx, sy, sz) in seam_parts(x): c.box(px, py, pz, sx, sy, sz, "Cave_Rock")   # 물웅덩이 둑(빠지지 않게)
cave_col = c.done("BearCave_Collision")
marks = []
def mark(n, p): e = bpy.data.objects.new(n, None); e.location = p; bpy.context.collection.objects.link(e); marks.append(e)
mark("Mark_CaveArrive", F.P(3.0, 0, 0.06)); mark("Mark_CaveArriveLook", F.P(12, 0, 0.06)); mark("Mark_CaveExit", F.P(1.4, 0, 0.06)); mark("Mark_Sky", F.P(5.0, 0, 6.5))
mark("Mark_BearBoss", F.P(BED0 - 1.9, 0, BZ + 0.1)); mark("Mark_BearBed", F.P(BUMPX, 0, BEDTOP)); mark("Mark_BearPillow", F.P(BED1 - 0.8, 0, BEDTOP)); mark("Mark_BearLook", F.P(BX - 10, 0, BZ + 0.1))
for i, x in enumerate((7, 40, 67, 96, 143)): mark(f"Mark_CaveCenter_{i + 1}", F.P(x, 0, zf(x) + 0.06))
for i, (rx, ry) in enumerate(ROCKS): mark(f"Mark_CaveRock_{i + 1}", F.P(rx, ry, zf(rx) + 0.02))
for i, (tx, ty) in enumerate(TRAPS): mark(f"Mark_Trap_{i + 1}", F.P(tx, ty, zf(tx) + 0.05))
for i, (lx, ly, lz) in enumerate(LAMPS): mark(f"Mark_CaveLamp_{i + 1}", F.P(lx, ly, lz))
for i, p in enumerate(TORCH): mark(f"Mark_CaveTorch_{i + 1}", F.P(*p))
os.makedirs(OUT, exist_ok=True)
def export(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    p = os.path.join(OUT, name + ".fbx"); bpy.ops.export_scene.fbx(filepath=p, use_selection=True, object_types={"MESH", "EMPTY"}, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE")
    print("EXPORTED", name, f"{os.path.getsize(p) / 1e6:.2f} MB")
for o in (orerock, mouth, cave, floor): box_uv_mats(o, REAL_TILES)                      # 사실적 질감용 UV
export([orerock], "OreRock"); export([mouth, mouth_col, mouth_mark], "BearCaveMouth"); export([cave, floor, cave_col, blanket_on, blanket_off] + marks, "BearCave")
print("faces", len(cave.data.polygons))
if "--preview" in sys.argv:
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 28; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "AgX"
    sc.render.resolution_x, sc.render.resolution_y = 1000, 600
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam
    def shot(n, loc, tgt, lens=22): cam.location = loc; cam.data.lens = lens; cam.rotation_euler = (tgt - loc).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = os.path.join(PRE, n); bpy.ops.render.render(write_still=True)
    # 입구(따로 — 낮 하늘)
    for o in (cave, floor, cave_col, orerock, mouth_col, blanket_on, blanket_off) + tuple(marks): o.hide_render = True
    w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.85, 0.95, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1.0; sc.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3.0; sun.rotation_euler = (0.8, 0.2, 0.5); sc.collection.objects.link(sun)
    gp = bpy.data.objects.new("G", bpy.data.meshes.new("G")); bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=30); bm.to_mesh(gp.data); gp.data.materials.append(GRASS); sc.collection.objects.link(gp)
    shot("bear_cave_mouth.png", Vector((5, -15, 4.5)), Vector((0, 0, 2.5)), 35)
    gp.hide_render = True; mouth.hide_render = True; sun.hide_render = True
    cave.hide_render = False; floor.hide_render = False; blanket_on.hide_render = False
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.03
    def pl(p, e, cc): L = bpy.data.objects.new("L", bpy.data.lights.new("L", "POINT")); L.data.energy = e; L.data.color = cc; L.location = p; sc.collection.objects.link(L)
    for (lx, ly, lz) in LAMPS: pl(F.P(lx, ly - 0.5, lz), 500, (1, 0.7, 0.38))
    for p in TORCH: pl(F.P(*p), 700, (1, 0.55, 0.25))
    for (x0, x1, zt) in ((82, 90, -31.0), (90, 100, -35.4), (100, 111, -39.6)): pl(F.P((x0 + x1) / 2, 4.6, zt + 1.0), 500, (0.3, 0.9, 0.9))
    pl(F.P(5, 0, 6.0), 2500, (0.95, 1, 0.85)); pl(F.P(BX, 0, BZ + 8), 3000, (1, 0.6, 0.3))
    for (rx, ry) in ROCKS:
        cp_ = orerock.copy(); cp_.location = F.P(rx, ry, zf(rx) + 0.02); bpy.context.collection.objects.link(cp_); cp_.hide_render = False
    with bpy.data.libraries.load(os.path.join(ROOT, "exports", "SleepyBear.blend")) as (src, dst): dst.objects = [n for n in src.objects if n in ("SleepyBear", "BearRig")]
    for o in dst.objects:
        if o is None: continue
        sc.collection.objects.link(o)
        if o.type == "ARMATURE": o.location = F.P(BED1 - 0.8 - 2.2, 0.0, BEDTOP + 0.5); o.rotation_euler = (math.radians(-90), 0, math.radians(-90)); o.scale = (1.7, 1.7, 1.7)
    pl(F.P(BX + 3.5, -2.5, BZ + 4.0), 600, (1, 0.8, 0.55)); pl(F.P(36, 0, -4.0), 2500, (1, 0.75, 0.45))
    shot("bear_cave_quarry.png", F.P(30.5, -2.5, -5.0), F.P(46, 3, -14.5))
    shot("bear_cave_pools.png", F.P(82, -6.5, -28.0), F.P(104, 4, -38.0))
    shot("bear_cave_boss.png", F.P(132, -3.5, -46.0), F.P(149, 0.5, -49.0))
    shot("bear_cave_bed.png", F.P(BED0 - 1.0, -4.5, BZ + 3.6), F.P(BED1 - 2.0, 0, BEDTOP + 0.3), 28)
