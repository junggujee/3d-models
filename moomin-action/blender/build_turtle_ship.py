"""고래바다왕국의 전투 함선 — 거북선(사용자 그림 2장: 거북선 옆모습 + 뱃머리 = 파란 고래 인형 머리).
로컬 좌표(원점 = 배 가운데 해수면, 앞 = -Y → Unity +Z, 위 = +Z). 길이 44m · 폭 18m · 갑판 3.0m.
  TurtleShip_Hull      : 배 몸통(직접 만든 면 — 바깥쪽 방향을 면마다 맞춤)
  TurtleShip_Body      : 갑판 · 뱃전 · 창 · 포구 · 노 24 · 돛대 2 + 대나무 살 돛 · 검은 깃발 · 고래 머리(뱃머리) · 고래 꼬리(고물) · 격투장(갑판 가운데)
  TurtleShip_ShellL/R  : 등딱지 두 쪽(가시 · 육각 판) — 원점 = 뱃전 위 경첩선(배 길이 방향) → Unity 가 앞뒤 축으로 돌리면 바깥으로 열림(L 은 -, R 은 + 방향, 약 115°)
  TurtleShip_Collision : 갑판 · 뱃전 벽(못 떨어지게) · 몸통
  표시: Mark_ArenaCenter · Mark_BossSpawn · Mark_PlayerArrive · Mark_HingeL/R · Mark_Bow · Mark_Stern
실행: <bpy 파이썬> blender/build_turtle_ship.py [--preview]   → Resources/World/TurtleShip.fbx · exports/TurtleShip.blend · previews/turtle_ship_*.png"""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(__file__))
from lib import *
import bpy, bmesh
from mathutils import Vector, Matrix, noise
from meshkit import Frame, Builder
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "World"); PRE = os.path.join(ROOT, "previews")
reset_scene(); random.seed(5)
def M_(n, c, rough=0.8, metal=0.0): m = mat(n, c, rough=rough, metal=metal); m.diffuse_color = (*c, 1); return m
WOOD = M_("Ship_Wood", (0.62, 0.38, 0.2)); WOODL = M_("Ship_WoodLight", (0.76, 0.52, 0.3)); WOODD = M_("Ship_WoodDark", (0.36, 0.2, 0.1)); KEEL = M_("Ship_Keel", (0.25, 0.14, 0.08))
SHELL = M_("Ship_Shell", (0.09, 0.1, 0.1), 0.7); SHELL2 = M_("Ship_Shell2", (0.14, 0.16, 0.15), 0.7); SPIKE = M_("Ship_Spike", (0.33, 0.24, 0.16), 0.5, 0.3)
HOLE = M_("Ship_Hole", (0.06, 0.04, 0.03), 1.0); SAIL = M_("Ship_Sail", (0.9, 0.82, 0.62), 1.0); BATTEN = M_("Ship_Batten", (0.42, 0.3, 0.18)); FLAG = M_("Ship_Flag", (0.12, 0.14, 0.13), 1.0)
BLUE = M_("Whale_Blue", (0.04, 0.25, 0.72), 0.9); WHITE = M_("Whale_White", (0.96, 0.95, 0.9), 0.9); PINK = M_("Whale_Pink", (0.95, 0.45, 0.5), 0.8); INK = M_("Whale_Ink", (0.04, 0.04, 0.05), 0.5)
PLANK = M_("Arena_Plank", (0.82, 0.62, 0.4)); RING = M_("Arena_Ring", (0.92, 0.78, 0.5)); ROPE = M_("Arena_Rope", (0.85, 0.72, 0.5), 1.0)
TORCH = mat("Ship_TorchGlow", (1.0, 0.6, 0.25), emit=(1.0, 0.55, 0.2), emit_strength=8.0)
MATS = [WOOD, WOODL, WOODD, KEEL, SHELL, SHELL2, SPIKE, HOLE, SAIL, BATTEN, FLAG, BLUE, WHITE, PINK, INK, PLANK, RING, ROPE, TORCH]
MI = {m.name: i for i, m in enumerate(MATS)}
F = Frame(Vector((0, 0, 0)), (1, 0, 0), (0, 1, 0))
def lerp_table(tab, y):
    if y <= tab[0][0]: return tab[0][1]
    for (y0, v0), (y1, v1) in zip(tab, tab[1:]):
        if y <= y1: t = (y - y0) / (y1 - y0); t = t * t * (3 - 2 * t); return v0 + (v1 - v0) * t
    return tab[-1][1]
