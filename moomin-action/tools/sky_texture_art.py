"""천상국 질감 3종 (docs/TEXTURES.md — 솜구름 + 금빛 번개 장식)
  Cotton    : 솜구름(몽글몽글한 솜뭉치 + 잔 솜털 + 틈은 옅은 하늘빛 그늘)  → Sky_Cloud
  GoldBolt  : 금 장식에 새긴 번개 무늬(지그재그 음각 + 망치 자국 + 광택 줄)  → Sky_Gold · Sky_GoldDeep
  CloudMarble: 흰 대리석 + 구름결 + 금빛 번개 상감                           → Sky_Marble · Sky_White · Sky_Statue
→ unity/Assets/Resources/World/Sky/<이름>.png (512, 이음매 없음, 알베도 평균 ≈ 1 → 재질 색에 곱해짐)
타일 길이(미터) TILE_M = blender build_sky_kingdom.py 의 box_uv_mats 인자 = Unity CastleTextures.Sky. 미리보기 previews/texture_sky.png"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from texture_art import vnoise, worley, smooth, blur, N
import texture_art as T

OUT = os.path.join(T.ROOT, "unity", "Assets", "Resources", "World", "Sky")
TILE_M = {"Cotton": 3.0, "GoldBolt": 1.0, "CloudMarble": 3.0}


def img(a): return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))


def bolts(rng, count, width, seglen=(18, 40), steps=(5, 9)):
    """이음매 없는 지그재그 번개(가지 포함) 마스크 0~1 — 가장자리를 넘는 선은 반대편에도 그림."""
    im = Image.new("L", (N, N), 0); d = ImageDraw.Draw(im)
    for _ in range(count):
        x, y = rng.random(2) * N; ang = rng.uniform(0.9, 2.2); pts = [(x, y)]
        for k in range(rng.integers(*steps)):
            L = rng.uniform(*seglen); side = 1 if k % 2 == 0 else -1
            a = ang + side * rng.uniform(0.5, 0.9); x += np.cos(a) * L; y += np.sin(a) * L; pts.append((x, y))
            if rng.random() < 0.25:                                                                     # 짧은 가지
                bx, by = x + np.cos(a + side * 0.8) * L * 0.7, y + np.sin(a + side * 0.8) * L * 0.7
                for ox in (-N, 0, N):
                    for oy in (-N, 0, N): d.line([(x + ox, y + oy), (bx + ox, by + oy)], fill=170, width=max(1, width - 2))
        for ox in (-N, 0, N):
            for oy in (-N, 0, N): d.line([(px + ox, py + oy) for px, py in pts], fill=255, width=width, joint="curve")
    return np.asarray(im, np.float32) / 255.0


def cotton():
    rng = np.random.default_rng(51)
    big = 1 - smooth(worley(rng, 7), 0.15, 0.85); mid = 1 - smooth(worley(rng, 18), 0.1, 0.85)
    fib = np.zeros((N, N), np.float32)
    for _ in range(4000):                                                                               # 잔 솜털(곱슬 짧은 실)
        x0, y0 = rng.random(2) * N; a = rng.random() * 6.283; ln = rng.integers(6, 16); cur = (rng.random() - .5) * 0.5
        xs, ys = x0 + np.cumsum(np.cos(a + cur * np.arange(ln))), y0 + np.cumsum(np.sin(a + cur * np.arange(ln)))
        np.add.at(fib, (ys.astype(int) % N, xs.astype(int) % N), 0.15)
    fib = np.clip(blur(fib, 2), 0, 1)
    h = 0.6 * big + 0.28 * mid + 0.12 * fib; h = (h - h.min()) / (h.max() - h.min())
    v = 0.86 + 0.14 * h ** 0.7
    a = np.dstack([v - 0.05 * (1 - h), v - 0.03 * (1 - h), v + 0.02 * (1 - h)])                         # 틈 = 옅은 하늘빛 그늘
    return img(a)


def bolt_ornament(cols=3, rows=3, scale=0.9):
    """채워진 ⚡ 모양을 엇갈린 격자로 배치한 장식 무늬(이음매 없음) → (채움, 테두리) 마스크."""
    SS = 2; M = N * SS; fill = Image.new("L", (M, M), 0); line = Image.new("L", (M, M), 0)
    df, dl = ImageDraw.Draw(fill), ImageDraw.Draw(line)
    shape = [(0.15, -0.5), (0.42, -0.5), (0.12, -0.05), (0.36, -0.05), (-0.2, 0.55), (0.0, 0.08), (-0.24, 0.08)]   # 번개 한 개(가로세로 ±0.5)
    cw, ch = M / cols, M / rows
    for r in range(rows):
        for c in range(cols):
            cx, cy = (c + 0.5 + (0.5 if r % 2 else 0)) * cw, (r + 0.5) * ch
            for ox in (-M, 0, M):
                for oy in (-M, 0, M):
                    pts = [(cx + ox + x * cw * scale, cy + oy + y * ch * scale) for x, y in shape]
                    df.polygon(pts, fill=255); dl.line(pts + [pts[0]], fill=255, width=4 * SS)
    f = np.asarray(fill.resize((N, N), Image.LANCZOS), np.float32) / 255; l = np.asarray(line.resize((N, N), Image.LANCZOS), np.float32) / 255
    return f, l


def gold_bolt():
    rng = np.random.default_rng(53)
    fill, line = bolt_ornament()
    hammer = 1 - smooth(worley(rng, 28), 0.1, 0.9)                                                    # 망치 자국
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N
    sheen = np.sin((x + y + (vnoise(rng, 4) - .5) * 0.3) * np.pi * 4) * 0.5 + 0.5                   # 결 따라 흐르는 광택 줄
    v = 0.84 + 0.08 * hammer + 0.06 * sheen                                                         # 바탕 = 살짝 무광
    v = v + 0.16 * fill * (1 - line)                                                                # 번개 = 볼록하게 밝은 광택 금
    v = v * (1 - 0.45 * line)                                                                       # 둘레 = 음각 홈(어둡게)
    a = np.dstack([v * 1.03, v * 1.0, v * 0.88])
    return img(a)


def cloud_marble():
    rng = np.random.default_rng(57)
    wisp = vnoise(rng, 4) * 0.5 + vnoise(rng, 9) * 0.3 + vnoise(rng, 20) * 0.2
    swirl = smooth(1 - np.abs(np.sin((wisp * 5) * np.pi)), 0.75, 1.0)                                  # 구름결(소용돌이 줄)
    base = 0.95 - 0.06 * swirl + (vnoise(rng, 60) - .5) * 0.03
    a = np.dstack([base, base * 0.995, base * 1.01])
    bm = blur(bolts(rng, 4, 3, seglen=(26, 60)), 1)                                                     # 가는 금빛 번개 상감
    gold = np.dstack([1.0, 0.8, 0.38]) * np.ones((N, N, 3))
    a = a + (gold - a) * (bm * 0.85)[..., None]
    return img(a)


ART = {"Cotton": cotton, "GoldBolt": gold_bolt, "CloudMarble": cloud_marble}

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); made = {}
    for name, fn in ART.items():
        im = fn(); im.save(os.path.join(OUT, name + ".png")); made[name] = im; print("✔", name)
    S = 220; out = Image.new("RGB", (len(made) * (S + 8), 2 * S + 8), (38, 34, 30))
    for k, (name, im) in enumerate(made.items()):
        out.paste(im.resize((S, S)), (k * (S + 8), 0)); t = im.resize((S // 2, S // 2))
        for i in range(2):
            for j in range(2): out.paste(t, (k * (S + 8) + i * (S // 2), S + 8 + j * (S // 2)))
    out.save(os.path.join(T.ROOT, "previews", "texture_sky.png"))
