"""천상국 메인홀 벽화 4점 확인 렌더(SkyMural.cs 배치 그대로 — 벽 x ±14.52, y 4·16, 가운데 높이 3.3, 4.4×2.475, 금 테 0.16)
실행: <bpy 파이썬> blender/render_sky_murals.py [출력 폴더=previews/sky_murals] — 먼저 build_sky_kingdom.py(exports/SkyKingdom.blend)
벽화 자리·크기를 바꾸면 World/SkyMural.cs 와 같이."""
import bpy, os, math, sys
from mathutils import Vector
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUTD = sys.argv[-1] if len(sys.argv) > 1 and not sys.argv[-1].endswith(".py") else os.path.join(ROOT, "previews", "sky_murals"); os.makedirs(OUTD, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=os.path.join(ROOT, "exports", "SkyKingdom.blend"))
sc = bpy.context.scene
for o in sc.objects:
    if "Collision" in o.name or o.type == "EMPTY": o.hide_render = True
ON = Vector((700, 700, 900))
def P(x, y, z): return ON + Vector((x, y, z))
gold = bpy.data.materials.get("Sky_Gold")
WALLX, W, H, CZ, B, D = 14.52, 4.4, 2.475, 3.3, 0.16, 0.14
SPOTS = [(-1, 4.0, "mural_2"), (1, 4.0, "mural_3"), (-1, 16.0, "mural_4"), (1, 16.0, "mural_1")]
def quad_mat(img):
    m = bpy.data.materials.new(img); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    o = nt.nodes.new("ShaderNodeOutputMaterial"); e = nt.nodes.new("ShaderNodeEmission"); t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(os.path.join(ROOT, "unity/Assets/Resources/World/Murals", img + ".jpg"))
    mix = nt.nodes.new("ShaderNodeMixRGB"); mix.blend_type = "MULTIPLY"; mix.inputs[0].default_value = 1; mix.inputs[2].default_value = (.93, .91, .86, 1)
    nt.links.new(t.outputs[0], mix.inputs[1]); nt.links.new(mix.outputs[0], e.inputs[0]); e.inputs[1].default_value = 1.0; nt.links.new(e.outputs[0], o.inputs[0]); return m
def box(name, c, s, m):
    bpy.ops.mesh.primitive_cube_add(size=1, location=c); ob = bpy.context.object; ob.name = name; ob.scale = s
    if m: ob.data.materials.append(m)
for side, y, img in SPOTS:
    x = side * WALLX; xin = x - side * 0.0    # 그림 면(홀 쪽)
    bpy.ops.mesh.primitive_plane_add(size=1, location=P(xin, y, CZ)); q = bpy.context.object; q.name = img
    q.scale = (W, H, 1); q.rotation_euler = (math.pi / 2, 0, -side * math.pi / 2)   # 평면 앞면 → -side x(홀 쪽)
    q.data.materials.append(quad_mat(img))
    xf = x + side * 0.02
    for c, s in (((0, 0, H / 2 + B / 2), (D, W + 2 * B, B)), ((0, 0, -H / 2 - B / 2), (D, W + 2 * B, B)), ((0, W / 2 + B / 2, 0), (D, B, H)), ((0, -W / 2 - B / 2, 0), (D, B, H)), ((0, 0, -H / 2 - B - 0.2), (0.08, 1.3, 0.26))):
        box("Frame", P(xf + c[0], y + c[1], CZ + c[2]), s, gold)
for (x, y, z) in ((0, 8, 13.0), (0, 20, 13.0), (0, 33, 13.5), (-8, 4, 6), (8, 4, 6), (-8, 16, 6), (8, 16, 6)):
    L = bpy.data.objects.new("L", bpy.data.lights.new("L", "POINT")); L.data.energy = 3000 if z > 10 else 900; L.data.color = (1, 0.9, 0.75); L.location = P(x, y, z); sc.collection.objects.link(L)
w = bpy.data.worlds.new("W"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[1].default_value = 0.5; sc.world = w
sc.render.engine = "CYCLES"; sc.cycles.samples = 20; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
sc.render.resolution_x, sc.render.resolution_y = 1100, 620
cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam
def shot(n, loc, tgt, lens):
    cam.location = P(*loc); cam.data.lens = lens; cam.rotation_euler = (P(*tgt) - P(*loc)).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(OUTD, n); bpy.ops.render.render(write_still=True)
shot("mural_overview.png", (0, 1.5, 2.6), (0, 14, 3.2), 16); shot("mural_side_left.png", (6, 1.5, 2.2), (-14.5, 10, 3.2), 18)
for i, (side, y, img) in enumerate(SPOTS):
    shot(f"mural_wall_{i + 1}.png", (side * 5.5, y - 2.0, 1.8), (side * WALLX, y, CZ), 22)