HW = [(-22, 5.6), (-19, 8.0), (-10, 9.0), (6, 9.0), (14, 7.6), (19, 4.5), (22, 1.6)]
TOP = [(-22, 5.2), (-16, 4.5), (-6, 4.4), (8, 4.4), (16, 5.0), (22, 7.2)]          # 뱃전 위(고물은 위로 휨)
KB = [(-22, -0.6), (-16, -2.2), (0, -2.6), (14, -2.2), (22, -0.2)]
hw = lambda y: lerp_table(HW, y); top = lambda y: lerp_table(TOP, y); kb = lambda y: lerp_table(KB, y)
DECK = 3.0; Y0, Y1 = -22.0, 22.0

def oriented(bm, vs, out_ref, mi):
    """면을 만들고 out_ref(바깥 기준점 → 면) 쪽을 향하게 방향을 맞춤."""
    f = bm.faces.new(vs); f.normal_update()
    c = f.calc_center_median()
    if f.normal.dot(c - out_ref) < 0: f.normal_flip()
    f.material_index = mi; return f
def obj_from(bm, name):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    for m in MATS: me.materials.append(m)
    return o

# ══ 배 몸통(로프트) ═══════════════════════════════════════════
def section(y):
    w, k, t = hw(y), kb(y), top(y)
    half = [(0.0, k), (0.4 * w, k * 0.94), (0.72 * w, k * 0.62), (0.93 * w, k * 0.12), (w, 1.0), (w * 1.02, 2.2), (w * 1.03, t)]
    return [(-x, z) for x, z in reversed(half[1:])] + half
YS = [Y0 + i * 0.5 for i in range(int((Y1 - Y0) / 0.5) + 1)]
bm = bmesh.new(); rings = [[bm.verts.new((x, y, z)) for x, z in section(y)] for y in YS]
for i in range(len(YS) - 1):
    for k in range(len(rings[i]) - 1):
        a, b_, c, d = rings[i][k], rings[i][k + 1], rings[i + 1][k + 1], rings[i + 1][k]
        zc = (a.co.z + c.co.z) / 2; mi = MI["Ship_Keel"] if zc < -0.2 else MI["Ship_WoodDark"] if zc < 0.9 else MI["Ship_Wood"] if zc < 2.3 else MI["Ship_WoodLight"]
        oriented(bm, (a, b_, c, d), Vector((0, (YS[i] + YS[i + 1]) / 2, 1.2)), mi)
for idx, out in ((0, Vector((0, 50, 1))), (-1, Vector((0, -50, 1)))):                    # 앞·뒤 막음(바깥 = 배 밖)
    r_ = rings[idx]; oriented(bm, r_, Vector((0, YS[idx] - (out.y > 0 and 1 or -1) * 0, 1)) + (Vector((0, -1, 0)) if idx == 0 else Vector((0, 1, 0))) * -1, MI["Ship_WoodDark"])
hull = obj_from(bm, "TurtleShip_Hull")
# 앞·뒤 막음 방향 다시 확인(배 밖을 향하게)
bm = bmesh.new(); bm.from_mesh(hull.data); bm.faces.ensure_lookup_table()
for f in bm.faces:
    c = f.calc_center_median()
    if len(f.verts) > 4 and f.normal.dot(Vector((0, 1 if c.y > 0 else -1, 0))) < 0: f.normal_flip()
bm.to_mesh(hull.data); bm.free()

# ══ 갑판(위를 보는 면) ══════════════════════════════════════
bm = bmesh.new(); prev = None
for y in YS[2:-2]:
    w = hw(y) * 1.02 - 0.35; row = [bm.verts.new((-w, y, DECK)), bm.verts.new((0, y, DECK)), bm.verts.new((w, y, DECK))]
    if prev:
        for j in range(2): oriented(bm, (prev[j], prev[j + 1], row[j + 1], row[j]), Vector((0, y, DECK - 5)), MI["Ship_WoodLight"] if int(y) % 2 else MI["Ship_Wood"])
    prev = row
deck = obj_from(bm, "TurtleShip_Deck")

