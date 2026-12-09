"""민미(서 있는 모습) 모델 + 뼈대 + 애니메이션(Idle, Walk, Run, Roll, Guard, Attack1~3, Hit, Death)을 만들어 exports/ 에 FBX·GLB·blend 로 내보냄.
실행: python build_moomin.py [--preview]
"""
import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
from lib import *

OUT = os.path.join(os.path.dirname(__file__), "..", "exports")
PRE = os.path.join(os.path.dirname(__file__), "..", "previews")
reset_scene()

FUR = mat("Moomin_Fur", (0.96, 0.95, 0.92), rough=1.0, sheen=1.0)
RING = mat("Moomin_EyeRing", (0.96, 0.94, 0.9), rough=1.0)
BLUE = mat("Moomin_EyeBlue", (0.10, 0.34, 0.70), rough=1.0)  # 광택 없는 부드러운 자수 느낌
BROW = mat("Moomin_Brow", (0.35, 0.15, 0.11), rough=1.0)
MATS = [FUR, RING, BLUE, BROW]
I_FUR, I_RING, I_BLUE, I_BROW = 0, 1, 2, 3

# ── 뼈대 (Blender 좌표, 앞 = -Y) ─────────────────────
def bn(*a): return T(*a)
BONES = [
    ("root",    None,    bn(0, 0, 0),        bn(0, 0.25, 0)),
    ("hips",    "root",  bn(0, 0.5, 0),      bn(0, 0.95, 0)),
    ("head",    "hips",  bn(0, 1.2, 0),      bn(0, 2.15, 0)),
    ("ear.L",   "head",  bn(0.38, 1.95, 0),  bn(0.5, 2.2, 0)),
    ("ear.R",   "head",  bn(-0.38, 1.95, 0), bn(-0.5, 2.2, 0)),
    ("eye.L",   "head",  bn(0.2, 1.62, 0.45), bn(0.2, 1.75, 0.45)),
    ("eye.R",   "head",  bn(-0.2, 1.62, 0.45), bn(-0.2, 1.75, 0.45)),
    ("arm.L",   "hips",  bn(0.55, 1.25, 0.05), bn(0.62, 0.7, 0.12)),
    ("arm.R",   "hips",  bn(-0.55, 1.25, 0.05), bn(-0.62, 0.7, 0.12)),
    ("hand.R",  "arm.R", bn(-0.62, 0.7, 0.12), bn(-0.62, 0.55, 0.14)),  # 검 소켓
    ("leg.L",   "hips",  bn(0.27, 0.32, 0.2), bn(0.27, 0.0, 0.2)),
    ("leg.R",   "hips",  bn(-0.27, 0.32, 0.2), bn(-0.27, 0.0, 0.2)),
    ("tail1",   "hips",  bn(0, 0.4, -0.42),  bn(0, 0.45, -0.58)),
    ("tail2",   "tail1", bn(0, 0.45, -0.58), bn(0, 0.62, -0.68)),
]
arm = make_armature("MoominRig", BONES)

# ── 몸 조각들 (각 조각은 한 뼈에 100% 결합 → 인형처럼 단단하게 움직임) ──
parts = []
def add(name, bm, bone): parts.append(to_object(name, bm, MATS, bone))

HC, HR = (0, 1.62, 0), (0.56, 0.5, 0.5)
add("body", ellipsoid((0, 0.8, -0.02), (0.52, 0.78, 0.46), fuzz=0.02, seed=1, seg=48, rings=32), "hips")
add("head", ellipsoid(HC, HR, fuzz=0.02, seed=2, seg=56, rings=36), "head")
add("snout", ellipsoid((0, 1.42, 0.3), (0.44, 0.27, 0.3), fuzz=0.015, seed=3), "head")
for s, side in ((1, "L"), (-1, "R")):
    add(f"leg.{side}", ellipsoid((0.27 * s, 0.14, 0.2), (0.17, 0.14, 0.26), fuzz=0.012, seed=4 + s, seg=32, rings=20), f"leg.{side}")
    add(f"arm.{side}", ellipsoid((0.6 * s, 0.95, 0.1), (0.15, 0.34, 0.15), rot=(0, 0, 0.12 * -s), fuzz=0.012, seed=6 + s, seg=32, rings=22), f"arm.{side}")
    # 귀: 머리 위 양끝
    ex, ey, ez = 0.36 * s, 2.04, -0.02
    add(f"ear.{side}", ellipsoid((ex, ey, ez), (0.085, 0.12, 0.07), rot=(0.1, 0, -0.4 * s * -1), fuzz=0.008, seed=8 + s, seg=24, rings=16), f"ear.{side}")

