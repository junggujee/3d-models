"""하프물범 여왕의 성 구래성 — 왕궁 도서관(알현실 위 2층). 사용자 참고 그림 12장(왕궁풍 2층 서고)의 구조 그대로:
  · 평면 = 입구 본당(긴 홀) + 뒤쪽 가로 홀 + 가로 홀 뒤 열람실 3칸(사이는 막힌 덩어리) — 참고 평면도·조감도
  · 벽: 아래 초록 다마스크 벽지(Lib_Damask) · 크림 징두리 + 금줄, 위 크림 띠에 아치 고창(하늘빛 유리) · 금 머리 기둥
  · 2층 회랑(발코니)이 모든 벽을 따라 한 바퀴(바깥 다각형을 GD 만큼 안으로 띠) — 나무 바닥 · 금 받침 · 난간 기둥
  · 1층·2층 모두 짙은 나무 책장(책등 그림 Lib_Books) · 뾰족 아치 고딕 창(금 장식) · 흰 고딕 벽감
  · 바닥 흰 바탕 회색 클로버 타일(Lib_Tile) · 가운데 보랏빛 꽃무늬 카펫(Lib_Carpet) + 금 테두리
  · 본당: 긴 경사 열람 책상 줄(흰 갓 등 · 책 더미 · 깃펜) · 초록 둥근 의자 · 노란 장미 화분
  · 열람실: 나무 탁자 + 초록 의자 6 · 촛대 · 책 더미 · 사다리 · 2층으로 오르는 나무 계단 · 가운데 방엔 하프물범 조각 낭독대
  · 금빛 샹들리에 10 · 크림 격자 천장 금테 · 입구 초록 양문 · 하프물범 초상화
자리: 성 위 하늘(맵 좌표 z = FLOOR 300) — 알현실(260)과 떨어진 닫힌 실내. 알현실 입구 벽 옆 계단 문(LibraryHallDoor, 알현실 좌표)에서 올라옴.
표시: Mark_Arrive · Mark_ArriveLook · Mark_ExitDoor · Mark_LibraryCenter · Mark_Librarian · Mark_LibrarianLook · Mark_Book_1..5 · Mark_Chandelier_1..10
      · Mark_HallStair · Mark_HallStairLook(알현실 쪽 계단 문 앞)
실행: python3 tools/library_art.py  →  <bpy 파이썬> blender/build_castle_library.py [--preview]   →  unity/Assets/Resources/World/CastleLibrary.fbx"""
import sys, os, math, random
sys.path.insert(0, os.path.dirname(__file__))
from lib import *
import bpy, bmesh
from mathutils import Vector, Matrix
from meshkit import Frame, Builder

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "World"); EXP = os.path.join(ROOT, "exports"); PRE = os.path.join(ROOT, "previews")
TEX = os.path.join(OUT, "Library")
reset_scene(); random.seed(21)

CASTLE = Vector((-43.6, 27.3)); FLOOR = 300.0
HALL_O = Vector((CASTLE.x - 30.0, CASTLE.y, 260.0))           # 알현실 틀(build_castle_hall.py 와 같음)
O = Vector((CASTLE.x, CASTLE.y - 130.0, FLOOR)); F = Frame(O, (1, 0, 0), (0, 1, 0))   # 로컬 x 옆 · y 앞(입구 0 → 안쪽) · z 위

GAL, GD, TOPW, CEIL = 5.0, 2.4, 9.8, 14.0       # 회랑 바닥 높이 · 회랑 폭 · 책장 층 꼭대기 · 천장
NX, NY, TY0, TY1, TX, RY1 = 7.0, 30.0, 30.0, 40.0, 46.0, 62.0
ROOMS = [(-46.0, -24.0), (-11.0, 11.0), (24.0, 46.0)]
# 안쪽 경계(반시계 — 안쪽이 왼쪽): 본당 → 가로 홀 오른쪽 → 오른쪽 열람실 → 덩어리 → 가운데 열람실 → 덩어리 → 왼쪽 열람실 → 가로 홀 왼쪽
V = [(-7, 0), (7, 0), (7, 30), (46, 30), (46, 62), (24, 62), (24, 40), (11, 40), (11, 62), (-11, 62), (-11, 40), (-24, 40), (-24, 62), (-46, 62), (-46, 30), (-7, 30)]
V = [Vector((float(x), float(y))) for x, y in V]; NE = len(V)

def M_(n, c, rough=0.6, metal=0.0): m = mat(n, c, rough=rough, metal=metal); m.diffuse_color = (*c, 1); return m
def TM(n, img, c=(1, 1, 1)):
    """질감 재질(미리보기용 그림 연결 — Unity 는 CastleInterior.BuildLibrary 가 이름으로 같은 그림을 붙임)"""
    m = M_(n, c, 0.8); nt = m.node_tree; bsdf = nt.nodes["Principled BSDF"]
    p = os.path.join(TEX, img)
    if os.path.exists(p):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p); nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
    return m
DAM = TM("Lib_Damask", "Damask.png", (0.14, 0.42, 0.25)); TILE = TM("Lib_Tile", "Tile.png", (0.93, 0.92, 0.9)); CARP = TM("Lib_Carpet", "Carpet.png", (0.55, 0.47, 0.55))
BOOK = TM("Lib_Books", "Books.png", (0.4, 0.18, 0.14))
CREAM = M_("Lib_Cream", (0.95, 0.91, 0.8), 0.7); CREAMD = M_("Lib_CreamShade", (0.86, 0.8, 0.68), 0.7); GOLD = M_("Lib_Gold", (1.0, 0.76, 0.3), 0.3, 1.0)
WOOD = M_("Lib_Wood", (0.25, 0.1, 0.04), 0.5); WOODD = M_("Lib_WoodDark", (0.12, 0.05, 0.02), 0.55); WOODL = M_("Lib_WoodLight", (0.34, 0.15, 0.06), 0.45)
GREEN = M_("Lib_GreenVelvet", (0.12, 0.42, 0.24), 0.9); WHITE = M_("Lib_Porcelain", (0.95, 0.95, 0.93), 0.3); PAPER = M_("Lib_Paper", (0.96, 0.93, 0.84), 0.9)
INK = M_("Lib_Ink", (0.06, 0.06, 0.08), 0.4); LEAF = M_("Lib_Leaf", (0.16, 0.4, 0.14), 0.9); ROSE = M_("Lib_Rose", (1.0, 0.86, 0.25), 0.6)
SEAL = M_("Lib_SealStone", (0.97, 0.97, 0.96), 0.35); DOORG = M_("Lib_DoorGreen", (0.1, 0.32, 0.2), 0.5); NICHE = M_("Lib_Niche", (0.97, 0.96, 0.93), 0.6)
SKY = mat("Lib_SkyGlow", (0.45, 0.75, 1.0), emit=(0.45, 0.75, 1.0), emit_strength=2.0); GLASS = mat("Lib_GlassGlow", (0.72, 0.88, 1.0), emit=(0.72, 0.88, 1.0), emit_strength=1.6)
SHADE = mat("Lib_ShadeGlow", (1.0, 0.94, 0.8), emit=(1.0, 0.9, 0.7), emit_strength=3.0); FLAME = mat("Lib_FlameGlow", (1.0, 0.72, 0.3), emit=(1.0, 0.65, 0.25), emit_strength=8.0)
CANDLE = M_("Lib_Candle", (0.98, 0.95, 0.88), 0.6); PAINT = M_("Lib_Painting", (0.45, 0.55, 0.62), 0.8); PAINT2 = M_("Lib_Painting2", (0.82, 0.62, 0.3), 0.8)
CARPG = M_("Lib_CarpetGold", (0.92, 0.72, 0.3), 0.4, 0.6)
MATS = [DAM, TILE, CARP, BOOK, CREAM, CREAMD, GOLD, WOOD, WOODD, WOODL, GREEN, WHITE, PAPER, INK, LEAF, ROSE, SEAL, DOORG, NICHE, SKY, GLASS, SHADE, FLAME, CANDLE, PAINT, PAINT2, CARPG]

