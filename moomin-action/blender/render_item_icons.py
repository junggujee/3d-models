"""아이템 아이콘(3D 일러스트) — 그림이 없는 아이템마다 작은 3D 소품을 만들어 투명 배경 256px 로 렌더.
출력: unity/Assets/Resources/ItemIcons/<id>.png (ItemIcons.Get 이 이 그림을 먼저 씀) · previews/item_icons_sheet.png(전체 모음)
이미 그림이 있는 것(장비·레이저 블레이더 등, 다른 build_* 가 만듦)은 건드리지 않음. --all 이면 여기 있는 것은 다시 그림.
스타일: Cycles · AgX · 3/4 위에서 · 정사영 자동 맞춤 · 해 + 부드러운 보조광 · 얇은 선(Freestyle 없이 윤곽은 재질 대비로).
실행: <bpy 파이썬> blender/render_item_icons.py [--all] [--only id,id]"""
import sys, os, math
import bpy, bmesh
from mathutils import Vector, Matrix, Euler
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
ICONS = os.path.join(ROOT, "unity", "Assets", "Resources", "ItemIcons"); PRE = os.path.join(ROOT, "previews")
os.makedirs(ICONS, exist_ok=True); os.makedirs(PRE, exist_ok=True)
ALL = "--all" in sys.argv
ONLY = None
if "--only" in sys.argv: ONLY = set(sys.argv[sys.argv.index("--only") + 1].split(","))

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True
sc.view_settings.view_transform = "Standard"   # 색이 바래지 않게(AgX 는 밝은 색을 하얗게 날림)
sc.render.film_transparent = True; sc.render.resolution_x = sc.render.resolution_y = 256; sc.render.image_settings.color_mode = "RGBA"
w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.78, 0.82, 0.9, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.9; sc.world = w
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 2.4; sun.data.angle = 0.25; sun.rotation_euler = (0.75, 0.25, 0.55); sc.collection.objects.link(sun)
fill = bpy.data.objects.new("Fill", bpy.data.lights.new("Fill", "AREA")); fill.data.energy = 150; fill.data.size = 4; fill.location = (-3, -2, 2.5); sc.collection.objects.link(fill)
fill.rotation_euler = (Vector((0, 0, 0)) - fill.location).to_track_quat("-Z", "Y").to_euler()
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = "ORTHO"

MATS = {}
def M(name, col, rough=0.45, metal=0.0, emit=0.0, trans=0.0, coat=0.0, film=0.0, alpha=1.0):
    key = name
    if key in MATS: return MATS[key]
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*col, 1); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if emit > 0: b.inputs["Emission Color"].default_value = (*col, 1); b.inputs["Emission Strength"].default_value = emit
    if trans > 0: b.inputs["Transmission Weight"].default_value = trans; b.inputs["IOR"].default_value = 1.45
    if coat > 0: b.inputs["Coat Weight"].default_value = coat
    if film > 0 and "Thin Film Thickness" in b.inputs: b.inputs["Thin Film Thickness"].default_value = film; b.inputs["Thin Film IOR"].default_value = 1.6
    if alpha < 1: b.inputs["Alpha"].default_value = alpha
    MATS[key] = m; return m
def rainbow(name):
    """보는 각도에 따라 일곱 빛깔이 도는 진주(가장자리로 갈수록 색이 바뀜)."""
    m = M(name, (1, 1, 1), rough=0.1, coat=1.0); nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    lw = nt.nodes.new("ShaderNodeLayerWeight"); lw.inputs["Blend"].default_value = 0.8
    ramp = nt.nodes.new("ShaderNodeValToRGB"); cr = ramp.color_ramp
    stops = [(0.0, (1.0, 0.9, 0.95)), (0.15, (1.0, 0.55, 0.7)), (0.32, (1.0, 0.85, 0.3)), (0.5, (0.4, 0.95, 0.55)), (0.68, (0.35, 0.7, 1.0)), (1.0, (0.7, 0.4, 1.0))]
    cr.elements[0].position, cr.elements[0].color = stops[0][0], (*stops[0][1], 1); cr.elements[1].position, cr.elements[1].color = stops[-1][0], (*stops[-1][1], 1)
    for pos, col in stops[1:-1]: e = cr.elements.new(pos); e.color = (*col, 1)
    nt.links.new(lw.outputs["Facing"], ramp.inputs["Fac"]); nt.links.new(ramp.outputs["Color"], b.inputs["Base Color"]); return m

ITEM_OBJS = {}; cur = None
def start(iid):
    global cur; cur = iid; ITEM_OBJS[iid] = []
def _fin(o, m, smooth=True):
    o.data.materials.append(m)
    if smooth:
        for p in o.data.polygons: p.use_smooth = True
    ITEM_OBJS[cur].append(o); return o
def _new(bm, name):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); return o
def sph(c, r, m, seg=32, rings=20, rot=(0, 0, 0)):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1.0)
    r3 = r if isinstance(r, (tuple, list)) else (r, r, r)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(c)) @ Euler(rot).to_matrix().to_4x4() @ Matrix.Diagonal((*r3, 1)), verts=bm.verts[:])
    return _fin(_new(bm, cur + "_s"), m)
def cyl(p0, p1, r0, r1, m, seg=24, smooth=True):
    a, b = Vector(p0), Vector(p1); d = b - a; bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r0, radius2=r1, depth=d.length)
    bmesh.ops.transform(bm, matrix=Matrix.Translation((a + b) / 2) @ Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4(), verts=bm.verts[:])
    return _fin(_new(bm, cur + "_c"), m, smooth)