def on_head(phi, th, off=0.0):
    d = Vector((math.cos(th) * math.sin(phi), math.sin(th), math.cos(th) * math.cos(phi)))
    p = Vector(HC) + Vector((d.x * HR[0], d.y * HR[1], d.z * HR[2]))
    n = Vector((d.x / HR[0], d.y / HR[1], d.z / HR[2])).normalized()
    return p + n * off, n

for s, side in ((1, "L"), (-1, "R")):
    # 눈: 흰 테두리 + 파란 자수 (눈 사이 넓고 둥근 세로 타원)
    p, n = on_head(0.4 * s, 0.1, 0.0); pb, nb = T(*p), Vector((n.x, -n.z, n.y)).normalized()
    add(f"eyering.{side}", oriented_disc(pb, nb, 0.118 * K * 1.0, 0.14 * K, 0.012 * K, I_RING), f"eye.{side}")
    add(f"eyeblue.{side}", oriented_disc(pb + nb * 0.004, nb, 0.083 * K, 0.093 * K, 0.012 * K, I_BLUE), f"eye.{side}")
    # 눈썹: 가늘고 긴 곡선, 바깥쪽이 처짐
    p, n = on_head(0.42 * s, 0.55, 0.0); pb, nb = T(*p), Vector((n.x, -n.z, n.y)).normalized()
    right = Vector((0, 0, 1)).cross(nb).normalized(); up = nb.cross(right)
    pts = [pb + right * (-0.065 * s * K) + up * (0.012 * K), pb + up * (0.02 * K), pb + right * (0.07 * s * K) + up * (-0.025 * K)]
    # 곡선을 부드럽게 보간
    smooth = [(1 - t) ** 2 * pts[0] + 2 * (1 - t) * t * pts[1] + t * t * pts[2] for t in [i / 8 for i in range(9)]]
    bm, _ = tube(smooth, lambda t: 0.0055 * K * 1.3, sides=6, mat_idx=I_BROW)
    add(f"brow.{side}", bm, "head")

# 꼬리: 가늘게 뒤로 뻗었다가 위로 말림(끝이 가늘어짐) + 끝 털뭉치. 앞 절반 tail1, 뒤 절반 tail2
tp = [T(*a) for a in [(0, 0.4, -0.42), (0, 0.42, -0.52), (0, 0.5, -0.62), (0, 0.62, -0.68), (0, 0.8, -0.66), (0, 0.95, -0.6)]]
samples = tp
bm, rings = tube(samples, lambda t: (0.055 - 0.032 * t) * K, sides=8, mat_idx=I_FUR)
tail_ob = to_object("tail", bm, MATS)
n = len(tail_ob.data.vertices); half = n // 2
tail_ob.vertex_groups.new(name="tail1").add(list(range(0, half)), 1.0, "REPLACE")
tail_ob.vertex_groups.new(name="tail2").add(list(range(half, n)), 1.0, "REPLACE")
parts.append(tail_ob)
add("tailtip", ellipsoid((0, 0.97, -0.58), (0.035, 0.045, 0.035), seg=16, rings=10, fuzz=0.005), "tail2")