# ══ 몸통 소품(닫힌 도형 — Builder) ═══════════════════════════
b = Builder(MATS, F)
for y in [Y0 + 1 + i * 0.9 for i in range(int((Y1 - Y0 - 2) / 0.9))]:                    # 안쪽 뱃전 벽(갑판 → 뱃전 위)
    for s in (-1, 1):
        w = hw(y) * 1.02 - 0.2; w2 = hw(y + 0.9) * 1.02 - 0.2; ang = math.atan2((w2 - w) * s, 0.9)
        h_ = top(y + 0.45) - DECK; b.box(s * (w + w2) / 2, y + 0.45, DECK + h_ / 2, 0.3, 0.95, h_, "Ship_Wood", rot=-ang)
        b.box(s * ((w + w2) / 2 + 0.05), y + 0.45, top(y + 0.45) + 0.08, 0.55, 0.95, 0.16, "Ship_WoodDark", rot=-ang)   # 뱃전 난간
for s in (-1, 1):                                                                          # 바깥 장식: 창 띠 · 둥근 포구 · 노
    for y in range(-17, 17, 3):
        w = hw(y) * 1.03; b.box(s * (w + 0.06), y, 3.6, 0.12, 1.9, 1.0, "Ship_WoodDark"); b.box(s * (w + 0.1), y, 3.6, 0.1, 1.4, 0.65, "Ship_Hole")
    for y in range(-18, 19, 2):
        w = hw(y) * 1.025; b.cyl((s * (w - 0.1), y, 1.75), (s * (w + 0.12), y, 1.75), 0.26, "Ship_Hole", seg=10); b.torus((s * (w + 0.12), y, 1.75), 0.3, 0.06, "Ship_WoodDark", axis=(1, 0, 0), seg=14, sides=5)
    for y in [-16 + i * 2.8 for i in range(12)]:
        w = hw(y) * 1.025; b.cyl((s * (w - 0.5), y, 1.75), (s * (w + 5.2), y - 0.8, -1.4), 0.09, "Ship_WoodL" if False else "Ship_Wood", seg=6)
        b.box(s * (w + 5.0), y - 0.75, -1.25, 0.12, 0.55, 1.1, "Ship_Wood", rot=0.0)
    b.box(s * (hw(0) * 1.03 + 0.05), 0, 2.45, 0.12, 36, 0.18, "Ship_WoodDark")            # 띠
# 돛대 2 + 대나무 살 돛 + 검은 깃발
def mast(y, h, sw, sh):
    b.cyl((0, y, DECK), (0, y, DECK + h), 0.32, "Ship_WoodDark", r1=0.22, seg=12)
    z0 = DECK + h - sh - 1.0
    bm_ = bmesh.new(); pts = [(-sw / 2, z0), (sw / 2, z0), (sw / 2 * 0.85, z0 + sh), (-sw / 2 * 0.95, z0 + sh)]
    for off in (0.35, 0.42):
        vs = [bm_.verts.new((off, y + px, pz)) for px, pz in pts]; bm_.faces.new(vs if off < 0.4 else list(reversed(vs))).material_index = MI["Ship_Sail"]
    b.merge(bm_)
    for k in range(7):
        t = k / 6; z = z0 + sh * t; ww = sw * (1 - 0.1 * t); b.box(0.45, y, z, 0.1, ww + 0.3, 0.12, "Ship_Batten"); b.box(0.3, y, z, 0.1, ww + 0.3, 0.12, "Ship_Batten")
    b.cyl((0, y, DECK + h), (0, y, DECK + h + 2.2), 0.08, "Ship_WoodDark", seg=6)
    flag(Vector((0, y, DECK + h + 2.0)), 2.6, 1.5)
def flag(p, L, H):
    bm_ = bmesh.new(); N = 8
    for off in (0.0, 0.04):
        rows = []
        for i in range(N + 1):
            t = i / N; yy = p.y + t * L; xx = p.x + off + math.sin(t * 5) * 0.25 * t
            rows.append((bm_.verts.new((xx, yy, p.z)), bm_.verts.new((xx, yy, p.z - H + t * 0.3))))
        for i in range(N):
            a, c = rows[i], rows[i + 1]; q = (a[0], c[0], c[1], a[1]) if off == 0 else (a[1], c[1], c[0], a[0])
            bm_.faces.new(q).material_index = MI["Ship_Flag"]
    b.merge(bm_)