def box(c, s, m, rot=(0, 0, 0), bevel=0.0):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(c)) @ Euler(rot).to_matrix().to_4x4() @ Matrix.Diagonal((*s, 1)), verts=bm.verts[:])
    o = _fin(_new(bm, cur + "_b"), m, False)
    if bevel > 0: md = o.modifiers.new("bv", "BEVEL"); md.width = bevel; md.segments = 3
    return o
def torus(c, R, r, m, rot=(0, 0, 0), seg=40, sides=14):
    bm = bmesh.new(); rows = []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        rows.append([bm.verts.new(Vector(((R + r * math.cos(t)) * math.cos(a), (R + r * math.cos(t)) * math.sin(a), r * math.sin(t)))) for t in [2 * math.pi * j / sides for j in range(sides)]])
    for i in range(seg):
        for j in range(sides): bm.faces.new((rows[i][j], rows[(i + 1) % seg][j], rows[(i + 1) % seg][(j + 1) % sides], rows[i][(j + 1) % sides]))
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(c)) @ Euler(rot).to_matrix().to_4x4(), verts=bm.verts[:])
    return _fin(_new(bm, cur + "_t"), m)
def star(c, R, r, depth, m, rot=(0, 0, 0), pts=5):
    bm = bmesh.new(); top = bm.verts.new(Vector((0, 0, depth))); bot = bm.verts.new(Vector((0, 0, -depth))); ring = []
    for k in range(pts * 2):
        a = math.pi / 2 + k * math.pi / pts; rr = R if k % 2 == 0 else r; ring.append(bm.verts.new(Vector((math.cos(a) * rr, math.sin(a) * rr, 0))))
    for k in range(pts * 2):
        n = (k + 1) % (pts * 2); bm.faces.new((top, ring[k], ring[n])); bm.faces.new((bot, ring[n], ring[k]))
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(c)) @ Euler(rot).to_matrix().to_4x4(), verts=bm.verts[:])
    return _fin(_new(bm, cur + "_st"), m, False)
def gem(c, r, m, rot=(0, 0, 0), sub=1):
    sx, sy, sz = (r, r, r * 1.35) if not isinstance(r, tuple) else r                # r 이 (x, y, z) 면 그대로 늘임
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(c)) @ Euler(rot).to_matrix().to_4x4() @ Matrix.Diagonal((sx, sy, sz, 1)), verts=bm.verts[:])
    return _fin(_new(bm, cur + "_g"), m, False)

# ── 재질 ────────────────────────────────────────────────
GLASS = M("Glass", (0.92, 0.96, 1.0), rough=0.05, trans=0.95, alpha=0.35); CORK = M("Cork", (0.62, 0.42, 0.24), rough=0.8)
GOLD = M("Gold", (1.0, 0.78, 0.32), rough=0.25, metal=1.0); BRONZE = M("Bronze", (0.72, 0.48, 0.26), rough=0.35, metal=1.0)
STEEL = M("Steel", (0.82, 0.85, 0.9), rough=0.2, metal=1.0); LEATHER = M("Leather", (0.36, 0.2, 0.1), rough=0.7); WOOD = M("Wood", (0.6, 0.38, 0.18), rough=0.7)
PEARL = rainbow("Pearl"); IVORY = M("Ivory", (0.95, 0.9, 0.78), rough=0.45)
BREAD = M("BreadCrust", (0.66, 0.36, 0.12), rough=0.6); CRUMB = M("Crumb", (0.9, 0.7, 0.4), rough=0.8)
HONEY = M("Honey", (0.95, 0.52, 0.04), rough=0.08, trans=0.25, coat=1.0); OIL = M("Oil", (0.95, 0.66, 0.12), rough=0.05, trans=0.3)
PAPER = M("Paper", (0.93, 0.88, 0.76), rough=0.9); STRING = M("String", (0.75, 0.25, 0.2), rough=0.8); BEAR = M("BearBrown", (0.45, 0.27, 0.13), rough=0.8)
CORE = M("Core", (1.0, 0.72, 0.08), rough=0.15, emit=0.9); RING_Y = M("RingYellow", (1.0, 0.8, 0.25), rough=0.2, emit=0.6)
BATB = M("BatBlue", (0.08, 0.5, 0.92), rough=0.35); BATG = M("BatGrip", (0.04, 0.04, 0.05), rough=0.25); SILVER = M("Silver", (0.88, 0.9, 0.94), rough=0.12, metal=1.0)
STARM = M("Star", (1.0, 0.78, 0.12), rough=0.25, emit=0.35); FIRE = M("Fire", (1.0, 0.36, 0.04), rough=0.4, emit=1.6); EMBER = M("Ember", (1.0, 0.62, 0.12), rough=0.4, emit=2.5)
DISH = M("Dish", (0.32, 0.3, 0.34), rough=0.5, metal=0.3); FEATHER = M("Feather", (0.86, 0.9, 0.96), rough=0.35, metal=0.4, coat=0.5)
RED = M("RedPotion", (0.85, 0.05, 0.08), rough=0.1, emit=0.25); BLUE = M("BluePotion", (0.1, 0.5, 0.95), rough=0.1, emit=0.25)
CORD = M("Cord", (0.82, 0.15, 0.2), rough=0.7); TASSEL = M("Tassel", (0.95, 0.75, 0.2), rough=0.7)