body = join(parts, "Moomin")
box_uv(body, 0.6)   # 양털 질감(Wool_*) 밀도: 타일 한 장 = 0.6m — 눈 · 눈썹 천(Felt)은 Unity 쪽에서 타일링 값으로 맞춤(docs/TEXTURES.md)
bind(body, arm)

# ── 애니메이션 ───────────────────────────────────────
X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)
def E(b, ax, a): return rot_world(arm, b, ax, a)

def anim(name, length, build, loop=True):
    act = new_action(arm, name, length); build(act); finish_action(arm, act, loop)
    act.frame_start, act.frame_end = 1, length
    return act

def idle(act):  # 숨쉬기 · 머리 갸웃 · 꼬리 살랑 · 눈 깜빡 (60f)
    for f in (1, 31, 61):
        k = (f - 1) / 30
        br = 1 + 0.02 * (math.sin(k * math.pi) if f == 31 else 0)
        key(arm, "hips", f, scale=Vector((1, br, 1)))
        key(arm, "head", f, rot=E("head", Z, (0.08 if f == 31 else -0.04)))
        key(arm, "tail1", f, rot=E("tail1", Z, (0.35 if f == 31 else -0.2)))
        key(arm, "arm.L", f, rot=E("arm.L", X, 0.04 if f == 31 else 0)); key(arm, "arm.R", f, rot=E("arm.R", X, -0.04 if f == 31 else 0))
        key(arm, "ear.L", f, rot=E("ear.L", Y, 0.1 if f == 31 else 0)); key(arm, "ear.R", f, rot=E("ear.R", Y, -0.1 if f == 31 else 0))
    for f, s in ((1, 1), (44, 1), (47, 0.08), (50, 1), (61, 1)):
        for e in ("eye.L", "eye.R"): key(arm, e, f, scale=Vector((1, s, 1)))

def walk(speed):
    def b(act):  # 뒤뚱뒤뚱 걷기(몸 좌우 흔들림) (30f)
        a = 0.55 * speed
        for f in (1, 8, 16, 23, 31):
            ph = (f - 1) / 30 * 2 * math.pi
            sw = math.sin(ph)
            key(arm, "leg.L", f, rot=E("leg.L", X, a * sw)); key(arm, "leg.R", f, rot=E("leg.R", X, -a * sw))
            key(arm, "arm.L", f, rot=E("arm.L", X, -0.5 * speed * sw)); key(arm, "arm.R", f, rot=E("arm.R", X, 0.5 * speed * sw))
            key(arm, "hips", f, rot=E("hips", Z, 0.12 * sw) , loc=Vector((0, 0, 0.03 * abs(math.cos(ph)) * speed)))
            key(arm, "head", f, rot=E("head", Z, -0.1 * sw))
            key(arm, "tail1", f, rot=E("tail1", Z, 0.4 * math.sin(ph + 1)))
    return b

def attack(a_up, a_hit, tw, length=24):  # 검을 올렸다가 내려침
    def b(act):
        t = length / 24
        f = lambda x: max(1, round(x * t))
        key(arm, "arm.R", 1, rot=E("arm.R", X, 0)); key(arm, "hips", 1, rot=E("hips", Z, 0))
        key(arm, "arm.R", f(7), rot=E("arm.R", X, -a_up)); key(arm, "hips", f(7), rot=E("hips", Z, -tw * 0.6), loc=Vector((0, 0.04, 0)))
        key(arm, "arm.R", f(11), rot=E("arm.R", X, -a_hit)); key(arm, "hips", f(11), rot=E("hips", Z, tw), loc=Vector((0, -0.1, 0)))
        key(arm, "head", f(11), rot=E("head", X, 0.08))
        key(arm, "arm.R", f(16), rot=E("arm.R", X, -a_hit * 0.9)); key(arm, "hips", f(16), rot=E("hips", Z, tw * 0.6), loc=Vector((0, -0.06, 0)))
        key(arm, "arm.R", length, rot=E("arm.R", X, 0)); key(arm, "hips", length, rot=E("hips", Z, 0))
        key(arm, "arm.L", f(11), rot=E("arm.L", X, 0.5)); key(arm, "arm.L", length, rot=E("arm.L", X, 0)); key(arm, "arm.L", 1, rot=E("arm.L", X, 0))
        key(arm, "tail1", f(11), rot=E("tail1", Z, 0.6)); key(arm, "tail1", length, rot=E("tail1", Z, 0)); key(arm, "tail1", 1, rot=E("tail1", Z, 0))
    return b