shell = Builder(MATS, F); ceil = Builder(MATS, F); shelf = Builder(MATS, F); furn = Builder(MATS, F); col = Builder(MATS, F)

# ── 변 정보: 시작점 · 방향 · 안쪽 법선 · 길이 ────────────────────────
E = []
for i in range(NE):
    a, b2 = V[i], V[(i + 1) % NE]; d = (b2 - a); L = d.length; d = d / L; n = Vector((-d.y, d.x)); E.append((a, d, n, L, math.atan2(d.y, d.x)))
IN = [V[i] + E[i - 1][2] * GD + E[i][2] * GD for i in range(NE)]   # 회랑 안쪽 가장자리(직각 다각형 안쪽으로 GD)
def W(e, t, off): a, d, n, L, r = E[e]; p = a + d * t + n * off; return p.x, p.y
def wbox(B, e, t, off, z, sx, sy, sz, m): x, y = W(e, t, off); B.box(x, y, z, sx, sy, sz, m, rot=E[e][4])

# 변마다 장식(t = 변 시작에서 거리): door 문 · gwin 2층 고딕 창 · glow 1·2층 높은 고딕 창 · niche 흰 벽감 · portrait 초상화 · paint 그림
FEAT = {0: [("door", 7.0, 3.4), ("gwin", 3.5, 2.6), ("gwin", 10.5, 2.6), ("paint", 3.8, 2.0), ("paint", 10.2, 2.0)],
        3: [("glow", 5.0, 3.0)], 4: [("gwin", 11.0, 3.0), ("niche", 11.0, 2.6)], 6: [("portrait", 6.5, 2.4)], 8: [("gwin", 6.0, 2.6), ("gwin", 16.0, 2.6), ("niche", 11.0, 2.6)],
        10: [("portrait", 6.5, 2.4)], 12: [("gwin", 11.0, 3.0), ("niche", 11.0, 2.6)], 13: [("glow", 27.0, 3.0)], 2: [("paint", 20.0, 3.0)], 14: [("paint", 19.0, 3.0)]}
def blocked(e, t0, t1, level):
    for (k, tc, w) in FEAT.get(e, []):
        lv = {"door": 0, "gwin": 1, "glow": 2, "niche": 0, "portrait": 1, "paint": 0}[k]
        if (lv == level or lv == 2) and t1 > tc - w / 2 - 0.35 and t0 < tc + w / 2 + 0.35: return True
    return False