# ── 아이템마다 소품 ──────────────────────────────────────
def potion(liquid):
    sph((0, 0, 0.42), 0.42, GLASS); sph((0, 0, 0.41), 0.36, liquid); cyl((0, 0, 0.75), (0, 0, 1.08), 0.13, 0.13, GLASS)
    cyl((0, 0, 1.02), (0, 0, 1.22), 0.15, 0.17, CORK); sph((-0.15, -0.3, 0.6), 0.06, M("Shine", (1, 1, 1), rough=0.0, emit=2.0))
start("potion_red"); potion(RED)
start("potion_blue"); potion(BLUE)
start("bread")
sph((0, 0, 0.32), (0.75, 0.42, 0.34), BREAD); 
for k in range(3): box((-0.38 + 0.38 * k, -0.02, 0.62), (0.08, 0.36, 0.06), CRUMB, rot=(0, 0, 0.5), bevel=0.02)
start("dust_fire")
cyl((0, 0, 0), (0, 0, 0.12), 0.62, 0.7, DISH, seg=32)
for k in range(9):
    a = k * 2.4; r = 0.12 + 0.05 * (k % 4); sph((math.cos(a) * r * 1.6, math.sin(a) * r * 1.6, 0.2 + 0.04 * (k % 3)), 0.17 - 0.008 * k, FIRE, seg=12, rings=8)
for k in range(6): a = k * 1.05; sph((math.cos(a) * 0.3, math.sin(a) * 0.3, 0.55 + 0.12 * (k % 3)), 0.04, EMBER, seg=8, rings=6)
start("shard_star")
star((0, 0, 0.5), 0.62, 0.27, 0.2, STARM, rot=(1.25, 0.0, 0.25)); sph((0.25, -0.2, 0.95), 0.05, EMBER, seg=8, rings=6)
start("feather_silver")
v = sph((0, 0, 0.5), (0.2, 0.05, 0.62), FEATHER, rot=(0.0, 0.5, 0.0)); cyl((-0.38, 0, -0.18), (0.3, 0, 1.12), 0.025, 0.012, SILVER)
start("rainbow_pearl")
sph((0, 0, 0.55), 0.48, PEARL, seg=48, rings=32)
for k in range(6): a = k * math.pi / 3; sph((math.cos(a) * 0.55, math.sin(a) * 0.55, 0.05), (0.22, 0.12, 0.04), M("Shell", (0.95, 0.5, 0.68), rough=0.4), rot=(0, 0, a))
start("bear_bone")
cyl((-0.62, 0, 0.3), (0.62, 0, 0.3), 0.15, 0.15, IVORY)
for x in (-0.68, 0.68):
    for y in (-0.15, 0.15): sph((x, y, 0.3), 0.2, IVORY)
start("bear_oil")
cyl((0, 0, 0), (0, 0, 0.8), 0.42, 0.42, GLASS, seg=32); cyl((0, 0, 0.03), (0, 0, 0.66), 0.38, 0.38, OIL, seg=32)
cyl((0, 0, 0.8), (0, 0, 0.92), 0.36, 0.36, GLASS); sph((0, 0, 0.98), (0.5, 0.5, 0.12), PAPER, seg=24, rings=10); torus((0, 0, 0.9), 0.38, 0.025, STRING)
sph((0, -0.43, 0.38), (0.12, 0.02, 0.1), BEAR)
for k in range(3): sph((-0.1 + 0.1 * k, -0.43, 0.52), (0.035, 0.015, 0.035), BEAR, seg=10, rings=6)
start("ring_pearl")
torus((0, 0, 0.35), 0.48, 0.07, GOLD, rot=(1.25, 0, 0)); cyl((0, -0.12, 0.83), (0, -0.12, 0.92), 0.12, 0.16, GOLD); sph((0, -0.12, 1.02), 0.14, PEARL)
start("lucky_whale_ring")   # 2026-12 행운의 고래반지: 은 고리 + 파란 아기 고래(돌고래스톤)
WHALEB = M("LuckyWhale", (0.25, 0.62, 1.0), rough=0.15, emit=0.25, coat=0.8)
torus((0, 0, 0.35), 0.48, 0.07, SILVER, rot=(1.25, 0, 0)); cyl((0, -0.12, 0.83), (0, -0.12, 0.9), 0.1, 0.14, SILVER)
sph((0, -0.12, 1.02), 0.16, WHALEB); sph((-0.13, -0.12, 1.06), 0.11, WHALEB)
cyl((0.12, -0.12, 1.02), (0.3, -0.12, 1.14), 0.06, 0.03, WHALEB); sph((0.32, -0.12, 1.16), 0.06, WHALEB)
sph((-0.2, -0.24, 1.09), 0.025, M("LuckyEye", (0.02, 0.02, 0.04), rough=0.2))
start("charm_tremor")
gem((0, 0, 0.45), 0.28, CORE, rot=(0.2, 0.3, 0.4)); torus((0, 0, 0.45), 0.42, 0.03, CORD, rot=(1.3, 0, 0.2))
cyl((0, 0, 0.0), (0, 0, -0.45), 0.08, 0.13, TASSEL); torus((0, 0, 0.0), 0.09, 0.03, CORD)
for k in range(3): torus((0, 0, 0.45), 0.55 + 0.1 * k, 0.012, RING_Y, rot=(1.3 + 0.2 * k, 0.4 * k, 0))
start("mandu_core")
gem((0, 0, 0.5), 0.36, CORE, rot=(0.3, 0.2, 0.5), sub=1)
for k in range(3): torus((0, 0, 0.5), 0.55 + 0.08 * k, 0.018, RING_Y, rot=(1.1 + 0.35 * k, 0.3 * k, 0.5 * k))
start("bat_alloy")
o = cyl((-0.1, 0, 0.0), (0.0, 0, 0.9), 0.22, 0.25, BATB, seg=24)
for p in o.data.vertices:                                                       # 부러진 끝을 들쭉날쭉하게
    if p.co.z > 0.4: p.co.z += 0.12 * math.sin(p.co.x * 37 + p.co.y * 23)
