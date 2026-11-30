"""열기구 길 하늘 몬스터 2종(사용자 지정: 열기구 이동 구간 전투 웨이브 — 날파리 고래 · 하늘을 나는 미니 오리).
  날파리 고래(FlyWhale): 작은 파란 고래 몸 + 잠자리 날개 두 쌍(반투명) + 더듬이 + 큰 겹눈 · 바닥에서 1.3m 떠서 윙윙
  미니 오리(MiniDuck): 노란 오리 인형(콰르릉 대공을 작게) + 펼친 날개 + 천상국 정찰대 금 투구(번개 깃) · 바닥에서 1.2m 떠서 퍼덕
뼈: root → body → head(MiniDuck) · wing.L/R(+ wing2.L/R FlyWhale) · tail
클립(30fps): Idle 31 · Walk 31 · Windup 20 · Attack1 24(박치기/쪼기 · 타격 11) · Attack2 24(물방울/깃털 던지기 · 11) · Guard 12 · Dodge 14 · Hit 18 · Death 40(땅으로 추락)
출력: exports/FlyWhale.* · MiniDuck.* → unity/Assets/Models/ · previews/sky_flyers.png(--preview)"""
import sys, os, math, shutil
sys.path.insert(0, os.path.dirname(__file__))
from lib import *
import bpy, bmesh
from mathutils import Vector, Matrix
from meshkit import Frame, Builder
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "exports"); UNITY = os.path.join(ROOT, "unity", "Assets", "Models"); PRE = os.path.join(ROOT, "previews")
X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)
F = Frame(Vector((0, 0, 0)), (1, 0, 0), (0, 1, 0))
def M_(n, c, rough=0.6, metal=0.0, sheen=0.0): m = mat(n, c, rough=rough, metal=metal, sheen=sheen); m.diffuse_color = (*c, 1); return m