def hit(act):  # 맞고 뒤로 휘청 (18f)
    for f, v in ((1, 0), (4, 1), (10, 0.5), (18, 0)):
        key(arm, "hips", f, rot=E("hips", X, 0.35 * v), loc=Vector((0, 0.08 * v, 0)))
        key(arm, "head", f, rot=E("head", X, 0.3 * v))
        key(arm, "arm.L", f, rot=E("arm.L", X, 0.8 * v)); key(arm, "arm.R", f, rot=E("arm.R", X, 0.8 * v))
        key(arm, "ear.L", f, rot=E("ear.L", Y, 0.5 * v)); key(arm, "ear.R", f, rot=E("ear.R", Y, -0.5 * v))

def death(act):  # 뒤로 벌러덩 (40f, 루프 아님)
    for f, v in ((1, 0), (10, 0.5), (24, 1), (40, 1)):
        key(arm, "root", f, rot=E("root", X, 1.5 * v), loc=Vector((0, 0.4 * v, -0.2 * v)))
        key(arm, "arm.L", f, rot=E("arm.L", Y, -0.8 * v)); key(arm, "arm.R", f, rot=E("arm.R", Y, 0.8 * v))
    for f, s in ((1, 1), (14, 1), (18, 0.1), (40, 0.1)):
        for e in ("eye.L", "eye.R"): key(arm, e, f, scale=Vector((1, s, 1)))

def roll(act):  # 앞구르기 (20f, 루프 아님): 몸을 한 바퀴 굴리며 팔다리를 웅크림. 무적 구간은 Unity 쪽에서 (0.05~0.38s)
    Mh = arm.data.bones["hips"].matrix_local.to_3x3().inverted() @ Vector((1, 0, 0))
    assert (Mh - Vector((1, 0, 0))).length < 1e-4, f"hips 로컬 X축 != 월드 X축: {Mh}"   # 오일러 X값을 그대로 쓰기 위한 확인
    for f, a, h, tuck in ((1, 0, 0, 0), (4, 0.7, 0.12, 0.6), (8, 2.4, 0.28, 1.0), (12, 3.9, 0.3, 1.0), (16, 5.5, 0.15, 0.7), (20, 2 * math.pi, 0, 0)):
        key(arm, "hips", f, rot=Euler((a, 0, 0)), loc=Vector((0, h * K * 1.6, 0)))
        key(arm, "leg.L", f, rot=E("leg.L", X, -1.3 * tuck)); key(arm, "leg.R", f, rot=E("leg.R", X, -1.3 * tuck))
        key(arm, "arm.L", f, rot=E("arm.L", X, -1.0 * tuck)); key(arm, "arm.R", f, rot=E("arm.R", X, -1.0 * tuck))
        key(arm, "head", f, rot=E("head", X, 0.5 * tuck)); key(arm, "tail1", f, rot=E("tail1", Z, 0.5 * tuck))

def guard(act):  # 방어 자세(루프, 12f): 두 팔을 얼굴 앞으로 모아 올리고 몸을 낮춤
    for f, v in ((1, 0), (6, 1), (12, 0.92)):
        for side in ("L", "R"):
            key(arm, f"arm.{side}", f, rot=E(f"arm.{side}", X, -1.9 * v))
        key(arm, "head", f, rot=E("head", X, 0.25 * v))
        key(arm, "hips", f, rot=E("hips", X, -0.12 * v), loc=Vector((0, -0.05 * v * K, 0)))
        key(arm, "ear.L", f, rot=E("ear.L", Y, 0.25 * v)); key(arm, "ear.R", f, rot=E("ear.R", Y, -0.25 * v))