cyl((-0.2, 0, -0.35), (-0.1, 0, 0.0), 0.14, 0.2, BATB); cyl((-0.32, 0, -0.85), (-0.2, 0, -0.35), 0.12, 0.13, BATG)
for k in range(4): torus((-0.32 + 0.03 * k, 0, -0.75 + 0.12 * k), 0.13, 0.025, BATG, rot=(0, -0.24, 0))
torus((-0.2, 0, -0.33), 0.135, 0.025, SILVER, rot=(0, -0.24, 0))
start("peanut_bread")
sph((-0.32, 0, 0.32), (0.42, 0.38, 0.32), CRUMB); sph((0.32, 0, 0.32), (0.42, 0.38, 0.32), CRUMB); sph((0, 0, 0.3), (0.3, 0.3, 0.26), CRUMB)
for k in range(5): box((-0.55 + 0.27 * k, -0.06, 0.62), (0.04, 0.3, 0.03), BREAD, rot=(0, 0, 0.6), bevel=0.01)
start("honey")
sph((0, 0, 0.45), (0.5, 0.5, 0.48), HONEY); cyl((0, 0, 0.82), (0, 0, 1.0), 0.32, 0.36, M("HoneyLid", (0.95, 0.85, 0.55), rough=0.7)); torus((0, 0, 0.84), 0.34, 0.03, STRING)
cyl((0.1, 0, 0.9), (0.55, -0.1, 1.45), 0.035, 0.035, WOOD); 
for k in range(3): torus((0.08 - 0.0 * k, 0, 0.82 - 0.07 * k), 0.09, 0.03, WOOD)
sph((0.32, -0.38, 0.42), (0.06, 0.06, 0.12), HONEY)
start("bear_honey")   # 곰꿀: 곰 얼굴 꿀단지(귀 두 개 · 주둥이) + 흘러내린 꿀
BEARC = M("BearPot", (0.78, 0.5, 0.28), rough=0.6); BEARW = M("BearMuzzle", (0.98, 0.93, 0.85), rough=0.6); INK = M("BearInk", (0.15, 0.08, 0.05), rough=0.5)
sph((0, 0, 0.45), (0.52, 0.48, 0.5), BEARC)
for x in (-0.36, 0.36): sph((x, 0, 0.9), (0.15, 0.1, 0.15), BEARC)
sph((0, -0.42, 0.38), (0.2, 0.12, 0.15), BEARW); sph((0, -0.53, 0.44), (0.06, 0.04, 0.045), INK)
for x in (-0.18, 0.18): sph((x, -0.43, 0.58), (0.045, 0.03, 0.045), INK)
cyl((0, 0, 0.9), (0, 0, 1.02), 0.3, 0.3, HONEY); sph((0, 0, 1.02), (0.3, 0.3, 0.1), HONEY)
for x in (-0.22, 0.15, 0.3): sph((x, -0.3, 0.86 - abs(x) * 0.5), (0.06, 0.06, 0.16), HONEY)
# ── 선착장 낚시 ──
EYEW = M("FishEyeW", (1, 1, 1), rough=0.3); EYEB = M("FishEyeB", (0.03, 0.03, 0.05), rough=0.2)
def fish(back, belly, L=1.5, H=0.5, fin=None):
    fin = fin or back; Z0 = 0.6
    sph((0, 0, Z0), (L / 2, 0.22, H / 2), back); sph((0.02, -0.02, Z0 - H * 0.12), (L / 2 * 0.93, 0.2, H / 2 * 0.7), belly)
    tx = -L / 2 + 0.02
    for sgn in (-1, 1): box((tx - 0.13, 0, Z0 + sgn * 0.13), (0.32, 0.05, 0.16), fin, rot=(0, sgn * 0.65, 0), bevel=0.03)
    box((-0.05, 0, Z0 + H / 2 - 0.02), (0.5, 0.04, 0.16), fin, bevel=0.03)
    ex = L / 2 * 0.62; ey = -0.22 * math.sqrt(max(0.05, 1 - (ex / (L / 2)) ** 2)) - 0.01
    sph((ex, ey, Z0 + H * 0.12), 0.07, EYEW); sph((ex + 0.01, ey - 0.05, Z0 + H * 0.12), 0.037, EYEB)