mast(-12.5, 17.0, 7.5, 11.0); mast(9.5, 15.0, 6.5, 9.5)
b.cyl((0, 19.0, top(19.0)), (0, 19.0, top(19.0) + 6.5), 0.1, "Ship_WoodDark", seg=6); flag(Vector((0, 19.0, top(19.0) + 6.3)), 2.4, 1.6)
# 뱃머리 = 파란 고래 인형 머리(사용자 사진: 둥근 파란 머리 · 툭 튀어나온 주둥이 · 하얀 턱 · 분홍 혀 입 · 검은 눈 · 작은 지느러미)
HX, HY, HZ = 0.0, -23.6, 4.2
b.sphere((HX, HY, HZ), (3.2, 3.3, 2.7), "Whale_Blue", seg=28, rings=18)
b.sphere((HX, HY - 0.6, HZ - 1.25), (2.9, 3.0, 1.6), "Whale_White", seg=28, rings=16)
b.sphere((HX, HY - 2.6, HZ - 0.1), (2.1, 1.6, 1.55), "Whale_Blue", seg=24, rings=14)                       # 주둥이
b.sphere((HX, HY - 2.75, HZ - 1.3), (1.8, 1.3, 0.55), "Whale_White", seg=24, rings=12)
SNC, SNR = Vector((HX, HY - 2.6, HZ - 0.1)), (2.1, 1.6, 1.55)
def snout_front(x, z, off=0.03):
    k = 1 - (x / SNR[0]) ** 2 - ((z - SNC.z) / SNR[2]) ** 2; return (x, SNC.y - SNR[1] * math.sqrt(max(0.02, k)) - off, z)
mouth = [snout_front(1.3 * math.cos(a_), SNC.z + 0.25 + 0.95 * math.sin(a_), 0.04) for a_ in [math.radians(d) for d in range(195, 346, 15)]]   # 웃는 입(초승달)
b.tube(mouth, 0.08, "Whale_Ink", sides=6)
tc = snout_front(0.3, SNC.z - 0.38, -0.02)
b.sphere(tc, (0.6, 0.14, 0.3), "Whale_Pink", seg=16, rings=8)                                                   # 분홍 혀
b.tube([snout_front(-0.3, SNC.z - 0.2, 0.07), snout_front(0.1, SNC.z - 0.08, 0.08), snout_front(0.55, SNC.z - 0.12, 0.08), snout_front(0.9, SNC.z - 0.38, 0.07)], 0.045, "Whale_Ink", sides=5)
for s in (-1, 1):
    b.sphere((s * 2.75, HY - 1.4, HZ + 0.9), (0.12, 0.38, 0.38), "Whale_Ink", seg=12, rings=8)                  # 눈
    b.sphere((s * 3.2, HY + 1.2, HZ - 1.2), (0.45, 1.0, 0.8), "Whale_Blue", seg=14, rings=8, rot=Matrix.Rotation(s * 0.5, 3, "Y"))   # 지느러미
    b.sphere((s * 1.6, HY + 0.6, HZ + 2.45), (0.55, 0.75, 0.5), "Whale_Blue", seg=14, rings=8)             # 머리 위 작은 귀 지느러미
# 고물 = 고래 꼬리
TY, TZ = 22.6, top(22.0) + 0.6
b.cyl((0, 21.0, top(21) - 0.6), (0, TY, TZ), 0.75, "Whale_Blue", r1=0.45, seg=14)
for s in (-1, 1): b.sphere((s * 1.5, TY + 0.4, TZ + 0.7), (1.7, 0.5, 0.35), "Whale_Blue", seg=16, rings=8, rot=Matrix.Rotation(s * 0.45, 3, "Y"))
# 격투장(갑판 가운데): 판 바닥 · 고리 무늬 · 고래 문장 · 밧줄 기둥 8 · 횃불 4
AX, AY, AR = 0.0, -1.5, 7.0
b.cyl((AX, AY, DECK), (AX, AY, DECK + 0.14), AR, "Arena_Plank", seg=48)
for r_ in (2.0, 4.6, AR - 0.25): b.torus((AX, AY, DECK + 0.15), r_, 0.09, "Arena_Ring", seg=56, sides=4)
b.sphere((AX, AY + 0.2, DECK + 0.16), (1.2, 0.75, 0.03), "Whale_Blue", seg=20, rings=6); b.sphere((AX, AY - 0.3, DECK + 0.17), (0.9, 0.4, 0.02), "Whale_White", seg=16, rings=5)
b.sphere((AX - 0.5, AY + 1.25, DECK + 0.16), (0.55, 0.25, 0.03), "Whale_Blue", seg=12, rings=5, rot=Matrix.Rotation(0.6, 3, "Z")); b.sphere((AX + 0.5, AY + 1.25, DECK + 0.16), (0.55, 0.25, 0.03), "Whale_Blue", seg=12, rings=5, rot=Matrix.Rotation(-0.6, 3, "Z"))
posts = []
for k in range(8):
    a = math.pi * 2 * k / 8 + math.pi / 8; px, py = AX + (AR - 0.2) * math.cos(a), AY + (AR - 0.2) * math.sin(a)
    b.cyl((px, py, DECK + 0.14), (px, py, DECK + 1.3), 0.13, "Ship_WoodDark", seg=8); b.sphere((px, py, DECK + 1.36), (0.18, 0.18, 0.12), "Ship_WoodDark", seg=10, rings=6); posts.append((px, py))