# ── 바닥 · 카펫 · 천장(보이는 판은 정확한 크기 — 겹치면 같은 면끼리 검게 보임) ──────────────────────────────────────────
for (x0, x1, y0, y1) in [(-NX, NX, 0, NY), (-TX, TX, TY0, TY1)] + [(a, b2, TY1, RY1) for (a, b2) in ROOMS]:
    shell.box((x0 + x1) / 2, (y0 + y1) / 2, -0.25, x1 - x0, y1 - y0, 0.5, "Lib_Tile"); col.box((x0 + x1) / 2, (y0 + y1) / 2, -0.25, x1 - x0 + 1, y1 - y0 + 1, 0.5, "Lib_Tile")
    ceil.box((x0 + x1) / 2, (y0 + y1) / 2, CEIL + 0.2, x1 - x0, y1 - y0, 0.4, "Lib_Cream"); col.box((x0 + x1) / 2, (y0 + y1) / 2, CEIL + 0.4, x1 - x0 + 2, y1 - y0 + 2, 0.8, "Lib_Cream")
    # 천장 금테 격자(안쪽 직사각 둘)
    for k, ins in enumerate((GD + 0.6, GD + 2.0)):
        if x1 - x0 - 2 * ins < 2 or y1 - y0 - 2 * ins < 2: continue
        cx, cy, wx, wy = (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0 - 2 * ins, y1 - y0 - 2 * ins
        for s in (-1, 1):
            ceil.box(cx + s * wx / 2, cy, CEIL - 0.04, 0.18, wy, 0.08, "Lib_Gold"); ceil.box(cx, cy + s * wy / 2, CEIL - 0.04, wx, 0.18, 0.08, "Lib_Gold")
        if k == 0:
            for s in (-1, 1): ceil.box(cx + s * (wx / 2 - 0.5), cy, CEIL - 0.1, 0.6, wy - 1, 0.12, "Lib_CreamShade")
CARPET_END = 46.0
shell.box(0, CARPET_END / 2 + 0.2, 0.012, 3.6, CARPET_END, 0.024, "Lib_Carpet")
for s in (-1, 1): shell.box(s * 1.86, CARPET_END / 2 + 0.2, 0.016, 0.16, CARPET_END, 0.03, "Lib_CarpetGold")

# ── 벽(변마다): 겉 크림 판 · 1층/2층 다마스크 · 징두리 · 금줄 · 위 크림 띠 + 고창 · 기둥 ─────────
for e in range(NE):
    a, d, n, L, r = E[e]
    wbox(shell, e, L / 2, -0.3, CEIL / 2, L + 0.6, 0.6, CEIL, "Lib_Cream")
    wbox(col, e, L / 2, -0.4 + 0.45, CEIL / 2 + 0.2, L + 1.2, 1.7, CEIL + 0.8, "Lib_Cream")       # 충돌: 책장 앞면까지
    wbox(shell, e, L / 2, 0.02, 2.75, L, 0.04, 4.1, "Lib_Damask"); wbox(shell, e, L / 2, 0.02, GAL + 2.4, L, 0.04, TOPW - GAL - 0.4, "Lib_Damask")
    wbox(shell, e, L / 2, 0.06, 0.35, L, 0.12, 0.7, "Lib_CreamShade"); wbox(shell, e, L / 2, 0.08, 0.72, L, 0.06, 0.05, "Lib_Gold")
    wbox(shell, e, L / 2, 0.15, TOPW + 0.15, L, 0.4, 0.3, "Lib_CreamShade"); wbox(shell, e, L / 2, 0.36, TOPW + 0.32, L, 0.04, 0.06, "Lib_Gold")   # 처마
    wbox(shell, e, L / 2, 0.1, CEIL - 0.3, L, 0.3, 0.25, "Lib_CreamShade"); wbox(shell, e, L / 2, 0.26, CEIL - 0.42, L, 0.04, 0.05, "Lib_Gold")
    nwin = max(1, int(L // 4.6)); step = L / nwin
    for k in range(nwin):                                    # 아치 고창(하늘빛) + 흰 틀 · 사이 기둥
        t = step * (k + 0.5); x, y = W(e, t, 0.03)
        wbox(shell, e, t, 0.03, 11.6, 1.4, 0.04, 2.0, "Lib_SkyGlow"); shell.cyl((x, y, 12.6), (x + n.x * 0.04, y + n.y * 0.04, 12.6), 0.7, "Lib_SkyGlow", seg=16)
        for s in (-1, 1): wbox(shell, e, t + s * 0.78, 0.08, 11.6, 0.16, 0.14, 2.0, "Lib_Cream")
        wbox(shell, e, t, 0.08, 11.6, 0.06, 0.1, 2.0, "Lib_Cream"); wbox(shell, e, t, 0.08, 12.2, 1.4, 0.1, 0.06, "Lib_Cream")
        wbox(shell, e, t, 0.08, 13.38, 1.0, 0.12, 0.12, "Lib_Cream")
        if k > 0:
                tp = step * k; wbox(shell, e, tp, 0.2, (TOPW + CEIL) / 2, 0.5, 0.3, CEIL - TOPW - 0.4, "Lib_Cream"); wbox(shell, e, tp, 0.3, CEIL - 0.75, 0.7, 0.4, 0.3, "Lib_Gold")
                wbox(shell, e, tp, 0.3, TOPW + 0.6, 0.62, 0.36, 0.18, "Lib_Gold")

# ── 고딕 창 · 벽감 · 문 · 초상화 · 그림 ─────────────────────────
def arch_prof(w, h_rect, h_arch, n=10):
    """뾰족 아치 윤곽(u, z): 아래 0 → 세로 h_rect → 꼭대기 h_rect + h_arch"""
    R = (w * w + h_arch * h_arch) / (2 * w); pts = []
    for i in range(n + 1):
        u = -w + 2 * w * i / n; uu = min(abs(u), w); z = h_rect + math.sqrt(max(0.0, R * R - (uu - (w - R)) ** 2)) - math.sqrt(max(0.0, R * R - (w - (w - R)) ** 2)); pts.append((u, z))
    return [(-w, 0.0)] + pts + [(w, 0.0)]
def wall_panel(B, e, t, off, z0, prof, thick, m):
    """벽면(변 e, 위치 t) 위에 윤곽 판 하나(두께 방향 = 안쪽 법선)"""
    a, d, n, L, r = E[e]; bm = bmesh.new(); rows = []
    for o_ in (off, off + thick):
        rows.append([bm.verts.new(F.P(*W(e, t + u, o_), z0 + z)) for (u, z) in prof])
    bm.faces.new(rows[0]); bm.faces.new(list(reversed(rows[1])))
    k = len(prof)
    for i in range(k): j = (i + 1) % k; bm.faces.new((rows[0][i], rows[0][j], rows[1][j], rows[1][i]))
    for f_ in bm.faces: f_.material_index = B.M(m)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); B.merge(bm)
def gothic(e, t, w, z0, hr, ha):
    pr = arch_prof(w / 2, hr, ha); wall_panel(shell, e, t, 0.04, z0, pr, 0.04, "Lib_GlassGlow")
    a, d, n, L, r = E[e]
    pts = [(*W(e, t + u, 0.12), z0 + z) for (u, z) in pr[1:-1]]; shell.tube([(p[0], p[1], p[2]) for p in pts], 0.09, "Lib_Gold", sides=5)
    for s in (-1, 1): wbox(shell, e, t + s * w / 2, 0.12, z0 + hr / 2, 0.18, 0.2, hr, "Lib_Gold")
    wbox(shell, e, t, 0.1, z0 - 0.08, w + 0.4, 0.3, 0.16, "Lib_Gold")
    for s in (-1, 1): wbox(shell, e, t + s * w / 6, 0.1, z0 + hr / 2 + 0.2, 0.06, 0.08, hr + 0.4, "Lib_Gold")   # 창살
    for k in range(1, 4): wbox(shell, e, t, 0.1, z0 + hr * k / 4, w, 0.06, 0.05, "Lib_Gold")
    x, y = W(e, t, 0.1); shell.torus((x, y, z0 + hr + ha * 0.4), w * 0.2, 0.05, "Lib_Gold", axis=(n.x, n.y, 0), seg=16, sides=4)   # 장미 고리
    for s in (-1, 1):
        x2, y2 = W(e, t + s * w * 0.22, 0.1); shell.torus((x2, y2, z0 + hr + ha * 0.12), w * 0.12, 0.04, "Lib_Gold", axis=(n.x, n.y, 0), seg=12, sides=4)
def niche(e, t, w):
    wall_panel(shell, e, t, 0.04, 0.0, arch_prof(w / 2, 2.6, 1.0), 0.2, "Lib_Niche")
    wall_panel(shell, e, t, 0.24, 0.0, arch_prof(w / 2 - 0.4, 2.3, 0.8), 0.04, "Lib_CreamShade")
    pr = arch_prof(w / 2, 2.6, 1.0); shell.tube([(*W(e, t + u, 0.26), z) for (u, z) in pr[1:-1]], 0.06, "Lib_Gold", sides=5)
    x, y = W(e, t, 0.7); furn.cyl((x, y, 0.0), (x, y, 1.0), 0.18, "Lib_Gold", seg=10); furn.cyl((x, y, 1.0), (x, y, 1.15), 0.3, "Lib_Gold", seg=12)   # 벽감 속 등잔대
    furn.cyl((x, y, 1.15), (x, y, 1.5), 0.12, "Lib_Porcelain", seg=10); furn.cyl((x, y, 1.5), (x, y, 1.82), 0.32, "Lib_ShadeGlow", seg=12, r1=0.16)
def seal_face(B, x, y, z, nrm, r):
    f = Vector((nrm.x, nrm.y, 0)).normalized(); up = Vector((0, 0, 1)); sd = f.cross(up).normalized(); c = Vector((x, y, z))
    def P(u, v, o=0.0): q = c + sd * u + up * v + f * o; return (q.x, q.y, q.z)
    B.cyl(P(0, 0, -0.03), P(0, 0, 0.03), r, "Lib_SealStone", seg=20)
    for s in (-1, 1):
        B.sphere(P(s * r * 0.36, r * 0.1, 0.05), (r * 0.1,) * 3, "Lib_Ink", seg=8, rings=5)
        B.tube([P(s * r * 0.45, -r * 0.15, 0.05), P(s * r * 0.85, -r * 0.08, 0.05)], r * 0.02, "Lib_Ink", sides=3)
    B.sphere(P(0, -r * 0.12, 0.06), (r * 0.08, r * 0.06, r * 0.05), "Lib_Ink", seg=8, rings=5)
def portrait(e, t, w):
    x, y = W(e, t, 0.06); n = E[e][2]
    shell.sphere((x + n.x * 0.04, y + n.y * 0.04, GAL + 2.6), (w * 0.38, 0.05, w * 0.5), "Lib_Painting2", seg=20, rings=10, rot=Matrix.Rotation(E[e][4], 3, "Z"))
    shell.torus((x + n.x * 0.08, y + n.y * 0.08, GAL + 2.6), w * 0.42, 0.07, "Lib_Gold", axis=(n.x, n.y, 0), seg=24, sides=5)
    seal_face(shell, x + n.x * 0.12, y + n.y * 0.12, GAL + 2.75, n, w * 0.24)
    wbox(shell, e, t, 0.1, GAL + 1.05, 1.2, 0.3, 0.08, "Lib_Gold"); x2, y2 = W(e, t, 0.15)
    furn.cyl((x2, y2, GAL + 1.1), (x2, y2, GAL + 1.4), 0.2, "Lib_Porcelain", seg=10); furn.sphere((x2, y2, GAL + 1.6), (0.32, 0.32, 0.25), "Lib_Leaf", seg=10, rings=6)
def painting(e, t, w, z=2.4):
    wbox(shell, e, t, 0.05, z, w, 0.06, w * 0.66, "Lib_Painting" if (e + int(t)) % 2 else "Lib_Painting2"); wbox(shell, e, t, 0.04, z, w + 0.22, 0.05, w * 0.66 + 0.22, "Lib_Gold")
    wbox(shell, e, t, 0.07, z - w * 0.08, w, 0.03, w * 0.25, "Lib_Leaf")
def door(e, t, w):
    for s in (-1, 1):
        wbox(shell, e, t + s * w / 4, 0.06, 2.1, w / 2 - 0.08, 0.1, 4.2, "Lib_DoorGreen")
        for zz in (1.1, 2.9): wbox(shell, e, t + s * w / 4, 0.12, zz, w / 2 - 0.5, 0.04, 1.2, "Lib_Gold")
        wbox(shell, e, t + s * 0.18, 0.14, 2.0, 0.06, 0.08, 0.5, "Lib_Gold")
    for s in (-1, 1): wbox(shell, e, t + s * (w / 2 + 0.15), 0.1, 2.2, 0.3, 0.2, 4.4, "Lib_Gold")
    wbox(shell, e, t, 0.1, 4.45, w + 0.6, 0.2, 0.3, "Lib_Gold")
    for s in (-1, 1):                                                   # 문 옆 벽등 + 노란 장미 화분
        x, y = W(e, t + s * (w / 2 + 0.9), 0.15); shell.cyl((x, y, 2.6), (x, y, 3.2), 0.05, "Lib_Gold", seg=6)
        for k in (-1, 0, 1): x3, y3 = W(e, t + s * (w / 2 + 0.9) + k * 0.22, 0.25); shell.cyl((x3, y3, 3.15), (x3, y3, 3.45), 0.04, "Lib_Candle", seg=6); shell.sphere((x3, y3, 3.52), (0.05, 0.05, 0.08), "Lib_FlameGlow", seg=6, rings=4)
        urn(*W(e, t + s * (w / 2 + 1.0), 0.9))
def urn(x, y, big=1.0):
    furn.cyl((x, y, 0), (x, y, 0.25 * big), 0.25 * big, "Lib_Porcelain", seg=12); furn.cyl((x, y, 0.25 * big), (x, y, 0.9 * big), 0.12 * big, "Lib_Porcelain", seg=10)
    furn.cyl((x, y, 0.9 * big), (x, y, 1.2 * big), 0.25 * big, "Lib_Porcelain", seg=14, r1=0.5 * big); furn.sphere((x, y, 1.45 * big), (0.55 * big, 0.55 * big, 0.42 * big), "Lib_Leaf", seg=12, rings=8)
    for k in range(9):
        a = k * 2.4; rr = 0.42 * big * (0.6 + 0.4 * (k % 3) / 2); furn.sphere((x + math.cos(a) * rr, y + math.sin(a) * rr, 1.5 * big + 0.12 * (k % 3)), (0.1 * big,) * 3, "Lib_Rose", seg=8, rings=5)
    col.box(x, y, 0.7 * big, 0.9 * big, 0.9 * big, 1.4 * big, "Lib_Cream")
for e, fl in FEAT.items():
    for (k, t, w) in fl:
        if k == "gwin": gothic(e, t, w, GAL + 0.8, 2.2, 1.6)
        elif k == "glow": gothic(e, t, w, 0.9, 6.4, 1.8)
        elif k == "niche": niche(e, t, w)
        elif k == "portrait": portrait(e, t, w)
        elif k == "paint": painting(e, t, w)
        elif k == "door": door(e, t, w)

# ── 책장(1층 · 2층) ────────────────────────────────────────────
UNIT = 1.75
def bookcase(e, t0, t1, z0, z1):
    tm, w = (t0 + t1) / 2, t1 - t0; h = z1 - z0
    wbox(shelf, e, tm, 0.04, (z0 + z1) / 2, w, 0.08, h, "Lib_WoodDark")                             # 뒤판
    wbox(shelf, e, tm, 0.16, z0 + 0.15 + (h - 0.55) / 2, w - 0.12, 0.02, h - 0.55, "Lib_Books")      # 책등(그림)
    for s in (-1, 1): wbox(shelf, e, tm + s * (w / 2 - 0.05), 0.25, (z0 + z1) / 2, 0.1, 0.5, h, "Lib_Wood")
    wbox(shelf, e, tm, 0.25, z0 + 0.08, w, 0.5, 0.16, "Lib_Wood"); wbox(shelf, e, tm, 0.28, z1 - 0.2, w + 0.06, 0.56, 0.4, "Lib_Wood")   # 받침 · 머리
    wbox(shelf, e, tm, 0.57, z1 - 0.2, w * 0.4, 0.02, 0.18, "Lib_Gold")                                  # 머리 금 장식
    for k in range(1, 5): wbox(shelf, e, tm, 0.3, z0 + 0.15 + (h - 0.55) * k / 5, w - 0.12, 0.42, 0.035, "Lib_Wood")   # 선반 판(책 그림 줄과 맞춤)
def fill_cases(e, level):
    a, d, n, L, r = E[e]; z0, z1 = (0.0, GAL - 0.4) if level == 0 else (GAL + 0.05, TOPW - 0.05)
    t = 0.7; end = L - 0.7
    while t + 0.9 < end:
        w = min(UNIT, end - t)
        if blocked(e, t, t + w, level): t += 0.5; continue
        bookcase(e, t, t + w, z0, z1); t += w + 0.08
for e in range(NE):
    for lv in (0, 1):
        if e == 0 and lv == 0: continue          # 입구 벽 1층은 문·그림·화분
        fill_cases(e, lv)

# ── 2층 회랑: 바닥 띠 · 앞 금줄 · 받침 · 난간 · 모서리 기둥 ────────────────
def prism(B, quad, z0, z1, m):
    bm = bmesh.new(); lo = [bm.verts.new(F.P(p.x, p.y, z0)) for p in quad]; hi = [bm.verts.new(F.P(p.x, p.y, z1)) for p in quad]
    bm.faces.new(lo); bm.faces.new(list(reversed(hi)))
    for i in range(4): j = (i + 1) % 4; bm.faces.new((lo[i], lo[j], hi[j], hi[i]))
    for f_ in bm.faces: f_.material_index = B.M(m)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); B.merge(bm)
for e in range(NE):
    q = [V[e], V[(e + 1) % NE], IN[(e + 1) % NE], IN[e]]
    prism(shell, q, GAL - 0.35, GAL, "Lib_WoodLight"); prism(col, q, GAL - 0.35, GAL, "Lib_Wood")
# 계단 자리(열람실마다 하나) — (변 번호, 난간 틈 t0, t1, 계단 x, 계단 방향)
STAIRS = []
def stair(x_in, x_out, y_top, side):
    """열람실 옆 회랑 안쪽 가장자리를 따라 오르는 곧은 나무 계단(25단, 위 = y_top 에서 회랑으로 옆걸음)"""
    n_, rise, run = 25, GAL / 25, 0.32; y0 = y_top - n_ * run; xm, w = (x_in + x_out) / 2, abs(x_out - x_in)
    for i in range(n_):
        y = y0 + (i + 0.5) * run; z = (i + 1) * rise; furn.box(xm, y, z - 0.05, w, run + 0.02, 0.1, "Lib_WoodLight"); furn.box(xm, y - run / 2 + 0.01, z - rise / 2 - 0.05, w, 0.03, rise, "Lib_WoodDark")
    ln = math.hypot(n_ * run, GAL); ang = math.atan2(GAL, n_ * run)
    for xs in (x_in, x_out):                                                  # 옆판(기울어진)
        furn.box(xs, (y0 + y_top) / 2, GAL / 2 - 0.25, 0.1, ln, 0.5, "Lib_Wood", tilt=Matrix.Rotation(ang, 3, "X"))
    for i in range(0, n_, 2):                                                 # 열린 쪽 난간
        y = y0 + (i + 0.5) * run; z = (i + 1) * rise; furn.cyl((x_out, y, z), (x_out, y, z + 0.95), 0.045, "Lib_Wood", seg=6, r1=0.03)
    furn.box(x_out, (y0 + y_top) / 2, GAL / 2 + 0.95, 0.09, ln, 0.08, "Lib_Wood", tilt=Matrix.Rotation(ang, 3, "X"))
    furn.cyl((x_out, y0, 0), (x_out, y0, 1.3), 0.09, "Lib_Wood", seg=8); furn.sphere((x_out, y0, 1.38), (0.11,) * 3, "Lib_Gold", seg=8, rings=5)
    furn.box(xm, y_top + 0.7, GAL - 0.05, w, 1.4, 0.1, "Lib_WoodLight")      # 위 층계참
    # 충돌: 쐐기(아래가 막힌 비탈) + 열린 쪽 난간 벽 + 층계참
    bm = bmesh.new(); pts = [(x_in, y0, 0), (x_out, y0, 0), (x_out, y_top, 0), (x_in, y_top, 0), (x_out, y_top, GAL), (x_in, y_top, GAL)]
    vs = [bm.verts.new(F.P(*p)) for p in pts]
    for f_ in ((0, 1, 2, 3), (0, 3, 5), (1, 4, 2), (0, 5, 4, 1), (3, 2, 4, 5)): bm.faces.new([vs[i] for i in f_])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); col.merge(bm)
    col.box(x_out, (y0 + y_top) / 2, GAL / 2 + 0.6, 0.12, ln, 1.2, "Lib_Wood", tilt=Matrix.Rotation(ang, 3, "X"))
    col.box(xm, y_top + 0.7, GAL - 0.15, w, 1.4, 0.3, "Lib_Wood")
    return y_top - 0.2, y_top + 1.6