start("fish_anchovy"); fish(M("Anch", (0.5, 0.6, 0.72), rough=0.25, metal=0.6), M("AnchB", (0.88, 0.9, 0.95), rough=0.25, metal=0.4), L=1.5, H=0.32)
start("fish_mackerel"); MK = M("Mack", (0.15, 0.38, 0.55), rough=0.3, metal=0.3); fish(MK, M("MackB", (0.9, 0.92, 0.95), rough=0.3), L=1.6, H=0.48)
for k in range(5): box((-0.35 + 0.17 * k, -0.2, 0.72), (0.04, 0.03, 0.14), M("MackS", (0.05, 0.12, 0.2)), rot=(0, 0.4, 0))
start("fish_flounder"); FL = M("Flou", (0.55, 0.45, 0.32), rough=0.7)
sph((0, 0, 0.5), (0.75, 0.55, 0.12), FL, rot=(math.pi / 2 - 0.35, 0, 0)); box((-0.75, 0, 0.42), (0.3, 0.04, 0.35), FL, rot=(math.pi / 2 - 0.35, 0, 0), bevel=0.04)
for k in range(6): sph((-0.4 + 0.18 * k, -0.17 + 0.03 * (k % 2), 0.52 + 0.12 * (k % 3) - 0.1), 0.05, M("FlouDot", (0.35, 0.27, 0.18)))
for x in (0.25, 0.42): sph((x, -0.2, 0.78), 0.07, EYEW); sph((x, -0.25, 0.78), 0.035, EYEB)
start("fish_snapper"); fish(M("Snap", (0.95, 0.4, 0.42), rough=0.3), M("SnapB", (1.0, 0.82, 0.8), rough=0.3), L=1.4, H=0.72, fin=M("SnapF", (0.9, 0.3, 0.3), rough=0.4))
start("fish_salmon"); fish(M("Salm", (0.45, 0.5, 0.55), rough=0.35, metal=0.3), M("SalmB", (1.0, 0.55, 0.38), rough=0.4), L=1.7, H=0.55)
start("squid"); SQ = M("Squid", (0.98, 0.78, 0.82), rough=0.35, coat=0.6); SQD = M("SquidD", (0.9, 0.55, 0.62), rough=0.4)
sph((0, 0, 1.05), (0.32, 0.3, 0.55), SQ); star((0, 0, 1.55), 0.42, 0.1, 0.1, SQ, pts=2, rot=(math.pi / 2, 0, 0))
for k in range(8):
    a_ = -0.9 + k * 0.26; cyl((0.1 * math.sin(a_), 0, 0.55), (0.55 * math.sin(a_), -0.05 * (k % 2), 0.05 + 0.08 * (k % 3)), 0.07, 0.03, SQD)
for x in (-0.12, 0.12): sph((x, -0.27, 0.88), 0.07, EYEW); sph((x, -0.33, 0.88), 0.035, EYEB)
start("fishing_rod"); cyl((-0.6, 0, 0.1), (0.7, 0, 1.6), 0.05, 0.02, M("Bamboo", (0.75, 0.62, 0.3), rough=0.5)); cyl((-0.6, 0, 0.1), (-0.35, 0, 0.39), 0.07, 0.07, LEATHER)
for k in range(4): torus((-0.2 + 0.3 * k, 0, 0.27 + 0.34 * k), 0.055, 0.015, WOOD, rot=(0, -0.85, 0))
torus((-0.28, -0.1, 0.32), 0.12, 0.04, STEEL, rot=(math.pi / 2, 0, 0)); cyl((0.7, 0, 1.6), (0.75, 0, 0.55), 0.006, 0.006, PAPER)
sph((0.75, 0, 0.55), 0.09, STRING); sph((0.75, 0, 0.46), 0.08, PAPER)
start("honey_peanut_bread")
sph((-0.32, 0, 0.32), (0.42, 0.38, 0.32), CRUMB); sph((0.32, 0, 0.32), (0.42, 0.38, 0.32), CRUMB); sph((0, 0, 0.3), (0.3, 0.3, 0.26), CRUMB)
sph((-0.3, 0, 0.56), (0.36, 0.32, 0.12), HONEY); sph((0.3, 0, 0.56), (0.36, 0.32, 0.12), HONEY); sph((0.0, 0, 0.5), (0.24, 0.24, 0.1), HONEY)
for x in (-0.45, 0.2, 0.52): sph((x, -0.34, 0.36), (0.05, 0.05, 0.12), HONEY)
sph((0.15, -0.2, 0.75), 0.05, M("Spark", (1, 0.95, 0.7), emit=4.0))
start("key_old")
torus((-0.55, 0, 0.3), 0.28, 0.07, BRONZE, rot=(math.pi / 2, 0, 0)); cyl((-0.27, 0, 0.3), (0.72, 0, 0.3), 0.06, 0.06, BRONZE)
for x in (0.45, 0.62): box((x, 0, 0.12), (0.08, 0.1, 0.3), BRONZE, bevel=0.01)
def sword(edge):
    box((0, 0, 1.0), (0.18, 0.05, 1.5), STEEL, bevel=0.02); star((0, 0, 1.78), 0.09, 0.09, 0.025, STEEL, pts=2, rot=(math.pi / 2, 0, 0))
    for sx in (-1, 1): box((sx * 0.085, 0, 1.0), (0.05, 0.065, 1.42), edge)   # 양쪽 날 빛깔
    box((0, 0, 0.2), (0.62, 0.12, 0.1), GOLD, bevel=0.02)
    cyl((0, 0, 0.15), (0, 0, -0.32), 0.06, 0.06, LEATHER); sph((0, 0, -0.38), 0.1, GOLD)
start("sword_spark"); sword(M("EdgeGold", (1.0, 0.75, 0.1), emit=1.0))
start("sword_frost"); sword(M("EdgeIce", (0.25, 0.7, 1.0), emit=1.0))
start("sword_ember"); sword(M("EdgeEmber", (0.95, 0.16, 0.03), emit=0.5))
def ore(col_mat, n=5, sapph=False):
    rock_m = M("OreRock", (0.2, 0.15, 0.12), rough=0.95)
    gem((0, 0, 0.42), 0.42, rock_m, rot=(0.3, 0.2, 0.4), sub=1)
    for k in range(n):
        a = k * 2.2; gem((0.33 * math.cos(a), 0.33 * math.sin(a) - 0.1, 0.5 + 0.18 * math.sin(k * 1.7)), 0.12 + 0.03 * (k % 2), col_mat, rot=(k, k * 0.5, 0), sub=1 if sapph else 0)