for k in range(8):
    if k in (1, 5): continue                                                                # 앞뒤 두 곳은 드나드는 길
    (x0, y0), (x1, y1) = posts[k], posts[(k + 1) % 8]
    for hz in (0.65, 1.1): b.tube([(x0, y0, DECK + hz), ((x0 + x1) / 2, (y0 + y1) / 2, DECK + hz - 0.12), (x1, y1, DECK + hz)], 0.035, "Arena_Rope", sides=5)
TORCHES = []
for (tx, ty) in ((-6.8, -9.5), (6.8, -9.5), (-6.8, 6.5), (6.8, 6.5)):
    b.cyl((tx, ty, DECK), (tx, ty, DECK + 1.6), 0.08, "Ship_WoodDark", seg=6); b.cyl((tx, ty, DECK + 1.6), (tx, ty, DECK + 1.85), 0.16, "Ship_WoodDark", r1=0.2, seg=8)
    b.sphere((tx, ty, DECK + 2.05), (0.16, 0.16, 0.28), "Ship_TorchGlow", seg=10, rings=6); TORCHES.append((tx, ty, DECK + 2.1))
body = b.done("TurtleShip_Body")

# ══ 등딱지 두 쪽(경첩 = 뱃전 위, 배 길이 방향) ════════════════
SB, SH, SY = 4.45, 4.9, 18.5
HINGE = 8.75
def g(y): return max(0.0, 1 - (y / SY) ** 2) ** 0.32
def shell(side):
    bm_ = bmesh.new(); NU, NV = 46, 12; grid = []
    for i in range(NU + 1):
        y = -SY + 2 * SY * i / NU; gg = g(y); w = min(hw(y) * 1.02 - 0.25, HINGE) * gg; r_ = []
        for j in range(NV + 1):
            ph = (math.pi / 2) * j / NV; x = side * w * math.cos(ph); z = SB + SH * gg * math.sin(ph)
            r_.append(bm_.verts.new((x if j < NV else side * 0.02, y, z)))
        grid.append(r_)
    for i in range(NU):
        for j in range(NV):
            q = (grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1])
            cell = ((i // 3) + ((j // 2) % 2) * 0) % 2 ^ ((j // 2) % 2)
            oriented(bm_, q, Vector((0, (q[0].co.y + q[2].co.y) / 2, SB - 1.0)), MI["Ship_Shell"] if cell else MI["Ship_Shell2"])
    # 안쪽 면(열렸을 때 아래에서 보이는 쪽) — 같은 판을 조금 안으로 넣고 뒤집음
    inner = []
    for i in range(NU + 1):
        r_ = []
        for j in range(NV + 1):
            v = grid[i][j].co; c = Vector((0, v.y, SB)); d = v - c; r_.append(bm_.verts.new(c + d * 0.97 if d.length > 0.2 else v + Vector((0, 0, -0.1))))
        inner.append(r_)
    for i in range(NU):
        for j in range(NV):
            q = (inner[i][j], inner[i + 1][j], inner[i + 1][j + 1], inner[i][j + 1]); f_ = bm_.faces.new(q); f_.normal_update()
            if f_.normal.dot(f_.calc_center_median() - Vector((0, q[0].co.y, SB - 1.0))) > 0: f_.normal_flip()
            f_.material_index = MI["Ship_WoodDark"]
    sb = Builder(MATS, F)                                                                   # 가시(육각 판 가운데마다)
    for i in range(1, NU, 3):
        for j in range(1, NV - 1, 2):
            y = -SY + 2 * SY * i / NU; gg = g(y); w = min(hw(y) * 1.02 - 0.25, HINGE) * gg; ph = (math.pi / 2) * (j + 0.5) / NV
            if gg < 0.25: continue
            p = Vector((side * w * math.cos(ph), y, SB + SH * gg * math.sin(ph))); n = Vector((side * math.cos(ph) / max(w, 0.1), 0, math.sin(ph) / max(SH * gg, 0.1))).normalized()
            sb.cyl(tuple(p - n * 0.1), tuple(p + n * 0.75), 0.17, "Ship_Spike", r1=0.01, seg=7)
    for i in range(0, NU + 1, 2):                                                           # 가장자리 테두리
        y = -SY + 2 * SY * i / NU; gg = g(y); w = min(hw(y) * 1.02 - 0.25, HINGE) * gg
        if gg > 0.3: sb.box(side * (w + 0.05), y, SB + 0.1, 0.3, 0.9 * 2 * SY / NU * 2, 0.24, "Ship_WoodDark")
    sbm = sb.bm; bmesh.ops.recalc_face_normals(sbm, faces=sbm.faces[:])
    tmp = bpy.data.meshes.new("tmp"); sbm.to_mesh(tmp); bm_.from_mesh(tmp); bpy.data.meshes.remove(tmp); sbm.free()
    name = "TurtleShip_ShellL" if side < 0 else "TurtleShip_ShellR"
    hinge = Vector((side * HINGE, 0, SB))
    bmesh.ops.translate(bm_, vec=-hinge, verts=bm_.verts[:])
    o = obj_from(bm_, name); o.location = hinge; return o
shellL, shellR = shell(-1), shell(1)

# ══ 충돌 · 표시 ═══════════════════════════════════════════════
c = Builder(MATS, F)
c.box(0, 0, DECK - 0.4, 17.0, 40.0, 0.8, "Ship_Wood")
for y in range(-20, 21, 2):
    for s in (-1, 1): w = hw(y) * 1.02 - 0.1; c.box(s * w, y, DECK + 1.2, 0.5, 2.2, 2.4, "Ship_Wood")
c.box(0, 0, 0.6, 15.0, 40.0, 3.6, "Ship_Wood"); c.box(0, HY + 0.5, HZ, 6.0, 5.0, 5.0, "Ship_Wood")
col = c.done("TurtleShip_Collision")
marks = []
def mark(n, p): e = bpy.data.objects.new(n, None); e.location = p; bpy.context.collection.objects.link(e); marks.append(e)
mark("Mark_ArenaCenter", (AX, AY, DECK + 0.16)); mark("Mark_BossSpawn", (AX, AY - 3.5, DECK + 0.16)); mark("Mark_PlayerArrive", (AX, AY + 4.5, DECK + 0.16))
mark("Mark_HingeL", (-HINGE, 0, SB)); mark("Mark_HingeR", (HINGE, 0, SB)); mark("Mark_Bow", (0, HY - 4.2, HZ)); mark("Mark_Stern", (0, TY, TZ))
for i, p in enumerate(TORCHES): mark(f"Mark_ShipTorch_{i + 1}", p)
os.makedirs(OUT, exist_ok=True)
for o in (hull, deck, body, shellL, shellR): box_uv_mats(o, REAL_TILES)                  # 사실적 질감용 UV
ALL = [hull, deck, body, shellL, shellR, col] + marks
bpy.ops.object.select_all(action="DESELECT")
for o in ALL: o.select_set(True)
fbx = os.path.join(OUT, "TurtleShip.fbx")
bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"MESH", "EMPTY"}, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE")
print("EXPORTED TurtleShip", f"{os.path.getsize(fbx) / 1e6:.2f} MB", "faces", sum(len(o.data.polygons) for o in ALL if o.type == "MESH"))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "exports", "TurtleShip.blend"))

if "--preview" in sys.argv:
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 32; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 1200, 720
    col.hide_render = True
    for m in marks: m.hide_render = True
    w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.78, 0.95, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1.0; sc.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 3.2; sun.rotation_euler = (0.85, 0.15, -0.7); sc.collection.objects.link(sun)
    sea = bpy.data.objects.new("Sea", bpy.data.meshes.new("Sea")); bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=300); bm.to_mesh(sea.data); sea.data.materials.append(M_("Sea", (0.12, 0.42, 0.62), 0.15)); sc.collection.objects.link(sea)
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam
    def shot(n, loc, tgt, lens=35): cam.location = loc; cam.data.lens = lens; cam.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.render.filepath = os.path.join(PRE, n); bpy.ops.render.render(write_still=True)
    shot("turtle_ship_side.png", (-62, -8, 9), (0, -1, 6), 35)
    shot("turtle_ship_bow.png", (-16, -46, 8), (0, -24, 4.5), 40)
    shellL.rotation_euler.y = -math.radians(115); shellR.rotation_euler.y = math.radians(115)
    shot("turtle_ship_open.png", (-30, 30, 30), (0, -2, 3), 30)
    shot("turtle_ship_arena.png", (6, 14, 9), (0, -3, 3.2), 26)