def E2(b, ax1, a1, ax2, a2):   # 월드 축 두 번 회전(ax1 → ax2)을 로컬 오일러로
    M = arm.data.bones[b].matrix_local.to_3x3()
    return (M.inverted() @ Matrix.Rotation(a2, 3, ax2) @ Matrix.Rotation(a1, 3, ax1) @ M).to_euler()

def panic(act):  # 몸부림(루프, 30f — 정신력 -30, 5초): 두 팔을 번갈아 머리 위로 허우적 · 고개 도리도리 · 몸 들썩 · 귀 펄럭 · 눈 질끈
    for f in range(1, 31, 3):
        ph = (f - 1) / 30 * 2 * math.pi
        a, b = math.sin(ph * 2), math.sin(ph * 2 + math.pi)
        key(arm, "arm.L", f, rot=E2("arm.L", X, -1.6 - 0.9 * a, Y, -0.4 * a)); key(arm, "arm.R", f, rot=E2("arm.R", X, -1.6 - 0.9 * b, Y, 0.4 * b))
        key(arm, "head", f, rot=E2("head", Z, 0.32 * math.sin(ph * 3), X, -0.12))
        key(arm, "hips", f, rot=E2("hips", Z, 0.14 * math.sin(ph * 2), X, -0.08), loc=Vector((0, 0, 0.035 * abs(math.sin(ph * 2)) * K * 1.6)))
        key(arm, "leg.L", f, rot=E("leg.L", X, 0.25 * a)); key(arm, "leg.R", f, rot=E("leg.R", X, 0.25 * b))
        key(arm, "ear.L", f, rot=E("ear.L", Y, 0.45 * math.sin(ph * 4))); key(arm, "ear.R", f, rot=E("ear.R", Y, -0.45 * math.sin(ph * 4)))
        key(arm, "tail1", f, rot=E("tail1", Z, 0.6 * math.sin(ph * 3)))
    key(arm, "arm.L", 31, rot=E2("arm.L", X, -1.6, Y, 0)); key(arm, "arm.R", 31, rot=E2("arm.R", X, -1.6, Y, 0))
    for f in (1, 31):
        for e in ("eye.L", "eye.R"): key(arm, e, f, scale=Vector((1, 0.18, 1)))   # 눈 질끈

ACTS = {}
ACTS["Idle"] = anim("Idle", 61, idle)
ACTS["Walk"] = anim("Walk", 31, walk(1.0))
ACTS["Run"] = anim("Run", 21, walk(1.6))
ACTS["Attack1"] = anim("Attack1", 24, attack(2.6, 1.2, 0.5), loop=False)
ACTS["Attack2"] = anim("Attack2", 24, attack(2.0, 0.9, -0.6), loop=False)
ACTS["Attack3"] = anim("Attack3", 30, attack(3.0, 1.3, 0.9, 30), loop=False)
ACTS["Roll"] = anim("Roll", 20, roll, loop=False)
ACTS["Guard"] = anim("Guard", 12, guard)
ACTS["Hit"] = anim("Hit", 18, hit, loop=False)
ACTS["Death"] = anim("Death", 40, death, loop=False)
ACTS["Panic"] = anim("Panic", 31, panic)   # 2026-12 패닉 몸부림(Player/PanicController)
import moomin_weapon_anims   # 베개 방패 · 회전 쌍검 클립(ShieldGuard·ShieldBash… · DualGuard·DualSlash1…)
ACTS.update(moomin_weapon_anims.build(arm, new_action, key, finish_action, K))

