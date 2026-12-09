"""사실적 질감 10종 — 대장간 · 곰곰이 동굴 · 거북선 공용 (docs/TEXTURES.md)
  Masonry  : 거친 돌 쌓기(크기 다른 돌 + 깊은 줄눈 + 이끼·그을음)      Brick   : 붉은 벽돌(어긋쌓기 · 모서리 깨짐 · 회반죽)
  Plaster  : 거친 회벽(흙손 자국 · 실금 · 빗물 얼룩)                    Slate   : 슬레이트 지붕(겹친 판 · 이끼)
  Planks   : 낡은 널빤지(나뭇결 · 이음매 · 못 · 닳은 결)                ForgedIron: 단조 쇠(망치 자국 · 검은 산화막 · 긁힘)
  CaveRock : 층이 진 바위(지층 줄 · 갈라짐 · 광물 반점)                 Dirt    : 흙바닥(자갈 · 발자국 패임 · 짚 부스러기)
  ShellPlate: 거북선 등딱지 철판(육각 판 · 리벳 · 청록 녹) [KEEP]        Canvas  : 돛 천(성긴 짜임 · 바랜 얼룩 · 기운 자국)
→ unity/Assets/Resources/World/Real/<이름>.png (512, 이음매 없음). KEEP 아닌 것은 알베도 평균 ≈ 1 → 재질 색에 곱해짐.
타일 길이(미터) TILE_M = blender box_uv_mats 인자 = Unity CastleTextures.Smithy/Cave/Ship. 미리보기 previews/texture_real.png"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from texture_art import vnoise, worley, smooth, blur, N
import texture_art as T

OUT = os.path.join(T.ROOT, "unity", "Assets", "Resources", "World", "Real")
TILE_M = {"Masonry": 2.4, "Brick": 1.6, "Plaster": 2.5, "Slate": 1.6, "Planks": 2.0, "ForgedIron": 0.8,
          "CaveRock": 4.0, "Dirt": 3.0, "ShellPlate": 1.6, "Canvas": 1.5}
KEEP = {"ShellPlate"}
YY, XX = np.mgrid[0:N, 0:N].astype(np.float32)


def img(a): return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
def norm1(v, target=0.8, contrast=1.7):
    """대비를 키운 뒤 밝기 평균을 target 에 맞춤(재질 색에 곱해짐 — 평균 0.8 이라 원래 색보다 살짝 어두움: 사실적인 음영)"""
    m = float(np.mean(v)); v = m + (v - m) * contrast
    return v * (target / max(1e-4, float(np.mean(v))))
def fine(rng, k=0.08): return (vnoise(rng, 160) - .5) * k + (vnoise(rng, 60) - .5) * k * 0.7


def rows_blocks(rng, rows, minw, maxw, mortar, stagger=False):
    """줄지어 쌓은 블록(이음매 없음) → (블록 번호별 무작위 값, 줄눈 마스크, 블록 안 좌표 높이)"""
    val = np.zeros((N, N), np.float32); edge = np.zeros((N, N), np.float32); bev = np.zeros((N, N), np.float32)
    rh = N // rows
    for r in range(rows):
        y0, y1 = r * rh, (r + 1) * rh
        if stagger:
            w = N // int(round(N / ((minw + maxw) / 2))); off = (w // 2) * (r % 2); cuts = list(range(off % w, N + w, w))
        else:
            cuts = [0]; x = 0
            while x < N - minw: x += int(rng.integers(minw, maxw)); cuts.append(min(x, N))
            if cuts[-1] != N: cuts[-1] = N
        cuts = sorted(set([c % (N + 1) for c in cuts]))
        if cuts[0] != 0: cuts = [0] + cuts
        if cuts[-1] != N: cuts = cuts + [N]
        for c0, c1 in zip(cuts[:-1], cuts[1:]):
            if c1 - c0 < 4: continue
            val[y0:y1, c0:c1] = rng.random()
            yy = np.arange(y0, y1)[:, None]; xx = np.arange(c0, c1)[None, :]
            d = np.minimum(np.minimum(yy - y0, y1 - 1 - yy), np.minimum(xx - c0, c1 - 1 - xx)).astype(np.float32)
            bev[y0:y1, c0:c1] = np.clip(d / 10.0, 0, 1)
            edge[y0:y1, c0:c0 + mortar] = 1
        edge[y0:y0 + mortar, :] = 1
    return val, edge, bev


def masonry():
    rng = np.random.default_rng(61)
    val, edge, bev = rows_blocks(rng, 6, 45, 150, 9)
    wob = blur((vnoise(rng, 30) - .5), 1) * 0.6
    edge = np.clip(blur(edge, 2) * 1.4 + (smooth(vnoise(rng, 40), 0.75, 0.9) * (1 - bev) * 0.8), 0, 1)   # 줄눈 + 깨진 모서리
    rough = vnoise(rng, 90) * 0.5 + vnoise(rng, 30) * 0.3 + vnoise(rng, 10) * 0.2
    v = (0.72 + 0.22 * val + 0.18 * (rough - .5) + wob * 0.05) * (0.78 + 0.22 * bev) * (1 - 0.6 * edge)
    soot = smooth(vnoise(rng, 5), 0.6, 0.85) * 0.25
    v = v * (1 - soot) + fine(rng)
    moss = smooth(vnoise(rng, 14), 0.68, 0.82) * (edge * 0.8 + 0.1)
    a = np.dstack([v, v, v * 1.02]); a = a + (np.dstack([0.45, 0.55, 0.3]) * np.ones((N, N, 3)) * v[..., None] * 1.3 - a) * (moss * 0.5)[..., None]
    return img(norm1(a))


def brick():
    rng = np.random.default_rng(63)
    val, edge, bev = rows_blocks(rng, 12, 100, 100, 5, stagger=True)
    edge = np.clip(blur(edge, 1) * 1.5 + smooth(vnoise(rng, 50), 0.8, 0.92) * (1 - bev) * 0.9, 0, 1)
    v = (0.8 + 0.2 * val + 0.14 * (vnoise(rng, 80) - .5) + 0.08 * (vnoise(rng, 20) - .5)) * (0.85 + 0.15 * bev)
    burn = smooth(vnoise(rng, 70), 0.7, 0.9) * 0.25
    a = np.dstack([v * (1 - burn * 0.5), v * (1 - burn), v * (1 - burn)])
    mort = np.dstack([1.0, 0.97, 0.92]) * np.ones((N, N, 3)) * (0.85 + 0.15 * vnoise(rng, 90))[..., None]   # 회반죽은 재질 색(붉은)에 곱해져도 밝게
    a = a * (1 - edge[..., None]) + mort * edge[..., None] * 0.95
    return img(norm1(a + fine(rng)[..., None]))


def plaster():
    rng = np.random.default_rng(65)
    trowel = vnoise(rng, 12) * 0.5 + vnoise(rng, 26) * 0.3
    swirl = smooth(1 - np.abs(np.sin(trowel * 14)), 0.85, 1.0) * 0.06
    crack = np.zeros((N, N), np.float32); im = Image.new("L", (N, N), 0); d = ImageDraw.Draw(im)
    for _ in range(9):
        x, y = rng.random(2) * N; a = rng.random() * 6.283; pts = [(x, y)]
        for _ in range(rng.integers(4, 10)): a += rng.uniform(-0.8, 0.8); x += np.cos(a) * 12; y += np.sin(a) * 12; pts.append((x, y))
        for ox in (-N, 0, N):
            for oy in (-N, 0, N): d.line([(p[0] + ox, p[1] + oy) for p in pts], fill=255, width=1)
    crack = np.asarray(im, np.float32) / 255
    streak = sum(np.roll(vnoise(rng, 40), k, 0) for k in range(0, 60, 4)) / 15                         # 빗물 세로 얼룩
    v = 0.95 - swirl - 0.3 * crack - 0.08 * smooth(streak, 0.5, 0.7) - 0.06 * smooth(vnoise(rng, 6), 0.55, 0.8)
    v = v + fine(rng, 0.06)
    return img(norm1(np.dstack([v, v * 0.99, v * 0.96])))


def slate():
    rng = np.random.default_rng(67)
    val, edge, bev = rows_blocks(rng, 8, 40, 90, 4)
    shadow = np.zeros((N, N), np.float32); rh = N // 8
    for r in range(8): shadow[r * rh:r * rh + 10, :] = np.linspace(1, 0, 10)[:, None]                   # 위 판이 드리운 그림자
    v = (0.82 + 0.2 * val + 0.12 * (vnoise(rng, 70) - .5)) * (1 - 0.5 * blur(edge, 1)) * (1 - 0.35 * shadow)
    moss = smooth(vnoise(rng, 10), 0.7, 0.85) * 0.35
    a = np.dstack([v, v, v * 1.04]); a = a * (1 - moss[..., None]) + np.dstack([0.85, 1.0, 0.7]) * v[..., None] * moss[..., None]
    return img(norm1(a + fine(rng)[..., None]))


def planks():
    rng = np.random.default_rng(69)
    n_pl = 5; pw = N // n_pl; idx = (XX // pw).astype(int) % n_pl
    v = np.zeros((N, N), np.float32)
    for k in range(n_pl):
        r2 = np.random.default_rng(100 + k)
        g = vnoise(r2, 120); gl = sum(np.roll(g, j, 0) for j in range(0, 64, 4)) / 16                    # 세로로 늘인 결
        ring = np.sin((XX / pw * 3 + (vnoise(r2, 5) - .5) * 2.5) * np.pi * 2) * 0.5 + 0.5
        pv = 0.78 + 0.16 * gl + 0.08 * ring + (r2.random() - .5) * 0.16
        v = np.where(idx == k, pv, v)
    seam = np.zeros((N, N), np.float32)
    for k in range(n_pl): seam[:, k * pw:k * pw + 3] = 1
    ends = np.zeros((N, N), np.float32)                                                               # 널빤지 끝 이음
    for k in range(n_pl): y0 = int(rng.integers(0, N)); ends[y0:y0 + 3, k * pw:(k + 1) * pw] = 1
    nails = np.zeros((N, N), np.float32)
    for k in range(n_pl):
        for y0 in (int(rng.integers(0, N)), int(rng.integers(0, N))):
            for dx in (pw // 4, 3 * pw // 4): nails += np.clip(1 - np.hypot(XX - (k * pw + dx), ((YY - y0 + N / 2) % N) - N / 2) / 4, 0, 1)
    wear = smooth(vnoise(rng, 8), 0.55, 0.8) * 0.12                                                     # 많이 밟혀 밝게 닳은 곳
    v = (v + wear) * (1 - 0.55 * blur(seam + ends, 1)) * (1 - 0.6 * np.clip(nails, 0, 1)) + fine(rng, 0.05)
    return img(norm1(np.dstack([v * 1.03, v, v * 0.94])))


def forged_iron():
    rng = np.random.default_rng(71)
    hammer = 1 - smooth(worley(rng, 22), 0.05, 0.9); hammer2 = 1 - smooth(worley(rng, 48), 0.05, 0.9)
    scale = smooth(vnoise(rng, 9) * 0.6 + vnoise(rng, 30) * 0.4, 0.45, 0.7)                             # 검은 산화막
    scr = np.zeros((N, N), np.float32)
    for _ in range(160):
        x0, y0 = rng.random(2) * N; a = rng.random() * 6.283; L = int(rng.integers(15, 70))
        np.add.at(scr, ((y0 + np.arange(L) * np.sin(a)).astype(int) % N, (x0 + np.arange(L) * np.cos(a)).astype(int) % N), 0.6)
    v = 0.9 + 0.12 * hammer + 0.06 * hammer2 - 0.35 * scale + 0.3 * np.clip(blur(scr, 1), 0, 1) + fine(rng, 0.05)
    return img(norm1(np.dstack([v, v, v * 1.03]), 0.9))


def cave_rock():
    rng = np.random.default_rng(73)
    warp = (vnoise(rng, 4) - .5) * 0.25 + (vnoise(rng, 12) - .5) * 0.06
    strata = np.sin((YY / N + warp) * np.pi * 2 * 9) * 0.5 + 0.5                                       # 지층 줄
    strata2 = np.sin((YY / N + warp * 1.4) * np.pi * 2 * 23) * 0.5 + 0.5
    cracks = smooth(worley(rng, 9), 0.0, 0.08); cracks = 1 - cracks                                     # 셀 중심 = 0 → 갈라짐 대신 반대로
    cr = 1 - smooth(np.abs(worley(rng, 8) - worley(np.random.default_rng(74), 8)), 0.0, 0.05)            # 두 셀 노이즈가 만나는 선 = 갈라짐
    rough = vnoise(rng, 80) * 0.5 + vnoise(rng, 25) * 0.5
    v = 0.72 + 0.22 * strata + 0.08 * strata2 + 0.2 * (rough - .5) - 0.16 * blur(cr, 2)
    speck = smooth(vnoise(rng, 140), 0.86, 0.95) * 0.25                                                 # 반짝이는 광물 반점
    return img(norm1(np.dstack([v + speck, v + speck * 0.9, v * 0.96 + speck * 0.7])))


def dirt():
    rng = np.random.default_rng(75)
    pebbles = 1 - smooth(worley(rng, 40), 0.0, 0.45); pebbles *= smooth(vnoise(rng, 20), 0.5, 0.75)
    pits = smooth(vnoise(rng, 8), 0.6, 0.85)
    straw = np.zeros((N, N), np.float32)
    for _ in range(140):
        x0, y0 = rng.random(2) * N; a = rng.random() * 6.283; L = int(rng.integers(8, 26))
        np.add.at(straw, ((y0 + np.arange(L) * np.sin(a)).astype(int) % N, (x0 + np.arange(L) * np.cos(a)).astype(int) % N), 1.0)
    straw = np.clip(straw, 0, 1)
    v = 0.86 + 0.14 * (vnoise(rng, 50) - .5) + 0.18 * pebbles - 0.2 * pits + fine(rng, 0.1)
    a = np.dstack([v, v, v]); a = a * (1 - straw[..., None] * 0.7) + np.dstack([1.6, 1.4, 0.8]) * straw[..., None] * 0.7
    return img(norm1(a))


def shell_plate():
    """거북선 등딱지: 육각 철판 + 리벳 + 청록 녹(색을 그림에 넣음 — 재질 색이 거의 검정이라)."""
    rng = np.random.default_rng(77)
    s = N / 4.0; h = s * np.sqrt(3) / 2                                                                 # 육각 격자(가로 4칸 · 이음매 없음: 세로 N 에 맞춤)
    rows = int(round(N / (2 * h))); h = N / (2 * rows)
    best = np.full((N, N), 1e9, np.float32); second = np.full((N, N), 1e9, np.float32); cid = np.zeros((N, N), np.float32)
    k = 0
    for r in range(2 * rows):                                                                          # 칸마다 한 번만(감싸기 거리로 이음매 없음 — 겹쳐 세면 줄눈이 사라짐)
        for c in range(4):
            cx = c * s + (s / 2 if r % 2 else 0); cy = r * h
            d = np.hypot(((XX - cx + N / 2) % N) - N / 2, ((YY - cy + N / 2) % N) - N / 2)
            m = d < best; second = np.where(m, best, np.minimum(second, d)); best = np.where(m, d, best)
            cid = np.where(m, ((r * 7 + c * 13) % 17) / 17.0, cid); k += 1
    seam = 1 - smooth(second - best, 0, 6)
    rivet = np.zeros((N, N), np.float32)
    ang = np.arctan2(YY, XX)
    edge_band = smooth(second - best, 6, 9) * (1 - smooth(second - best, 9, 12))
    riv = smooth(np.sin(best * 0.0 + (XX + YY) * 0.25), 0.95, 1.0)                                       # 줄눈 안쪽 점 리벳
    rivet = edge_band * smooth(vnoise(rng, 90), 0.7, 0.8)
    plate = 0.26 + 0.1 * cid + 0.05 * (vnoise(rng, 60) - .5)
    hammer = 1 - smooth(worley(rng, 30), 0.05, 0.9)
    v = plate + 0.04 * hammer
    a = np.dstack([v * 0.95, v, v * 1.05])
    pat = smooth(vnoise(rng, 7) * 0.6 + vnoise(rng, 20) * 0.4, 0.5, 0.75) * (0.5 + 0.5 * seam)          # 청록 녹(줄눈 둘레에 많음)
    a = a + (np.dstack([0.22, 0.42, 0.36]) * np.ones((N, N, 3)) - a) * (pat * 0.75)[..., None]
    bevel = smooth(second - best, 4, 8) * (1 - smooth(second - best, 8, 14))
    a = a * (1 - 0.75 * seam[..., None]) + bevel[..., None] * 0.08 + rivet[..., None] * 0.3
    return img(a)


def canvas():
    rng = np.random.default_rng(79)
    weave = (np.sin(XX * np.pi / 3) * np.sin(YY * np.pi / 3)) * 0.5 + 0.5
    slub = sum(np.roll(vnoise(rng, 90), j, 1) for j in range(0, 20, 2)) / 10                           # 실 굵기 차이(가로줄)
    stain = smooth(vnoise(rng, 5) * 0.6 + vnoise(rng, 12) * 0.4, 0.55, 0.75)
    ring = smooth(1 - np.abs(vnoise(rng, 5) * 0.6 + vnoise(rng, 12) * 0.4 - 0.6) * 30, 0.5, 1.0)
    patch = np.zeros((N, N), np.float32); x0, y0 = rng.integers(60, 400, 2); patch[y0:y0 + 90, x0:x0 + 110] = 1   # 기운 천 조각
    stitch = np.zeros((N, N), np.float32)
    for t in range(0, 110, 8): stitch[y0 - 3:y0, x0 + t:x0 + t + 4] = 1; stitch[y0 + 90:y0 + 93, x0 + t:x0 + t + 4] = 1
    for t in range(0, 90, 8): stitch[y0 + t:y0 + t + 4, x0 - 3:x0] = 1; stitch[y0 + t:y0 + t + 4, x0 + 110:x0 + 113] = 1
    v = 0.92 + 0.06 * weave + 0.06 * (slub - .5) - 0.1 * stain - 0.08 * ring + 0.05 * patch - 0.35 * stitch + fine(rng, 0.04)
    return img(norm1(np.dstack([v, v * 0.98, v * 0.93])))


ART = {"Masonry": masonry, "Brick": brick, "Plaster": plaster, "Slate": slate, "Planks": planks, "ForgedIron": forged_iron,
       "CaveRock": cave_rock, "Dirt": dirt, "ShellPlate": shell_plate, "Canvas": canvas}

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); made = {}
    for name, fn in ART.items():
        if len(sys.argv) > 1 and name not in sys.argv[1:]: continue
        im = fn(); im.save(os.path.join(OUT, name + ".png")); made[name] = im; print("✔", name)
    # 미리보기: 대표 재질 색을 곱한 실제 보일 색(전체를 다시 읽어 만듦)
    COL = {"Masonry": (0.56, 0.56, 0.58), "Brick": (0.66, 0.33, 0.28), "Plaster": (0.93, 0.92, 0.88), "Slate": (0.21, 0.22, 0.26), "Planks": (0.56, 0.36, 0.18),
           "ForgedIron": (0.17, 0.17, 0.19), "CaveRock": (0.5, 0.42, 0.36), "Dirt": (0.46, 0.34, 0.24), "ShellPlate": (1, 1, 1), "Canvas": (0.9, 0.82, 0.62)}
    S = 180; out = Image.new("RGB", (5 * (S + 6), 2 * (S + 6)), (38, 34, 30))
    for k, name in enumerate(ART):
        a = np.asarray(Image.open(os.path.join(OUT, name + ".png")).convert("RGB").resize((S, S)), np.float32) / 255 * np.array(COL[name])
        out.paste(img(a), ((k % 5) * (S + 6), (k // 5) * (S + 6)))
    out.save(os.path.join(T.ROOT, "previews", "texture_real.png"))