def build(kind):
    reset_scene()
    if kind == "FlyWhale":
        MATS = [M_("Fly_Blue", (0.18, 0.45, 0.9), 0.5, sheen=0.2), M_("Fly_Belly", (0.9, 0.94, 0.98), 0.6), M_("Fly_Eye", (0.08, 0.1, 0.16), 0.15, 0.3),
                M_("Fly_EyeShine", (0.85, 0.95, 1.0), 0.1), mat("Fly_WingGlow", (0.75, 0.92, 1.0), emit=(0.55, 0.8, 1.0), emit_strength=0.8), M_("Fly_Vein", (0.25, 0.4, 0.6), 0.5), M_("Fly_Pink", (0.95, 0.5, 0.6), 0.6)]
        H = 1.3; BONES = [("root", None, Vector((0, 0, 0)), Vector((0, 0, 0.2))), ("body", "root", Vector((0, 0.3, H)), Vector((0, -0.3, H))), ("tail", "body", Vector((0, 0.35, H)), Vector((0, 0.8, H + 0.1)))]
        for s, sd in ((1, "L"), (-1, "R")):
            BONES += [(f"wing.{sd}", "body", Vector((s * 0.15, -0.1, H + 0.22)), Vector((s * 0.9, -0.15, H + 0.3))), (f"wing2.{sd}", "body", Vector((s * 0.15, 0.15, H + 0.2)), Vector((s * 0.75, 0.25, H + 0.26)))]
    else:
        MATS = [M_("Mini_Feather", (1.0, 0.74, 0.02), 0.8, sheen=0.25), M_("Mini_Bill", (1.0, 0.42, 0.05), 0.5), M_("Mini_Eye", (0.03, 0.03, 0.06), 0.2), M_("Mini_EyeShine", (0.98, 0.98, 0.96), 0.3),
                M_("Mini_Gold", (0.95, 0.74, 0.3), 0.3, 0.9), mat("Mini_BoltGlow", (1.0, 0.92, 0.35), emit=(1.0, 0.9, 0.3), emit_strength=4.0), M_("Mini_Scarf", (0.16, 0.2, 0.45), 0.8)]
        H = 1.2; BONES = [("root", None, Vector((0, 0, 0)), Vector((0, 0, 0.2))), ("body", "root", Vector((0, 0, H - 0.25)), Vector((0, 0, H + 0.15))),
                          ("head", "body", Vector((0, -0.05, H + 0.15)), Vector((0, -0.08, H + 0.6))), ("tail", "body", Vector((0, 0.25, H)), Vector((0, 0.4, H + 0.15)))]
        for s, sd in ((1, "L"), (-1, "R")): BONES += [(f"wing.{sd}", "body", Vector((s * 0.22, 0.0, H + 0.05)), Vector((s * 0.7, 0.05, H + 0.15)))]
    arm = make_armature(kind + "Rig", BONES); PARTS = {}
    def B(bone):
        if bone not in PARTS: PARTS[bone] = Builder(MATS, F)
        return PARTS[bone]
    if kind == "FlyWhale":
        b = B("body"); b.sphere((0, 0, H), (0.32, 0.5, 0.3), "Fly_Blue", seg=24, rings=16); b.sphere((0, -0.05, H - 0.1), (0.27, 0.42, 0.2), "Fly_Belly", seg=20, rings=12)
        b.sphere((0, -0.45, H + 0.02), (0.22, 0.18, 0.2), "Fly_Blue", seg=18, rings=12)
        for s in (-1, 1):
            b.sphere((s * 0.17, -0.5, H + 0.12), (0.12, 0.1, 0.12), "Fly_Eye", seg=16, rings=10); b.sphere((s * 0.19, -0.58, H + 0.17), (0.03, 0.02, 0.03), "Fly_EyeShine", seg=8, rings=5)   # 겹눈
            b.tube([(s * 0.06, -0.52, H + 0.24), (s * 0.12, -0.62, H + 0.42), (s * 0.2, -0.7, H + 0.48)], 0.012, "Fly_Vein", sides=4); b.sphere((s * 0.2, -0.7, H + 0.48), (0.03, 0.03, 0.03), "Fly_Blue", seg=8, rings=5)   # 더듬이
            b.sphere((s * 0.3, -0.15, H - 0.12), (0.1, 0.06, 0.04), "Fly_Blue", seg=10, rings=6)
        b.tube([(-0.08, -0.62, H - 0.05), (0, -0.66, H - 0.08), (0.08, -0.62, H - 0.05)], 0.012, "Fly_Pink", sides=4)
        t = B("tail"); t.cyl((0, 0.35, H), (0, 0.72, H + 0.05), 0.16, "Fly_Blue", r1=0.06, seg=12)
        for s in (-1, 1): t.sphere((s * 0.14, 0.82, H + 0.08), (0.16, 0.06, 0.05), "Fly_Blue", seg=10, rings=6, rot=Matrix.Rotation(s * 0.4, 3, "Z"))
        for s, sd in ((1, "L"), (-1, "R")):
            for bn, root, ln, wd in ((f"wing.{sd}", Vector((s * 0.15, -0.1, H + 0.22)), 0.8, 0.2), (f"wing2.{sd}", Vector((s * 0.15, 0.15, H + 0.2)), 0.62, 0.16)):
                w = B(bn); c = root + Vector((s * ln / 2, 0, 0.04)); w.sphere(tuple(c), (ln / 2, wd, 0.012), "Fly_WingGlow", seg=16, rings=6)
                w.tube([tuple(root), tuple(root + Vector((s * ln * 0.95, 0, 0.06)))], 0.008, "Fly_Vein", sides=4)
                for k in range(3): w.tube([tuple(root + Vector((s * ln * (0.25 + 0.22 * k), 0, 0.05))), tuple(root + Vector((s * ln * (0.35 + 0.22 * k), wd * 0.8, 0.04)))], 0.005, "Fly_Vein", sides=3)
    else:
        b = B("body"); b.sphere((0, 0.05, H - 0.05), (0.27, 0.32, 0.25), "Mini_Feather", seg=24, rings=16)
        b.torus((0, -0.02, H + 0.12), 0.17, 0.035, "Mini_Scarf", seg=18, sides=6); b.cyl((0.06, -0.15, H + 0.08), (0.12, -0.2, H - 0.12), 0.035, "Mini_Scarf", r1=0.05, seg=8)
        h = B("head"); HC = (0, -0.08, H + 0.36); h.sphere(HC, (0.22, 0.22, 0.21), "Mini_Feather", seg=24, rings=16)
        h.sphere((0, -0.31, H + 0.33), (0.1, 0.12, 0.04), "Mini_Bill", seg=16, rings=8, rot=Matrix.Rotation(-0.18, 3, "X")); h.sphere((0, -0.28, H + 0.29), (0.085, 0.1, 0.03), "Mini_Bill", seg=14, rings=6)
        for s in (-1, 1): h.sphere((s * 0.13, -0.24, H + 0.4), (0.032, 0.02, 0.038), "Mini_Eye", seg=12, rings=8); h.sphere((s * 0.125, -0.26, H + 0.415), (0.008, 0.005, 0.008), "Mini_EyeShine", seg=6, rings=4)
        h.sphere((0, -0.06, H + 0.48), (0.2, 0.2, 0.12), "Mini_Gold", seg=20, rings=10)   # 정찰대 금 투구
        h.cyl((0, -0.06, H + 0.48), (0, -0.06, H + 0.62), 0.02, "Mini_Gold", seg=8)
        h.tube([(0, -0.06, H + 0.6), (0.04, -0.06, H + 0.68), (-0.03, -0.06, H + 0.72), (0.03, -0.06, H + 0.8)], 0.018, "Mini_BoltGlow", sides=5, taper=0.6)
        t = B("tail"); t.cyl((0, 0.3, H), (0, 0.45, H + 0.15), 0.1, "Mini_Feather", r1=0.02, seg=10)
        for s, sd in ((1, "L"), (-1, "R")):
            w = B(f"wing.{sd}"); w.sphere((s * 0.45, 0.03, H + 0.1), (0.25, 0.14, 0.04), "Mini_Feather", seg=16, rings=8, rot=Matrix.Rotation(-s * 0.2, 3, "Y"))
            for k in range(3): w.sphere((s * (0.6 + 0.05 * k), 0.08 + 0.04 * k, H + 0.06), (0.08, 0.05, 0.025), "Mini_Feather", seg=8, rings=5)
        for s in (-1, 1): B("body").sphere((s * 0.08, -0.02, H - 0.32), (0.05, 0.08, 0.02), "Mini_Bill", seg=8, rings=5)   # 매달린 작은 발
    objs = []
    for bone, bld in PARTS.items():
        o = bld.done("P_" + bone); vg = o.vertex_groups.new(name=bone); vg.add(list(range(len(o.data.vertices))), 1.0, "REPLACE"); objs.append(o)
    mesh = join(objs, kind); bind(mesh, arm)
    def R(bone, *pairs):
        W = Matrix.Identity(3)
        for ax, a in pairs: W = Matrix.Rotation(a, 3, ax) @ W
        Mb = arm.data.bones[bone].matrix_local.to_3x3(); return (Mb.inverted() @ W @ Mb).to_euler()
    ALL = [x[0] for x in BONES]
    def pose(f, up=0.0, fwd=0.0, flap=0.0, **kw):
        for bn in ALL:
            rot = None; loc = None
            if bn.startswith("wing"):
                s = 1 if bn.endswith("L") else -1; rot = R(bn, (Y, -s * flap * (0.8 if bn.startswith("wing2") else 1.0)))
            v = kw.get(bn.replace(".", "_"))
            if v: rot = R(bn, *v)
            if bn == "root": loc = Vector((0, up, -fwd))   # root 뼈는 위를 봄: 로컬 y = 위 · 로컬 z = 뒤(-Y)
            key(arm, bn, f, rot=rot, loc=loc)
    def flaps(n, amp=0.8, per=4):
        return [(f, amp * (1 if (f // per) % 2 == 0 else -0.6)) for f in range(1, n + 1, per // 2)]
    def anim(name, length, build_fn):
        act = new_action(arm, name, length); build_fn(); finish_action(arm, act); act.frame_start, act.frame_end = 1, length; return act
    def hover(n, lean=0.0):
        def f_():
            for f, fl in flaps(n): pose(f, up=0.06 * math.sin(f / n * 2 * math.pi), flap=fl, body=[(X, lean)])
            pose(n, up=0.0, flap=0.8, body=[(X, lean)])
        return f_
    def windup():
        for f, fl in flaps(20): k = min(1, f / 8); pose(f, up=0.15 * k, fwd=-0.25 * k, flap=fl, body=[(X, -0.35 * k)])
    def attack1():   # 박치기 / 쪼기: 뒤로 젖혔다가 앞으로 확 돌진(11)
        for f, fl in flaps(24):
            k = -0.3 if f < 7 else (1.0 if f <= 13 else max(0, 1 - (f - 13) / 11)); pose(f, up=-0.1 * max(0, k), fwd=0.55 * k, flap=fl, body=[(X, 0.5 * k)])
    def attack2():   # 물방울 / 깃털 던지기: 들썩 숨 모으기 → 앞으로 뱉기(11)
        for f, fl in flaps(24):
            k = 0.0 if f < 4 else (-0.6 if f < 10 else (1.0 if f <= 13 else max(0, 1 - (f - 13) / 11))); pose(f, up=0.1 * abs(k), flap=fl * 1.3, body=[(X, 0.35 * k)])
    def guard():
        for f, fl in flaps(12): pose(f, up=0.05, flap=0.4 * fl, body=[(X, -0.4)], wing_L=[(Z, 0.9)], wing_R=[(Z, -0.9)])
    def dodge():
        for f, fl in flaps(14): k = math.sin(min(1, f / 14) * math.pi); pose(f, up=0.35 * k, fwd=-0.3 * k, flap=fl * 1.2, body=[(Y, 0.6 * k)])
    def hit():
        for f, fl in flaps(18): k = math.sin(min(1, f / 18) * math.pi); pose(f, up=-0.15 * k, fwd=-0.2 * k, flap=0.3 * fl, body=[(X, -0.5 * k), (Y, 0.3 * k)])
    def death():     # 빙글 돌며 땅으로 추락
        for f in range(1, 41, 3):
            u = min(1, f / 28); pose(f, up=-(H - 0.25) * u * u, flap=0.2 * (1 - u), body=[(Y, 3.0 * u), (X, 0.4 * u)])
        pose(40, up=-(H - 0.25), body=[(Y, 3.0), (X, 0.4)])
    A = {"Idle": anim("Idle", 31, hover(31)), "Walk": anim("Walk", 31, hover(31, 0.3)), "Windup": anim("Windup", 20, windup), "Attack1": anim("Attack1", 24, attack1),
         "Attack2": anim("Attack2", 24, attack2), "Guard": anim("Guard", 12, guard), "Dodge": anim("Dodge", 14, dodge), "Hit": anim("Hit", 18, hit), "Death": anim("Death", 40, death)}
    glb, fbx = export_all(kind, OUT, [arm, mesh]); os.makedirs(UNITY, exist_ok=True); shutil.copy(fbx, os.path.join(UNITY, kind + ".fbx"))
    print("EXPORTED", kind, "verts", len(mesh.data.vertices))
    if "--preview" in sys.argv:
        sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 32; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
        sc.render.resolution_x, sc.render.resolution_y = 560, 560
        w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.75, 0.98, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.8; sc.world = w
        sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); sun.data.energy = 2.4; sun.rotation_euler = (0.7, 0.2, -0.6); sc.collection.objects.link(sun)
        cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 50
        for nm, act, fr in (("idle", "Idle", 3), ("attack", "Attack1", 11)):
            arm.animation_data_create(); arm.animation_data.action = A[act]; sc.frame_set(fr)
            tgt = Vector((0, 0, H)); cam.location = tgt + Vector((1.6, -2.4, 0.5)); cam.rotation_euler = (tgt - cam.location).to_track_quat("-Z", "Y").to_euler()
            sc.render.filepath = os.path.join(PRE, "_fly", f"{kind}_{nm}.png"); bpy.ops.render.render(write_still=True)
build("FlyWhale"); build("MiniDuck")
if "--preview" in sys.argv:
    from PIL import Image
    S = Image.new("RGB", (560 * 4, 560)); d = os.path.join(PRE, "_fly")
    for i, n in enumerate(("FlyWhale_idle", "FlyWhale_attack", "MiniDuck_idle", "MiniDuck_attack")): S.paste(Image.open(os.path.join(d, n + ".png")).convert("RGB"), (i * 560, 0))
    S.save(os.path.join(PRE, "sky_flyers.png")); shutil.rmtree(d, ignore_errors=True)