start("stone_rubble"); gem((0, 0, 0.35), 0.38, M("Rubble", (0.26, 0.21, 0.17), rough=0.95), rot=(0.3, 0.2, 0.4), sub=1); gem((0.38, 0.1, 0.2), 0.22, M("Rubble", (0.55, 0.45, 0.38)), rot=(1, 0.4, 0), sub=1)
start("ore_copper"); ore(M("Copper", (0.85, 0.42, 0.18), rough=0.3, metal=0.8))
start("ore_iron"); ore(M("IronOre", (0.42, 0.43, 0.48), rough=0.35, metal=0.8))
start("ore_silver"); ore(M("SilverOre", (0.88, 0.9, 0.95), rough=0.2, metal=1.0))
start("dolphin_stone")
DSM = M("DolphinStone", (0.2, 0.55, 1.0), rough=0.05, emit=0.35)
sph((0, 0, 0.5), (0.62, 0.3, 0.38), DSM, rot=(0, 0.15, 0)); sph((0.62, 0, 0.42), (0.28, 0.16, 0.12), DSM)                 # 몸 · 주둥이
sph((-0.15, 0, 0.88), (0.18, 0.06, 0.2), DSM, rot=(0, -0.4, 0)); sph((-0.75, 0.0, 0.62), (0.12, 0.05, 0.26), DSM, rot=(0, 0.7, 0))   # 등지느러미 · 꼬리
for sy in (-0.2, 0.2): sph((-0.82, sy, 0.8), (0.18, 0.06, 0.08), DSM, rot=(0, 0.3, 0))
for sy in (-1, 1): sph((0.38, sy * 0.24, 0.58), (0.045, 0.03, 0.045), M("DSEye", (0.02, 0.02, 0.05), rough=0.2))
start("prison_pickaxe")
cyl((0, 0, -0.9), (0, 0, 0.75), 0.06, 0.06, WOOD); o = cyl((-0.75, 0, 0.72), (0.75, 0, 0.72), 0.07, 0.07, M("PickIron", (0.45, 0.45, 0.5), rough=0.35, metal=0.9))
for v in o.data.vertices: v.co.z -= 0.25 * (abs(v.co.x) / 0.75) ** 2
box((0, 0, 0.72), (0.2, 0.18, 0.2), M("PickIron", (0.45, 0.45, 0.5)), bevel=0.02)
# ── 황제오리 이야기(하프프 ↔ 천상국): 여왕의 친서 · 황제의 답신 · 뇌황의 흰 깃
start("queen_letter")   # 하얀 봉투 + 하프물범 얼굴 파란 밀랍 봉인 + 금 테
PAPER = M("LetterPaper", (0.96, 0.94, 0.88), rough=0.7); box((0, 0, 0.5), (1.5, 0.06, 1.0), PAPER, bevel=0.03)
o = box((0, -0.04, 0.78), (1.5, 0.04, 0.7), PAPER, rot=(0, 0, 0)); [setattr(v.co, "z", v.co.z - 0.35 * (1 - abs(v.co.x) / 0.75)) for v in o.data.vertices if v.co.z < 0]
cyl((0, -0.09, 0.55), (0, -0.14, 0.55), 0.22, 0.2, M("SealBlue", (0.2, 0.42, 0.85), rough=0.3))
sph((0, -0.15, 0.58), (0.1, 0.03, 0.085), M("SealSeal", (0.95, 0.96, 1.0), rough=0.5))
LG = M("LetterGold", (0.95, 0.75, 0.3), rough=0.25, metal=1.0)
for zz in (0.06, 0.94): box((0, -0.035, zz), (1.42, 0.01, 0.04), LG)
for xx in (-0.69, 0.69): box((xx, -0.035, 0.5), (0.04, 0.01, 0.9), LG)
start("emperor_reply")  # 금 막대에 감긴 하늘색 두루마리 + 번개 금 봉인
SCR = M("ScrollSky", (0.72, 0.88, 1.0), rough=0.6); cyl((-0.85, 0, 0.5), (0.85, 0, 0.5), 0.32, 0.32, SCR)
for sx in (-1, 1): cyl((sx * 0.85, 0, 0.5), (sx * 1.0, 0, 0.5), 0.1, 0.1, M("ScrollGold", (0.95, 0.75, 0.3), rough=0.25, metal=1.0)); sph((sx * 1.05, 0, 0.5), (0.13, 0.13, 0.13), M("ScrollGold", (0.95, 0.75, 0.3)))
box((0, -0.3, 0.5), (0.18, 0.05, 0.5), M("BoltGold", (1.0, 0.85, 0.3), rough=0.2, metal=1.0, emit=0.6), rot=(0, 0.45, 0))
cyl((0, -0.28, 0.5), (0, -0.36, 0.5), 0.17, 0.17, M("SealPurple", (0.4, 0.15, 0.6), rough=0.3))
start("thunder_plume")  # 황제의 흰 깃(살짝 휜 깃대 + 깃) + 금 고리 + 하늘빛 번개 무늬
FE = M("PlumeWhite", (0.97, 0.96, 0.93), rough=0.85)
for k in range(9):
    t = k / 8; sph((0.05 * math.sin(t * 2.4), 0, 0.15 + 1.3 * t), (0.26 * math.sin(math.pi * (0.15 + 0.8 * t)) + 0.04, 0.03, 0.12), FE)
