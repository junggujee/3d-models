"""
질감 이미지 만들기(docs/TEXTURES.md) — 이음매 없이 반복되는(타일링) 알베도 + 노멀 맵, 512px.
  민미: Wool_Albedo/Normal — 보송한 양털(곱슬곱슬한 몽글 결 + 틈새가 살짝 어두움)
        Felt_Albedo/Normal — 눌린 펠트(눈 · 눈썹 자수 천: 짧은 섬유가 제멋대로 엉킴)
  python3 tools/texture_art.py [wool|felt|all] → unity/Assets/Models/Textures/ + previews/texture_<이름>.png
알베도는 평균이 1 에 가까운(0.85~1.0) 밝은 무늬 — Unity 재질 색(Color)과 곱해지므로 원래 색 톤이 유지됨.
Blender 쪽 UV 는 몸 좌표(미터) 상자 투영(blender/lib.py box_uv) — 타일 한 장 = WOOL_TILE 미터(아래 값을 Unity 와 같게).
"""
import os, sys
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "unity", "Assets", "Models", "Textures")
PRE = os.path.join(ROOT, "previews")
N = 512
WOOL_TILE = 0.6   # 미터: 타일 한 장이 덮는 길이(blender/build_moomin.py 의 box_uv 인자와 같게)
FELT_TILE = 0.25


def to_normal(h, strength):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5
    n = np.dstack([-gx * strength, gy * strength, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8))


def vnoise(rng, cells):
    """이음매 없는 값 노이즈(cells×cells 격자를 N 으로 부드럽게 키움)."""
    g = rng.random((cells, cells)).astype(np.float32)
    big = np.tile(g, (3, 3))
    im = Image.fromarray((big * 255).astype(np.uint8)).resize((3 * N, 3 * N), Image.BICUBIC)
    return np.asarray(im, np.float32)[N:2 * N, N:2 * N] / 255.0


def worley(rng, cells, jitter=0.9):
    """이음매 없는 셀 노이즈 F1 거리(0 = 점 한가운데). 반환 0~1(대략 셀 크기 기준)."""
    pts = (np.stack(np.meshgrid(np.arange(cells), np.arange(cells), indexing="ij"), -1) + 0.5 +
           (rng.random((cells, cells, 2)) - 0.5) * jitter).astype(np.float32)   # (cells, cells, 2) = (y, x)
    y, x = np.mgrid[0:N, 0:N].astype(np.float32); y = y / N * cells; x = x / N * cells
    best = np.full((N, N), 9.0, np.float32)
    cy, cx = np.floor(y).astype(int), np.floor(x).astype(int)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            iy, ix = cy + dy, cx + dx
            p = pts[iy % cells, ix % cells]
            py = p[..., 0] + (iy - iy % cells); px = p[..., 1] + (ix - ix % cells)
            best = np.minimum(best, np.hypot(y - py, x - px))
    return np.clip(best, 0, 1.2) / 1.2