# 왼쪽 방: 오른쪽 회랑(변 11, x=-24 → 안쪽 x=-26.4) 옆 · 가운데: 왼쪽(변 9, x=-11 → -8.6) · 오른쪽: 왼쪽(변 5, x=24 → 26.4)
gaps = {}
for (e, xin, side) in ((11, -24.0 - GD, -1), (9, -11.0 + GD, 1), (5, 24.0 + GD, 1)):
    xo = xin + side * 1.5; ya, yb = stair(xin, xo, 52.0, side)
    gaps[e] = (ya, yb)
def rail_gap(e, p):
    if e not in gaps: return False
    return gaps[e][0] - 0.1 <= p.y <= gaps[e][1] + 0.1
for e in range(NE):                                                           # 난간(안쪽 가장자리)
    p0, p1 = IN[e], IN[(e + 1) % NE]; d = p1 - p0; L = d.length; dn = d / L; r = math.atan2(dn.y, dn.x)
    nb = int(L / 0.36)
    for i in range(1, nb):
        p = p0 + dn * (L * i / nb)
        if rail_gap(e, p): continue
        shell.cyl((p.x, p.y, GAL), (p.x, p.y, GAL + 0.95), 0.05, "Lib_Wood", seg=6, r1=0.032)
    segs = [(0.0, L)]
    if e in gaps:
        a_, b_ = sorted([(gaps[e][0] - p0.y) / dn.y, (gaps[e][1] - p0.y) / dn.y]); segs = [(0.0, a_), (b_, L)]
    for (s0, s1) in segs:
        if s1 - s0 < 0.2: continue
        m = p0 + dn * ((s0 + s1) / 2)
        shell.box(m.x, m.y, GAL + 1.0, s1 - s0, 0.14, 0.1, "Lib_Wood", rot=r); shell.box(m.x, m.y, GAL + 0.05, s1 - s0, 0.16, 0.12, "Lib_Wood", rot=r)
        col.box(m.x, m.y, GAL + 0.6, s1 - s0, 0.2, 1.2, "Lib_Wood", rot=r)
    shell.box((p0 + d / 2).x, (p0 + d / 2).y, GAL - 0.42, L, 0.06, 0.1, "Lib_Gold", rot=r)          # 회랑 앞 금줄
    for k in range(int(L // 3.2)):                                                                  # 금 받침
        p = p0 + dn * (1.6 + 3.2 * k) + Vector((-dn.y, dn.x)) * -0.25
        shell.box(p.x, p.y, GAL - 0.55, 0.12, 0.34, 0.3, "Lib_Gold", rot=r)
for i in range(NE):                                                           # 회랑 모서리 기둥(1층) + 금 머리
    p = IN[i]; shell.cyl((p.x, p.y, 0), (p.x, p.y, GAL - 0.35), 0.24, "Lib_Cream", seg=14); shell.cyl((p.x, p.y, 0), (p.x, p.y, 0.4), 0.34, "Lib_CreamShade", seg=14)
    shell.cyl((p.x, p.y, GAL - 0.75), (p.x, p.y, GAL - 0.35), 0.24, "Lib_Gold", seg=14, r1=0.4); col.box(p.x, p.y, GAL / 2, 0.5, 0.5, GAL, "Lib_Cream")
    shell.cyl((p.x, p.y, GAL), (p.x, p.y, TOPW), 0.2, "Lib_Cream", seg=12); shell.cyl((p.x, p.y, TOPW - 0.4), (p.x, p.y, TOPW), 0.2, "Lib_Gold", seg=12, r1=0.34)

# ── 가구 ─────────────────────────────────────────────────────
def lamp(x, y, z):
    furn.sphere((x, y, z + 0.14), (0.1, 0.1, 0.14), "Lib_Porcelain", seg=10, rings=6); furn.cyl((x, y, z + 0.26), (x, y, z + 0.5), 0.025, "Lib_Gold", seg=6)
    furn.cyl((x, y, z + 0.42), (x, y, z + 0.66), 0.22, "Lib_ShadeGlow", seg=12, r1=0.12)
def stack(x, y, z, n=None):
    n = n or random.randint(3, 7); h = z
    for k in range(n):
        bh = random.uniform(0.05, 0.08); furn.box(x + random.uniform(-0.03, 0.03), y + random.uniform(-0.03, 0.03), h + bh / 2, random.uniform(0.26, 0.34), random.uniform(0.2, 0.26), bh,
                                                   random.choice(["Lib_GreenVelvet", "Lib_WoodDark", "Lib_Painting", "Lib_DoorGreen", "Lib_Ink"]), rot=random.uniform(-0.3, 0.3)); h += bh
def candlestick(x, y, z, arms=False):
    furn.cyl((x, y, z), (x, y, z + 0.04), 0.09, "Lib_Gold", seg=10); furn.cyl((x, y, z), (x, y, z + 0.3), 0.02, "Lib_Gold", seg=6)
    for dx in ((-0.12, 0, 0.12) if arms else (0,)):
        furn.cyl((x + dx, y, z + 0.3), (x + dx, y, z + 0.48), 0.025, "Lib_Candle", seg=6); furn.sphere((x + dx, y, z + 0.52), (0.025, 0.025, 0.05), "Lib_FlameGlow", seg=6, rings=4)
def desk_row(x, y0, y1, face):
    """본당 긴 경사 열람 책상(face = 앉는 쪽 x 방향 ±1)"""
    ym, L = (y0 + y1) / 2, y1 - y0
    furn.box(x, ym, 0.45, 1.3, L, 0.9, "Lib_Wood"); furn.box(x, ym, 0.08, 1.36, L + 0.06, 0.16, "Lib_WoodDark")
    furn.box(x + face * 0.1, ym, 0.98, 1.2, L + 0.1, 0.08, "Lib_WoodLight", tilt=Matrix.Rotation(face * 0.16, 3, "Y"))
    furn.box(x - face * 0.6, ym, 1.08, 0.14, L, 0.22, "Lib_Wood")                                             # 뒤 선반
    for k in range(int(L // 1.6)):
        yy = y0 + 0.8 + 1.6 * k; furn.box(x + face * 0.15, yy, 1.04, 0.45, 0.6, 0.012, "Lib_Paper", tilt=Matrix.Rotation(face * 0.16, 3, "Y"))
        furn.cyl((x + face * 1.05, yy, 0), (x + face * 1.05, yy, 0.55), 0.14, "Lib_Wood", seg=8); furn.cyl((x + face * 1.05, yy, 0.55), (x + face * 1.05, yy, 0.62), 0.24, "Lib_GreenVelvet", seg=12)
        if k % 2 == 0: lamp(x - face * 0.45, yy + 0.4, 1.0)
        else: stack(x - face * 0.42, yy, 1.0)
        furn.cyl((x - face * 0.4, yy - 0.4, 1.0), (x - face * 0.4, yy - 0.4, 1.08), 0.05, "Lib_Porcelain", seg=8)                                     # 잉크병
        furn.tube([(x - face * 0.4, yy - 0.4, 1.05), (x - face * 0.35, yy - 0.43, 1.3), (x - face * 0.3, yy - 0.46, 1.42)], 0.012, "Lib_Paper", sides=3)  # 깃펜
    col.box(x, ym, 0.6, 1.5, L, 1.2, "Lib_Wood")
for s in (-1, 1):
    for (y0, y1) in ((2.8, 8.4), (9.4, 15.0), (16.0, 21.6), (22.6, 28.2)): desk_row(s * 3.25, y0, y1, s)
    for yy in (1.6, 29.0): urn(s * 3.25, yy, 0.9)
def chair(x, y, face):
    """face: 의자가 바라보는 각도(라디안, 0 = +x)"""
    c, s_ = math.cos(face), math.sin(face)
    def P(u, v): return (x + c * u - s_ * v, y + s_ * u + c * v)
    for (u, v) in ((-0.2, -0.2), (0.2, -0.2), (-0.2, 0.2), (0.2, 0.2)): px, py = P(u, v); furn.cyl((px, py, 0), (px, py, 0.46), 0.03, "Lib_WoodDark", seg=6)
    px, py = P(0, 0); furn.box(px, py, 0.5, 0.5, 0.5, 0.08, "Lib_GreenVelvet", rot=face)
    px, py = P(-0.23, 0); furn.box(px, py, 0.95, 0.06, 0.5, 0.85, "Lib_WoodDark", rot=face); px, py = P(-0.2, 0); furn.box(px, py, 0.98, 0.04, 0.4, 0.62, "Lib_GreenVelvet", rot=face)
def table(x, y, rot=0.0, n=3):
    furn.box(x, y, 0.82, 2.8, 1.3, 0.08, "Lib_Wood", rot=rot); furn.box(x, y, 0.74, 2.6, 1.1, 0.1, "Lib_WoodDark", rot=rot)
    c, s_ = math.cos(rot), math.sin(rot)
    for u in (-1.0, 1.0):
        furn.box(x + c * u, y + s_ * u, 0.4, 0.16, 0.8, 0.7, "Lib_WoodDark", rot=rot); furn.box(x + c * u, y + s_ * u, 0.06, 0.2, 1.1, 0.12, "Lib_Wood", rot=rot)
    for k in range(n):
        u = -0.9 + 1.8 * k / max(1, n - 1)
        for side in (-1, 1): chair(x + c * u - s_ * side * 0.95, y + s_ * u + c * side * 0.95, rot - side * math.pi / 2)
    stack(x + c * 0.6, y + s_ * 0.6, 0.86); candlestick(x - c * 0.3, y - s_ * 0.3, 0.86)
    for k in range(3): furn.box(x + c * (-0.8 + 0.3 * k) + random.uniform(-0.1, 0.1), y + s_ * (-0.8 + 0.3 * k) + random.uniform(-0.2, 0.2), 0.87, 0.3, 0.22, 0.01, "Lib_Paper", rot=rot + random.uniform(-0.5, 0.5))
    col.box(x, y, 0.5, 2.9, 1.4, 1.0, "Lib_Wood", rot=rot)
def floor_candelabra(x, y):
    furn.cyl((x, y, 0), (x, y, 0.1), 0.25, "Lib_Gold", seg=10); furn.cyl((x, y, 0.1), (x, y, 1.7), 0.04, "Lib_Gold", seg=6)
    furn.torus((x, y, 1.7), 0.22, 0.025, "Lib_Gold", seg=12, sides=4)
    for k in range(5):
        a = k * 2 * math.pi / 5; cx, cy = x + math.cos(a) * 0.22, y + math.sin(a) * 0.22
        furn.cyl((cx, cy, 1.7), (cx, cy, 1.95), 0.03, "Lib_Candle", seg=6); furn.sphere((cx, cy, 2.0), (0.03, 0.03, 0.06), "Lib_FlameGlow", seg=6, rings=4)
    col.box(x, y, 1.0, 0.5, 0.5, 2.0, "Lib_Gold")
def ladder(e, t, h):
    a, d, n, L, r = E[e]; base = Vector(W(e, t, 1.1)); top = Vector(W(e, t, 0.55))
    for s in (-1, 1):
        p0, p1 = base + d * s * 0.28, top + d * s * 0.28; furn.cyl((p0.x, p0.y, 0), (p1.x, p1.y, h), 0.035, "Lib_WoodLight", seg=6)
    for k in range(1, int(h / 0.32)):
        u = k * 0.32 / h; p = base.lerp(top, u); q0, q1 = p - d * 0.28, p + d * 0.28; furn.cyl((q0.x, q0.y, h * u), (q1.x, q1.y, h * u), 0.022, "Lib_WoodLight", seg=6)
def chandelier(x, y, z):
    furn.cyl((x, y, z + 1.4), (x, y, CEIL), 0.03, "Lib_Gold", seg=6); furn.sphere((x, y, CEIL - 0.1), (0.4, 0.4, 0.12), "Lib_Gold", seg=12, rings=6)
    furn.cyl((x, y, z - 0.6), (x, y, z + 1.4), 0.08, "Lib_Gold", seg=8); furn.sphere((x, y, z - 0.6), (0.14, 0.14, 0.3), "Lib_Gold", seg=10, rings=6)
    for (rr, zz, nn) in ((1.25, z, 10), (0.75, z + 0.7, 6)):
        furn.torus((x, y, zz), rr, 0.05, "Lib_Gold", seg=28, sides=5)
        for k in range(nn):
            a = k * 2 * math.pi / nn; cx, cy = x + math.cos(a) * rr, y + math.sin(a) * rr
            furn.tube([(x + math.cos(a) * 0.1, y + math.sin(a) * 0.1, zz - 0.25), (x + math.cos(a) * rr * 0.6, y + math.sin(a) * rr * 0.6, zz - 0.35), (cx, cy, zz)], 0.025, "Lib_Gold", sides=4)
            furn.cyl((cx, cy, zz), (cx, cy, zz + 0.06), 0.08, "Lib_Gold", seg=8); furn.cyl((cx, cy, zz + 0.06), (cx, cy, zz + 0.3), 0.03, "Lib_Candle", seg=6)
            furn.sphere((cx, cy, zz + 0.35), (0.035, 0.035, 0.07), "Lib_FlameGlow", seg=6, rings=4); furn.sphere((cx, cy, zz - 0.15), (0.04, 0.04, 0.08), "Lib_GlassGlow", seg=6, rings=4)
CH = [(0, 8), (0, 16), (0, 24), (-34, 35), (-19, 35), (19, 35), (34, 35), (-35, 51), (0, 51), (35, 51)]
for (x, y) in CH: chandelier(x, y, 9.6 if abs(x) < 1 and y < 30 else 9.0)
# 가로 홀: 탁자 4 + 촛대 · 사서 책상(가운데 오른쪽) · 장미 화분
for x in (-38.0, -26.0, 26.0, 38.0): table(x, 35.0, 0.0, 3); floor_candelabra(x + (4.2 if x < 0 else -4.2), 35.0)
LIB = (9.6, 35.0)
def librarian_desk(x, y):
    """ㄷ자 사서 책상(열린 쪽 = +x, 사서가 안에서 -x 를 봄) + 장부 · 도장 · 책 더미 · 등"""
    furn.box(x, y, 0.55, 0.9, 3.6, 1.1, "Lib_Wood"); furn.box(x - 0.05, y, 1.14, 1.1, 3.8, 0.08, "Lib_WoodLight")
    for s in (-1, 1): furn.box(x + 1.0, y + s * 1.6, 0.55, 2.0, 0.6, 1.1, "Lib_Wood"); furn.box(x + 1.0, y + s * 1.6, 1.14, 2.1, 0.7, 0.08, "Lib_WoodLight")
    for s in (-1, 1): furn.box(x - 0.46, y + s * 1.2, 0.55, 0.04, 0.8, 0.6, "Lib_Gold")
    furn.box(x, y + 0.3, 1.2, 0.5, 0.7, 0.04, "Lib_Paper"); furn.box(x, y + 0.3, 1.23, 0.02, 0.7, 0.04, "Lib_Gold")   # 펼친 장부
    stack(x, y - 1.2, 1.18, 6); lamp(x + 0.1, y + 1.3, 1.18); stack(x + 1.4, y - 1.6, 1.18, 4)
    # 사서 발판(조랭하프는 0.95m — 책상 1.18m 위로 목도리·품에 안은 책까지 보이게 0.95m 단 + 뒤쪽 두 칸 계단)
    PH = 0.95
    furn.box(x + 0.85, y, PH / 2, 1.5, 2.5, PH, "Lib_Wood"); furn.box(x + 0.85, y, PH + 0.01, 1.56, 2.56, 0.04, "Lib_WoodLight")
    for k, (dx, hz) in enumerate(((1.85, PH * 2 / 3), (2.35, PH / 3))):
        furn.box(x + dx, y, hz / 2, 0.5, 1.4, hz, "Lib_Wood"); furn.box(x + dx, y, hz + 0.01, 0.54, 1.44, 0.03, "Lib_WoodLight"); col.box(x + dx, y, hz / 2, 0.5, 1.4, hz, "Lib_Wood")
    col.box(x + 0.85, y, PH / 2, 1.5, 2.5, PH, "Lib_Wood")
librarian_desk(*LIB)
for x in (-9.0, 9.0): urn(x, 31.2)
# 열람실: 탁자 4(가운데 방은 2 + 하프물범 낭독대) · 바닥 촛대 · 사다리
for (a, b2) in ROOMS:
    cx = (a + b2) / 2
    if abs(cx) < 1:
        for (x, y) in ((-4.6, 46.0), (4.6, 46.0), (4.6, 56.5)): table(x, y, math.pi / 2, 2)
        floor_candelabra(-3.0, 55.0); floor_candelabra(3.0, 50.0)
    else:
        for (x, y) in ((cx - 4.5, 46.5), (cx + 4.5, 46.5), (cx - 4.5, 55.5), (cx + 4.5, 55.5)): table(x, y, 0.0, 3)
        floor_candelabra(cx, 46.5); floor_candelabra(cx, 55.5)
ladder(4, 4.0, 4.3); ladder(12, 18.0, 4.3); ladder(15, 12.0, 4.3); ladder(1, 18.0, 4.3); ladder(8, 3.2, 4.3)
# 하프물범 조각 낭독대(가운데 열람실 가운데)
def seal_lectern(x, y):
    furn.cyl((x, y, 0), (x, y, 0.3), 1.1, "Lib_CreamShade", seg=20); furn.cyl((x, y, 0.3), (x, y, 0.36), 1.15, "Lib_Gold", seg=20)
    furn.sphere((x, y + 0.2, 1.25), (0.75, 0.62, 0.95), "Lib_SealStone", seg=18, rings=12)                     # 몸
    furn.sphere((x, y - 0.25, 2.05), (0.5, 0.45, 0.45), "Lib_SealStone", seg=16, rings=10)                     # 머리
    for s in (-1, 1):
        furn.sphere((x + s * 0.2, y - 0.66, 2.12), (0.07,) * 3, "Lib_Ink", seg=8, rings=5)
        furn.sphere((x + s * 0.62, y - 0.35, 1.3), (0.15, 0.32, 0.12), "Lib_SealStone", seg=10, rings=6, rot=Matrix.Rotation(s * 0.6, 3, "Y"))   # 앞지느러미(책을 받침)
    furn.sphere((x, y - 0.7, 1.95), (0.06, 0.05, 0.05), "Lib_Ink", seg=8, rings=5)
    furn.box(x, y - 0.75, 1.42, 1.0, 0.7, 0.06, "Lib_Gold", tilt=Matrix.Rotation(0.5, 3, "X"))                 # 금 책받침
    for s in (-1, 1): furn.box(x + s * 0.24, y - 0.8, 1.48, 0.46, 0.6, 0.05, "Lib_Paper", tilt=Matrix.Rotation(0.5, 3, "X") @ Matrix.Rotation(s * 0.12, 3, "Y"))
    col.cyl((x, y, 0), (x, y, 2.4), 1.15, "Lib_Cream", seg=12)
seal_lectern(0.0, 51.5)

# ── 알현실 쪽 계단 문(알현실 좌표: 입구 벽 x=0, y=-10 — 문이 +x 를 봄) ───────────────────
Fh = Frame(HALL_O, (1, 0, 0), (0, 1, 0)); hd = Builder(MATS, Fh); YD = -10.0
def hp(x, u, z): return (x, YD + u, z)
pr = arch_prof(1.4, 3.2, 1.1)
bm = bmesh.new(); vs = [bm.verts.new(Fh.P(0.03, YD + u, z)) for (u, z) in pr]; bm.faces.new(vs); vs2 = [bm.verts.new(Fh.P(0.025, YD + u, z)) for (u, z) in pr]; bm.faces.new(list(reversed(vs2)))
for f_ in bm.faces: f_.material_index = hd.M("Lib_Ink")
hd.merge(bm)
hd.tube([hp(0.1, u, z) for (u, z) in pr[1:-1]], 0.12, "Lib_Gold", sides=6)
for s in (-1, 1): hd.box(0.12, YD + s * 1.45, 1.6, 0.24, 0.28, 3.2, "Lib_Gold")
for k in range(6): hd.box(0.08 + 0.0, YD, 0.12 + k * 0.42, 0.06 + 0.0, 2.4 - k * 0.12, 0.08, "Lib_WoodLight")   # 안으로 오르는 계단 단(그림처럼)
for k in range(6): hd.box(0.07, YD, 0.31 + k * 0.42, 0.04, 2.4 - k * 0.12, 0.3, "Lib_WoodDark")
hd.box(0.2, YD, 4.75, 0.1, 1.5, 0.5, "Lib_Gold"); hd.box(0.26, YD, 4.75, 0.04, 1.2, 0.34, "Lib_DoorGreen")       # 현판(초록 바탕 금테)
for k in range(3): hd.box(0.29, YD - 0.3 + k * 0.3, 4.75, 0.02, 0.16, 0.24, ["Lib_Painting", "Lib_Painting2", "Lib_Paper"][k])   # 책 세 권 그림
hall_door = hd.done("LibraryHallDoor")

# ── UV(질감 재질만): 바닥·벽 = 상자 투영(미터 / 무늬 크기) · 책 = 벽을 따라 7.2m × 책장 높이 ───────
SIZE = {"Lib_Damask": 1.2, "Lib_Tile": 1.4, "Lib_Carpet": 1.0, "Lib_Wood": 1.6, "Lib_WoodDark": 1.6, "Lib_WoodLight": 1.6, "Lib_Paper": 1.2, "Lib_Cream": 1.2, "Lib_CreamShade": 1.2}   # 뒤 둘 = 짙은 나무·양피지(tools/castle_texture_art.py)
def uv_fix(o):
    me = o.data; uv = me.uv_layers.new(name="UVMap") if not me.uv_layers else me.uv_layers[0]
    names = [m.name for m in me.materials]
    for p in me.polygons:
        nm = names[p.material_index]
        if nm not in SIZE and nm != "Lib_Books": continue
        n = p.normal; cz = sum((me.vertices[i].co.z for i in p.vertices)) / len(p.vertices) - O.z
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co - O
            if abs(n.z) > 0.7: u, v = co.x, co.y
            elif abs(n.x) > abs(n.y): u, v = co.y * (1 if n.x < 0 else -1), co.z
            else: u, v = co.x * (1 if n.y > 0 else -1), co.z
            if nm == "Lib_Books":
                base = 0.15 if cz < GAL else GAL + 0.2; uv.data[li].uv = (u / 7.2, (co.z - base) / (GAL - 0.4 - 0.55 if cz < GAL else TOPW - GAL - 0.65))
            else: s = SIZE[nm]; uv.data[li].uv = (u / s, v / s)
ceilo = ceil.done("CastleLibrary_Ceiling")
objs = [ceilo, shell.done("CastleLibrary_Shell"), shelf.done("CastleLibrary_Shelves"), furn.done("CastleLibrary_Furniture")]
for o in objs: uv_fix(o)
colo = col.done("CastleLibrary_Collision")

# ── 표시 ──────────────────────────────────────────────────────
marks = []
def mark(name, p):
    e_ = bpy.data.objects.new(name, None); e_.empty_display_size = 0.5; e_.location = p; bpy.context.collection.objects.link(e_); marks.append(e_); return e_
mark("Mark_Arrive", F.P(0, 2.4, 0.06)); mark("Mark_ArriveLook", F.P(0, 20, 0.06)); mark("Mark_ExitDoor", F.P(0, 1.0, 0.06)); mark("Mark_LibraryCenter", F.P(0, 34, 0.06))
mark("Mark_Librarian", F.P(LIB[0] + 0.85, LIB[1], 1.0)); mark("Mark_LibrarianLook", F.P(0, LIB[1], 0.06))
BOOKS = [(-44.6, 60.2, GAL + 1.0),      # 1 왼쪽 열람실 2층 회랑 안쪽 구석(높은 층)
         (44.2, 47.0, GAL + 1.0),       # 2 오른쪽 열람실 2층(사다리로 닿는 책장 위)
         (-9.5, 60.6, 1.0),            # 3 가운데 열람실 1층 회랑 밑 뒤 구석(숨은 구석)
         (3.25, 3.4, 1.55),             # 4 본당 입구 쪽 열람 책상 위 책 더미 사이
         (-45.0, 33.2, 1.0)]            # 5 가로 홀 왼쪽 끝 높은 고딕 창 아래
for i, p in enumerate(BOOKS): mark(f"Mark_Book_{i + 1}", F.P(*p))
for i, (x, y) in enumerate(CH): mark(f"Mark_Chandelier_{i + 1}", F.P(x, y, 8.6))
mark("Mark_HallStair", Fh.P(1.6, YD, 0.06)); mark("Mark_HallStairLook", Fh.P(8.0, YD, 0.06))

allobj = objs + [colo, hall_door] + marks
bpy.ops.object.select_all(action="DESELECT")
for o in allobj: o.select_set(True)
os.makedirs(OUT, exist_ok=True); fbx = os.path.join(OUT, "CastleLibrary.fbx")
bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"MESH", "EMPTY"}, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE")
print("EXPORTED", fbx, f"{os.path.getsize(fbx) / 1e6:.2f} MB", {o.name: len(o.data.polygons) for o in objs + [colo, hall_door]})
os.makedirs(EXP, exist_ok=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(EXP, "CastleLibrary.blend"))

if "--preview" in sys.argv:
    colo.hide_render = True; hall_door.hide_render = True
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = int(os.environ.get("LIB_SAMPLES", "24")); sc.cycles.device = "CPU"; sc.cycles.use_denoising = True
    sc.view_settings.view_transform = "AgX"; sc.view_settings.exposure = -0.6; sc.render.resolution_x = 1280; sc.render.resolution_y = 720
    w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.95, 0.93, 0.88, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.25; sc.world = w
    for (x, y) in CH:
        Lp = bpy.data.objects.new("L", bpy.data.lights.new("L", "POINT")); Lp.data.energy = 1500; Lp.data.color = (1, 0.86, 0.66); Lp.data.shadow_soft_size = 1.5; Lp.location = F.P(x, y, 8.2); sc.collection.objects.link(Lp)
    for (x, y) in ((0, 4), (0, 28), (-30, 35), (30, 35), (-35, 46), (35, 46), (0, 45)):
        Lp = bpy.data.objects.new("F", bpy.data.lights.new("F", "POINT")); Lp.data.energy = 700; Lp.data.color = (1, 0.95, 0.88); Lp.data.shadow_soft_size = 3; Lp.location = F.P(x, y, 3.0); sc.collection.objects.link(Lp)
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam
    only = os.environ.get("LIB_SHOT")
    def shot(name, loc, tgt, lens):
        if only and only not in name: return
        cam.location = F.P(*loc); cam.data.lens = lens; cam.rotation_euler = (F.P(*tgt) - cam.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(PRE, name); bpy.ops.render.render(write_still=True)
    shot("castle_library_nave.png", (0, 1.2, 3.2), (0, 40, 4.5), 20)
    shot("castle_library_entrance.png", (0, 27, 3.4), (0, 0, 5.0), 22)
    shot("castle_library_room.png", (-27.5, 41.5, 7.2), (-40, 56, 2.0), 18)
    shot("castle_library_transept.png", (10, 33.5, 7.8), (-40, 37, 2.0), 18)
    shot("castle_library_middle.png", (0, 38.5, 3.2), (0, 62, 4.6), 20)
    # 사서 책상(미리보기 전용 — 사서 책갈피 모델 + 안경·책 소품을 발판 위에 세움, 내보내기에는 없음)
    if (not only or "librarian" in only) and os.path.exists(os.path.join(EXP, "Joraeng.glb")):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath=os.path.join(EXP, "Joraeng.glb"))
        for nm in ("LibrarianSpecs", "LibrarianBook"):
            fp = os.path.join(OUT, "..", "Npc", nm + ".fbx")
            if os.path.exists(fp): bpy.ops.import_scene.fbx(filepath=fp)
        new = [o for o in bpy.data.objects if o not in before]; root = bpy.data.objects.new("LibrarianRoot", None); sc.collection.objects.link(root)
        for o in new:
            if o.parent is None: o.parent = root
            if o.type == "MESH":
                for ms in o.material_slots:
                    if ms.material and "Scarf" in ms.material.name and ms.material.use_nodes: ms.material.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.16, 0.45, 0.27, 1)
        root.location = F.P(LIB[0] + 0.85, LIB[1], 0.97); root.rotation_euler = (0, 0, -math.pi / 2)
        shot("castle_library_librarian.png", (6.2, 33.2, 1.75), (LIB[0] + 0.6, LIB[1], 1.25), 30)
    # 조감(천장 · 위쪽 벽을 숨기고 위에서)
    if not only or "overview" in only:
        ceilo.hide_render = True
        cam.data.type = "ORTHO"; cam.data.ortho_scale = 100
        cam.location = F.P(0, 31, 90); cam.rotation_euler = (0, 0, 0)
        sc.render.filepath = os.path.join(PRE, "castle_library_overview.png"); bpy.ops.render.render(write_still=True)