cyl((0, 0, -0.2), (0.03, 0, 1.5), 0.025, 0.012, M("PlumeShaft", (0.9, 0.85, 0.7), rough=0.6))
torus((0, 0, 0.05), 0.07, 0.025, M("PlumeGold", (0.95, 0.75, 0.3), rough=0.25, metal=1.0), seg=20, sides=8)
for (z0, dx) in ((0.45, 0.05), (0.68, -0.05), (0.91, 0.05)): box((dx, -0.16, z0), (0.07, 0.03, 0.3), M("PlumeBolt", (0.3, 0.75, 1.0), rough=0.3, emit=1.5), rot=(0, 0.6 * (1 if dx > 0 else -1), 0))
# ── 황제오리 드랍 · 고래 석방 사슬(뇌운 결정 · 삼지창 조각 · 뇌정 검 · 서릿발 · 명령서 · 열쇠 · 서약서)
start("thunder_crystal")   # 하늘빛 결정 무더기 + 안쪽 번개 빛
TC = M("ThunderCrystal", (0.18, 0.45, 1.0), rough=0.08, emit=0.3)
gem((0, 0, 0.55), (0.26, 0.26, 0.62), TC, rot=(0.1, 0.15, 0), sub=0); gem((0.32, 0.05, 0.35), (0.16, 0.16, 0.4), TC, rot=(0.2, -0.5, 0.3), sub=0); gem((-0.3, 0.02, 0.32), (0.15, 0.15, 0.34), TC, rot=(-0.1, 0.55, 0.2), sub=0)
box((0, -0.27, 0.6), (0.08, 0.02, 0.38), M("CrystalBolt", (1.0, 0.95, 0.5), emit=4.0), rot=(0, 0.5, 0))
start("trident_shard")     # 금빛 삼지창 끝(가운데 긴 날 + 양쪽 휜 날) 부러진 자리
TG = M("TridentGold", (1.0, 0.78, 0.25), rough=0.2, metal=1.0, emit=0.15)
star((0, 0, 1.2), 0.12, 0.12, 0.05, TG, pts=2, rot=(math.pi / 2, 0, 0)); box((0, 0, 0.75), (0.13, 0.06, 0.85), TG, bevel=0.02)
for sx in (-1, 1):
    o = box((sx * 0.32, 0, 0.75), (0.1, 0.05, 0.6), TG, bevel=0.015, rot=(0, -sx * 0.18, 0)); star((sx * 0.38, 0, 1.08), 0.09, 0.09, 0.04, TG, pts=2, rot=(math.pi / 2, 0, 0))
box((0, 0, 0.36), (0.8, 0.1, 0.12), TG, bevel=0.03); gem((0, 0.0, 0.18), (0.2, 0.08, 0.16), M("Break", (0.75, 0.55, 0.2), rough=0.6, metal=0.6), sub=0)
sph((0, -0.08, 0.36), 0.07, M("TridentGem", (0.3, 0.6, 1.0), rough=0.05, emit=1.0))
start("sword_thunder"); sword(M("EdgeThunder", (1.0, 0.8, 0.05), emit=0.8))
box((0.0, -0.06, 1.15), (0.06, 0.02, 0.5), M("SwordBolt", (0.6, 0.85, 1.0), emit=4.0), rot=(0, 0.4, 0))
start("frost_shard")       # 서리 낀 얼음 조각들
FS = M("FrostShard", (0.42, 0.78, 1.0), rough=0.05, emit=0.15)
gem((0, 0, 0.55), (0.2, 0.18, 0.7), FS, rot=(0.05, -0.2, 0.3), sub=0); gem((0.3, 0.02, 0.3), (0.14, 0.13, 0.42), FS, rot=(0.3, 0.6, 0), sub=0); gem((-0.28, 0.0, 0.28), (0.13, 0.12, 0.36), FS, rot=(-0.2, -0.7, 0.4), sub=0)
for k in range(6): sph((0.45 * math.cos(k), -0.2, 0.08 + 0.05 * (k % 3)), 0.05, M("Frost", (0.97, 0.99, 1.0), rough=0.9))
start("sword_rime"); sword(M("EdgeRime", (0.3, 0.75, 1.0), emit=0.6))
for k in range(5): sph((0.11 * (1 if k % 2 else -1), -0.04, 0.6 + 0.25 * k), 0.045, M("Rime", (0.97, 0.99, 1.0), rough=0.9))
start("release_order")     # 펼친 두루마리 + 여왕 옥새(파란 하프물범 얼굴) + 고래 그림
RP = M("OrderPaper", (0.96, 0.92, 0.8), rough=0.7); box((0, 0, 0.6), (1.1, 0.03, 1.2), RP)
for zz in (0.0, 1.2): cyl((-0.65, 0, zz), (0.65, 0, zz), 0.09, 0.09, M("OrderRod", (0.5, 0.3, 0.15), rough=0.6)); [sph((sx * 0.68, 0, zz), 0.1, M("OrderGold", (0.95, 0.75, 0.3), rough=0.25, metal=1.0)) for sx in (-1, 1)]
sph((-0.12, -0.03, 0.8), (0.32, 0.02, 0.14), M("OrderWhale", (0.3, 0.55, 0.9), rough=0.5)); sph((0.22, -0.03, 0.86), (0.08, 0.02, 0.12), M("OrderWhale", (0.3, 0.55, 0.9)), rot=(0, 0.6, 0))
for k in range(4): box((0, -0.025, 0.55 - k * 0.1), (0.8 - 0.12 * (k % 2), 0.005, 0.025), M("Ink", (0.15, 0.12, 0.1), rough=0.9))
cyl((0.3, -0.03, 0.2), (0.3, -0.08, 0.2), 0.16, 0.15, M("SealRed", (0.8, 0.15, 0.15), rough=0.3))
start("frost_key")         # 얼음 열쇠 + 서리 고리 끈
FK = M("FrostKey", (0.38, 0.72, 1.0), rough=0.08, emit=0.2)
torus((-0.55, 0, 0.3), 0.28, 0.08, FK, rot=(math.pi / 2, 0, 0)); cyl((-0.27, 0, 0.3), (0.72, 0, 0.3), 0.07, 0.07, FK)
for x in (0.42, 0.6): gem((x, 0, 0.1), (0.07, 0.07, 0.2), FK, sub=0)
star((-0.55, -0.02, 0.3), 0.14, 0.06, 0.04, M("Snow", (0.97, 0.99, 1.0), rough=0.6, emit=0.4), rot=(math.pi / 2, 0, 0), pts=6)
start("alliance_pact")     # 금테 서약서 + 도장 세 개(번개 금 · 물방울 파랑 · 하프 흰색)
AP = M("PactPaper", (0.98, 0.95, 0.86), rough=0.7); box((0, 0, 0.6), (1.2, 0.04, 1.3), AP, bevel=0.02)
AG = M("PactGold", (0.95, 0.75, 0.3), rough=0.25, metal=1.0)
for zz in (0.0, 1.2): box((0, -0.03, zz + 0.03), (1.14, 0.01, 0.05), AG)
for xx in (-0.57, 0.57): box((xx, -0.03, 0.6), (0.05, 0.01, 1.18), AG)
for k, (col, xx) in enumerate((((1.0, 0.8, 0.2), -0.36), ((0.25, 0.5, 0.95), 0.0), ((0.94, 0.95, 1.0), 0.36))):
    cyl((xx, -0.03, 0.3), (xx, -0.1, 0.3), 0.15, 0.14, M("PactSeal%d" % k, col, rough=0.3, emit=0.2))