if "--preview" in sys.argv:
    os.makedirs(PRE, exist_ok=True)
    c = T(0, 1.05, 0)
    preview(os.path.join(PRE, "moomin_front.png"), T(1.2, 1.2, 5.6), c, arm_ob=arm, action=ACTS["Idle"], frame=1)
    preview(os.path.join(PRE, "moomin_guard.png"), T(1.6, 1.3, 5.2), c, arm_ob=arm, action=ACTS["Guard"], frame=6)
    preview(os.path.join(PRE, "moomin_roll.png"), T(3.4, 1.4, 4.8), c, arm_ob=arm, action=ACTS["Roll"], frame=10)
    preview(os.path.join(PRE, "moomin_panic.png"), T(1.2, 1.3, 5.6), c, arm_ob=arm, action=ACTS["Panic"], frame=8)
    for nm, fr in (("moomin_attack", 11), ("moomin_walk", 8)):
        preview(os.path.join(PRE, nm + ".png"), T(3.4, 1.4, 4.8), c, arm_ob=arm, action=ACTS[nm.split("_")[1].capitalize() if nm != "moomin_attack" else "Attack1"], frame=fr)

if "--swim-preview" in sys.argv:                                                  # 물놀이 자세(옆에서)
    os.makedirs(PRE, exist_ok=True); c = T(0, 0.75, 0)
    for nm, fr in (("Swim", 8), ("SwimIdle", 10), ("Dive", 20), ("DiveIdle", 12), ("BoatSit", 1)):
        preview(os.path.join(PRE, f"moomin_{nm.lower()}.png"), T(6.5, 1.0, 2.2), c, size=420, arm_ob=arm, action=ACTS[nm], frame=fr)

if "--texture-preview" in sys.argv:   # 질감 입힌 모습(재질 노드를 바꾸므로 렌더만 하고 내보내지 않고 끝냄(FBX 는 --texture-preview 없이 다시 실행))
    TEX = os.path.join(os.path.dirname(__file__), "..", "unity", "Assets", "Models", "Textures")
    def textured(m, alb, nrm, tile_scale):
        nt = m.node_tree; b = nt.nodes["Principled BSDF"]
        ti = nt.nodes.new("ShaderNodeTexImage"); ti.image = bpy.data.images.load(os.path.join(TEX, alb + "_Albedo.png")); ti.image.colorspace_settings.name = "sRGB"
        tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = bpy.data.images.load(os.path.join(TEX, alb + "_Normal.png")); tn.image.colorspace_settings.name = "Non-Color"
        mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (tile_scale, tile_scale, 1); tc = nt.nodes.new("ShaderNodeTexCoord")
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = 1.0
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs[0].default_value = 1.0; mx.inputs[6].default_value = (*m.diffuse_color[:3], 1)
        nt.links.new(tc.outputs["UV"], mp.inputs["Vector"]); nt.links.new(mp.outputs["Vector"], ti.inputs["Vector"]); nt.links.new(mp.outputs["Vector"], tn.inputs["Vector"])
        mx.inputs[6].default_value = tuple(b.inputs["Base Color"].default_value)
        nt.links.new(ti.outputs["Color"], mx.inputs[7]); nt.links.new(mx.outputs[2], b.inputs["Base Color"])
        nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    textured(FUR, "Wool", "Wool", 1.0)
    for mm in (RING, BLUE, BROW): textured(mm, "Felt", "Felt", 0.6 / 0.25)
    os.makedirs(PRE, exist_ok=True); c = T(0, 1.05, 0)
    preview(os.path.join(PRE, "minmi_wool_front.png"), T(1.2, 1.2, 5.6), c, arm_ob=arm, action=ACTS["Idle"], frame=1)
    preview(os.path.join(PRE, "minmi_wool_back.png"), T(-2.6, 2.2, -5.0), c, arm_ob=arm, action=ACTS["Idle"], frame=1)
    preview(os.path.join(PRE, "minmi_wool_close.png"), T(0.6, 1.7, 2.4), T(0, 1.55, 0), size=900, arm_ob=arm, action=ACTS["Idle"], frame=1)
    sys.exit(0)

glb, fbx = export_all("Moomin", OUT, [arm, body])
print("EXPORTED", glb, fbx, "tris:", sum(len(p.vertices) for p in [body.data]))