def smooth(a, lo, hi):
    t = np.clip((a - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def blur(a, k=1):
    for _ in range(k):
        a = (a + np.roll(a, 1, 0) + np.roll(a, -1, 0) + np.roll(a, 1, 1) + np.roll(a, -1, 1)) / 5
    return a


def wool():
    """보송한 양털: 둥글게 말린 곱슬(큰 몽글 + 잔 몽글) + 실 가닥. 몽글 꼭대기는 밝고 틈은 따뜻하게 어두움."""
    rng = np.random.default_rng(21)
    big = 1 - smooth(worley(rng, 14), 0.1, 0.75)           # 꼭대기 = 1
    mid = 1 - smooth(worley(rng, 34), 0.1, 0.8)
    fine = vnoise(rng, 96)
    fiber = np.zeros((N, N), np.float32)
    for _ in range(3200):                                   # 짧은 곡선 실 가닥(몽글 위에 솜털)
        x0, y0 = rng.random(2) * N; a = rng.random() * 6.283; ln = rng.integers(8, 22); cur = (rng.random() - 0.5) * 0.25
        xs, ys = x0 + np.cumsum(np.cos(a + cur * np.arange(ln))), y0 + np.cumsum(np.sin(a + cur * np.arange(ln)))
        np.add.at(fiber, (ys.astype(int) % N, xs.astype(int) % N), 0.18)
    fiber = np.clip(blur(fiber, 1), 0, 1)
    h = 0.55 * big + 0.25 * mid + 0.12 * fine + 0.18 * fiber
    h = (h - h.min()) / (h.max() - h.min())
    ao = 0.80 + 0.20 * h ** 0.8                              # 틈 0.80 → 꼭대기 1.0
    warm = np.dstack([ao, ao * (0.985 + 0.015 * h), ao * (0.94 + 0.06 * h)])   # 틈은 살짝 따뜻한 크림색
    sp = (fine - 0.5) * 0.05                                 # 은은한 결 얼룩
    alb = np.clip(warm + sp[..., None], 0, 1)
    return Image.fromarray((alb * 255).astype(np.uint8)), to_normal(h, 5.0), h


def felt():
    """눌린 펠트: 짧은 섬유가 사방으로 엉킨 납작한 천(양털보다 훨씬 매끈 · 잔결만)."""
    rng = np.random.default_rng(5)
    h = np.zeros((N, N), np.float32)
    for _ in range(9000):
        x0, y0 = rng.random(2) * N; a = rng.random() * 6.283; ln = rng.integers(10, 34); cur = (rng.random() - 0.5) * 0.12
        xs, ys = x0 + np.cumsum(np.cos(a + cur * np.arange(ln))), y0 + np.cumsum(np.sin(a + cur * np.arange(ln)))
        np.add.at(h, (ys.astype(int) % N, xs.astype(int) % N), 0.2)
    h = blur(np.clip(h, 0, 1.6), 1) * 0.7 + 0.3 * vnoise(rng, 40)
    h = (h - h.min()) / (h.max() - h.min())
    ao = 0.90 + 0.10 * h
    alb = np.clip(np.dstack([ao, ao, ao]) + ((vnoise(rng, 24) - 0.5) * 0.05)[..., None], 0, 1)
    return Image.fromarray((alb * 255).astype(np.uint8)), to_normal(h, 2.2), h


def seal_fur():
    """보송한 하프물범 털(조랭하프족 · 여왕 · 장군 · 반란군): 아래로 쓸린 부드러운 털 다발 + 뿌리는 살짝 회색, 끝은 밝게.
    몸 UV 는 v = 위쪽이라 털은 이미지 아래(+y)로 흐름. Unity 타일 9(몸 둘레 36번) 기준."""
    rng = np.random.default_rng(31)
    cl = worley(rng, 10); cl = np.asarray(Image.fromarray((cl * 255).astype(np.uint8)).resize((N // 2, N * 2), Image.BICUBIC), np.float32)[N // 2:N // 2 + N, :] / 255   # 세로로 늘인 다발
    cl = np.asarray(Image.fromarray((cl * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255 if cl.shape != (N, N) else cl
    clump = 1 - smooth(cl, 0.1, 0.9)                                      # 털 다발(세로로 긴 뭉텅이)
    h = np.zeros((N, N), np.float32); tip = np.zeros((N, N), np.float32)
    for _ in range(11000):                                                # 털 한 올: 아래로 흐르며 살짝 휘는 짧은 곡선
        x0, y0 = rng.random(2) * N; a = np.pi / 2 + (rng.random() - .5) * 0.7; ln = int(rng.integers(14, 34)); cur = (rng.random() - .5) * 0.06
        t = np.arange(ln); xs = x0 + np.cumsum(np.cos(a + cur * t)); ys = y0 + np.cumsum(np.sin(a + cur * t))
        w = np.linspace(1.0, 0.35, ln).astype(np.float32)                 # 뿌리 쪽이 두껍고 끝으로 갈수록 가늘게
        np.add.at(h, (ys.astype(int) % N, xs.astype(int) % N), 0.16 * w)
        np.add.at(tip, (ys[-4:].astype(int) % N, xs[-4:].astype(int) % N), 0.25)
    h = blur(np.clip(h, 0, 1.4), 1) * 0.85 + clump * 0.15
    h = (h - h.min()) / (h.max() - h.min())
    tip = np.clip(blur(tip, 1), 0, 1)
    v = 0.84 + 0.14 * h + 0.06 * tip + (vnoise(rng, 20) - .5) * 0.04
    alb = np.dstack([v * 1.0, v * 0.995, v * 0.975])                       # 뿌리 쪽 = 살짝 따뜻한 회색
    return Image.fromarray((np.clip(alb, 0, 1) * 255).astype(np.uint8)), to_normal(h, 4.0), h


def knit():
    """목도리 니트(메리야스 뜨기): V 모양 코가 세로 줄로 이어짐 + 실 꼬임 결. 타일 한 장 = 가로 8코 × 세로 12단."""
    y, x = np.mgrid[0:N, 0:N].astype(np.float32)
    cw, ch = N / 8.0, N / 12.0
    u = (x % cw) / cw; v = (y % ch) / ch
    side = np.where(u < 0.5, u * 2, (1 - u) * 2)                           # 코 한 개 = 왼쪽·오른쪽 다리가 비스듬히 만나는 V
    leg = np.clip(1 - np.abs((side - (1 - v) * 0.7 - 0.05)) * 2.2, 0, 1)        # 다리 하나의 볼록함(V: 위가 벌어지고 아래에서 만남)
    lobe = 0.55 + 0.45 * np.sin(np.pi * np.clip(v, 0, 1)) ** 0.6
    twist = (np.sin((x * 0.9 + y * 1.6) * 0.35) * 0.5 + 0.5) * 0.15       # 실 꼬임
    h = leg ** 0.7 * lobe * (0.85 + twist)
    rng = np.random.default_rng(37); h = h + (vnoise(rng, 120) - .5) * 0.05
    h = (h - h.min()) / (h.max() - h.min())
    v_ = 0.78 + 0.22 * h
    alb = np.dstack([v_, v_, v_])
    return Image.fromarray((np.clip(alb, 0, 1) * 255).astype(np.uint8)), to_normal(h, 3.2), h


def strands(rng, count, lmin, lmax, spread, weight, curl=0.06):
    """아래(+y)로 흐르는 털 가닥 높이 + 끝 위치 마스크."""
    h = np.zeros((N, N), np.float32); tip = np.zeros((N, N), np.float32)
    for _ in range(count):
        x0, y0 = rng.random(2) * N; a = np.pi / 2 + (rng.random() - .5) * spread; ln = int(rng.integers(lmin, lmax)); cur = (rng.random() - .5) * curl
        t = np.arange(ln); xs = x0 + np.cumsum(np.cos(a + cur * t)); ys = y0 + np.cumsum(np.sin(a + cur * t))
        np.add.at(h, (ys.astype(int) % N, xs.astype(int) % N), weight * np.linspace(1.0, 0.4, ln).astype(np.float32))
        np.add.at(tip, (ys[-5:].astype(int) % N, xs[-5:].astype(int) % N), 0.3)
    return h, tip


def rough_fur():
    """곰: 거칠고 굵은 털 — 길고 엉킨 가닥 + 뭉친 다발 + 뿌리 어둡고 끝 밝은 큰 명암 차이."""
    rng = np.random.default_rng(41)
    clump = 1 - smooth(worley(rng, 8), 0.05, 0.9)
    h, tip = strands(rng, 6500, 24, 60, 1.1, 0.22, curl=0.12)
    h = blur(np.clip(h, 0, 1.6), 1) * 0.7 + clump * 0.3; h = (h - h.min()) / (h.max() - h.min())
    tip = np.clip(blur(tip, 1), 0, 1)
    v = 0.7 + 0.3 * h + 0.08 * tip + (vnoise(rng, 14) - .5) * 0.1
    alb = np.dstack([v * 1.02, v, v * 0.95])
    return Image.fromarray((np.clip(alb, 0, 1) * 255).astype(np.uint8)), to_normal(h, 6.0), h


def rubber():
    """고래 · 물범: 매끈한 고무/가죽 — 아주 잔 모공 + 부드러운 주름 결 + 은은한 얼룩. 범프는 약하게."""
    rng = np.random.default_rng(43)
    pores = 1 - smooth(worley(rng, 90), 0.0, 0.25)
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N
    wr = (vnoise(rng, 5) - .5) * 0.6
    wrinkle = np.sin((y * 10 + wr) * np.pi * 2) * 0.5 + 0.5; wrinkle = smooth(wrinkle, 0.75, 1.0) * smooth(vnoise(rng, 6), 0.4, 0.7)
    h = 0.6 + 0.15 * (vnoise(rng, 30) - .5) - 0.12 * pores - 0.25 * wrinkle
    h = (h - h.min()) / (h.max() - h.min())
    mott = vnoise(rng, 8) * 0.6 + vnoise(rng, 20) * 0.4
    v = 0.9 + 0.08 * (mott - .5) + 0.06 * h
    return Image.fromarray((np.clip(np.dstack([v, v, v]), 0, 1) * 255).astype(np.uint8)), to_normal(h, 1.6), h


def dough():
    """맨두: 찐빵 반죽 — 보드라운 표면 + 잔 공기 구멍 + 살짝 갈라진 결 + 밀가루 가루(밝은 반점)."""
    rng = np.random.default_rng(47)
    holes = smooth(worley(rng, 60), 0.0, 0.18); holes = 1 - holes
    holes *= smooth(vnoise(rng, 40), 0.45, 0.7)
    puff = vnoise(rng, 6) * 0.6 + vnoise(rng, 16) * 0.4
    fold = 1 - smooth(np.abs(vnoise(rng, 5) - 0.5), 0.0, 0.03)
    h = 0.7 * puff - 0.25 * holes - 0.12 * fold + (vnoise(rng, 120) - .5) * 0.04
    h = (h - h.min()) / (h.max() - h.min())
    flour = smooth(vnoise(rng, 150), 0.82, 0.95) * 0.08
    v = 0.92 + 0.06 * h - 0.06 * holes + flour
    alb = np.dstack([v * 1.0, v * 0.99, v * 0.95])
    return Image.fromarray((np.clip(alb, 0, 1) * 255).astype(np.uint8)), to_normal(h, 2.2), h


def feather():
    """오리: 겹친 깃털 — 비늘처럼 엇갈린 둥근 깃(아래가 위를 덮음) + 깃대 + 깃가지 결. 타일 한 장 = 6 × 8 깃."""
    y, x = np.mgrid[0:N, 0:N].astype(np.float32)
    cw, ch = N / 6.0, N / 8.0
    h = np.zeros((N, N), np.float32)
    for r in range(-1, 9):
        off = (r % 2) * cw / 2
        for c in range(-1, 7):
            cx, cy = c * cw + off, r * ch
            dx = ((x - cx + N / 2) % N) - N / 2; dy = ((y - cy + N / 2) % N) - N / 2
            inside = (dx / (cw * 0.62)) ** 2 + (np.maximum(dy, 0) / (ch * 1.25)) ** 2 + (np.minimum(dy, 0) / (ch * 0.4)) ** 2
            m = np.clip(1 - inside, 0, 1)
            barb = (np.sin(np.abs(dx) * 0.9 - dy * 0.7) * 0.5 + 0.5) * 0.25                # 깃가지 결(깃대에서 비스듬히)
            shaft = np.clip(1 - np.abs(dx) / 1.6, 0, 1) * 0.35 * (dy > 0)
            val = m ** 0.5 * (0.75 + barb) + shaft * m
            h = np.where(val > 0.02, np.maximum(h * (1 - (val > 0.05)), val), h)          # 나중에 그린(아래 줄) 깃이 위를 덮음
    h = (h - h.min()) / (h.max() - h.min())
    edge = smooth(h, 0.0, 0.15)
    v = 0.82 + 0.18 * h - 0.1 * (1 - edge)
    return Image.fromarray((np.clip(np.dstack([v, v, v]), 0, 1) * 255).astype(np.uint8)), to_normal(h, 2.6), h


def frost_metal():
    """서릿발 장군: 서리 낀 금속 — 결 따라 긁힌 쇠 + 가장자리에 하얗게 번지는 성에 결정(나뭇가지 모양)."""
    rng = np.random.default_rng(53)
    brush = sum(np.roll(vnoise(rng, 200), k, 1) for k in range(0, 40, 2)) / 20
    frost_mask = smooth(vnoise(rng, 6) * 0.6 + vnoise(rng, 14) * 0.4, 0.5, 0.75)
    cr = np.zeros((N, N), np.float32)
    for _ in range(70):                                                                      # 성에 결정: 가지를 치며 뻗는 선
        x, y = rng.random(2) * N; a = rng.random() * 6.283
        for k in range(int(rng.integers(12, 28))):
            x2, y2 = x + np.cos(a) * 5, y + np.sin(a) * 5
            for t in np.linspace(0, 1, 6): cr[int(y + (y2 - y) * t) % N, int(x + (x2 - x) * t) % N] = 1
            for side in (-1, 1):
                for j in range(1, 5): cr[int(y + np.sin(a + side * 1.0) * j) % N, int(x + np.cos(a + side * 1.0) * j) % N] = 0.7
            x, y = x2, y2; a += rng.uniform(-0.25, 0.25)
    cr = np.clip(blur(cr, 1) * 1.8, 0, 1) * frost_mask
    h = 0.5 + 0.2 * brush + 0.35 * cr
    v = 0.82 + 0.1 * brush + 0.3 * cr + 0.08 * frost_mask
    alb = np.dstack([v * 0.97, v * 1.0, v * 1.04])
    return Image.fromarray((np.clip(alb, 0, 1) * 255).astype(np.uint8)), to_normal(h, 2.0), h


def sheet(name, alb, nrm, h):
    """미리보기: 알베도 · 노멀 · 높이 + 3×3 반복(이음매 확인)."""
    os.makedirs(PRE, exist_ok=True)
    tile = Image.new("RGB", (3 * 170, 3 * 170))
    small = alb.resize((170, 170))
    for i in range(3):
        for j in range(3): tile.paste(small, (i * 170, j * 170))
    out = Image.new("RGB", (3 * 256 + 20 + 3 * 170, 3 * 170), (40, 36, 32))
    out.paste(alb.resize((256, 256)), (0, 0)); out.paste(nrm.resize((256, 256)), (256, 0))
    out.paste(Image.fromarray((h * 255).astype(np.uint8)).convert("RGB").resize((256, 256)), (512, 0)); out.paste(tile, (3 * 256 + 20, 0))
    out.save(os.path.join(PRE, f"texture_{name}.png"))


if __name__ == "__main__":
    which = sys.argv[1] if len(sys.argv) > 1 else "all"
    os.makedirs(OUT, exist_ok=True)
    for name, fn in (("wool", wool), ("felt", felt), ("sealfur", seal_fur), ("knit", knit), ("roughfur", rough_fur), ("rubber", rubber), ("dough", dough), ("feather", feather), ("frostmetal", frost_metal)):
        if which not in (name, "all"): continue
        a, n, h = fn(); nm_ = {"sealfur": "SealFur", "roughfur": "RoughFur", "frostmetal": "FrostMetal"}.get(name, name.capitalize()); a.save(os.path.join(OUT, nm_ + "_Albedo.png")); n.save(os.path.join(OUT, nm_ + "_Normal.png"))
        sheet(name, a, n, h); print("✔", nm_ + "_Albedo/_Normal")