for k in range(4): box((0, -0.025, 1.0 - k * 0.12), (0.85, 0.005, 0.025), M("Ink", (0.15, 0.12, 0.1)))
TILT = {"sword_spark": (0, 0.7, 0), "sword_frost": (0, 0.7, 0), "sword_ember": (0, 0.7, 0), "bat_alloy": (0, 0.5, 0), "key_old": (0, 0, 0.4), "feather_silver": (0, 0.2, 0), "prison_pickaxe": (0, 0.7, 0), "thunder_plume": (0, 0.5, 0), "sword_thunder": (0, 0.7, 0), "sword_rime": (0, 0.7, 0), "frost_key": (0, 0, 0.4)}

# ── 렌더 ────────────────────────────────────────────────
done = []
for iid, objs in ITEM_OBJS.items():
    out = os.path.join(ICONS, iid + ".png")
    if ONLY is not None and iid not in ONLY: continue
    if os.path.exists(out) and not ALL and ONLY is None: print("건너뜀(이미 있음)", iid); continue
    for o in sc.objects:
        if o.type == "MESH": o.hide_render = o not in objs
    if iid in TILT:                                                             # 길쭉한 것은 대각선으로 눕힘
        for o in objs: o.matrix_world = Euler(TILT[iid]).to_matrix().to_4x4() @ o.matrix_world
    bpy.context.view_layer.update()
    d = Vector((0.62, -1.0, 0.62)).normalized()
    pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
    c = sum(pts, Vector()) / len(pts); mn = Vector([min(p[k] for p in pts) for k in range(3)]); mx = Vector([max(p[k] for p in pts) for k in range(3)]); c = (mn + mx) / 2
    cam.location = c + d * 10; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler(); bpy.context.view_layer.update()
    inv = cam.matrix_world.inverted(); loc = [inv @ p for p in pts]
    ext = max(max(p.x for p in loc) - min(p.x for p in loc), max(p.y for p in loc) - min(p.y for p in loc))
    cx = (max(p.x for p in loc) + min(p.x for p in loc)) / 2; cy = (max(p.y for p in loc) + min(p.y for p in loc)) / 2
    cam.location = cam.matrix_world @ Vector((cx, cy, 0)); cam.data.ortho_scale = ext * 1.18
    sc.render.filepath = out; bpy.ops.render.render(write_still=True); done.append(iid); print("✔ 아이콘", iid)

# 전체 모음(가방 칸처럼)
try:
    from PIL import Image, ImageDraw
    files = sorted(f for f in os.listdir(ICONS) if f.endswith(".png"))
    cols = 8; rows = (len(files) + cols - 1) // cols; S = 140
    sheet = Image.new("RGBA", (cols * S + 20, rows * S + 20), (40, 34, 28, 255)); dr = ImageDraw.Draw(sheet)
    for k, f in enumerate(files):
        x, y = 10 + (k % cols) * S, 10 + (k // cols) * S
        dr.rounded_rectangle((x + 4, y + 4, x + S - 4, y + S - 4), 10, fill=(150, 138, 118, 255), outline=(110, 92, 64, 255), width=3)
        im = Image.open(os.path.join(ICONS, f)).convert("RGBA").resize((S - 22, S - 22)); sheet.alpha_composite(im, (x + 11, y + 11))
    sheet.save(os.path.join(PRE, "item_icons_sheet.png")); print("✔ sheet", len(files))
except Exception as e:
    print("모음 생략:", e)
