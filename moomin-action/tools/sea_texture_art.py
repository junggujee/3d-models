"""바다 · 선착장 · 용궁 질감 4종 (docs/TEXTURES.md)
  PierWood : 따뜻한 나뭇결(널빤지 이음 + 옹이)   → 선착장 나무
  SandWash : 맑은 수채화 모래(물감 번짐 + 잔 알갱이) → 모래·젖은 모래·바다 밑
  Wash     : 맑은 수채화(투명한 물감 얼룩 + 가장자리 고임) → 항구 건물·바위
  Pearl    : 진주빛 수채화(옅은 물감 + 분홍·청록·보라로 번지는 무지개 광택 + 반짝 점) → 용궁 돌·석상·조개
→ unity/Assets/Resources/World/Sea/<이름>.png (512, 이음매 없음, 알베도 평균 ≈ 1 → 재질 색에 곱해짐)
타일 길이(미터)는 TILE_M — blender 의 box_uv_mats 인자와 Unity SeaTextures 와 같게. 미리보기 previews/texture_sea.png"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from texture_art import vnoise, smooth, blur, N
import texture_art as T

OUT = os.path.join(T.ROOT, "unity", "Assets", "Resources", "World", "Sea")
TILE_M = {"PierWood": 1.6, "SandWash": 4.0, "Wash": 2.5, "Pearl": 3.0}


def img(a): return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
def paper(rng, a, amt=0.04): return a + ((vnoise(rng, 150) - .5) * amt)[..., None]
def pigment(rng, lo=0.55, hi=0.7):
    """물감이 고인 얼룩: 큰 번짐 + 가장자리가 살짝 진한 고리(번진 수채화 특유의 결)"""
    f = vnoise(rng, 5) * 0.55 + vnoise(rng, 11) * 0.3 + vnoise(rng, 26) * 0.15
    pool = smooth(f, lo, hi); ring = smooth(1 - np.abs(f - lo - (hi - lo) / 2) * 22, 0.4, 1.0)
    return f, pool, ring


def pier_wood():
    rng = np.random.default_rng(31)
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N
    warp = (vnoise(rng, 4) - .5) * 0.5 + (vnoise(rng, 9) - .5) * 0.12
    ring = np.sin((x * 11 + warp * 6) * np.pi * 2) * 0.5 + 0.5
    g = vnoise(rng, 100); gl = sum(np.roll(g, k, 0) for k in range(0, 48, 3)) / 16
    grain = ring * 0.4 + gl * 0.6
    plank = np.floor(x * 4).astype(int) % 4; tone = (np.array([0.0, 0.5, 0.2, 0.7])[plank] - 0.3) * 0.08   # 널빤지마다 살짝 다른 톤
    seam = np.zeros((N, N), np.float32)
    for k in range(4): seam[:, k * N // 4:k * N // 4 + 4] = 1
    seam = blur(seam, 1)
    knot = np.zeros((N, N), np.float32)
    for _ in range(5):
        cx, cy = rng.integers(0, N, 2); rr = rng.integers(10, 22)
        yy, xx = np.mgrid[0:N, 0:N]; d = np.hypot(((xx - cx + N // 2) % N) - N // 2, (((yy - cy + N // 2) % N) - N // 2) * 0.6) / rr
        knot += np.clip(1 - d, 0, 1) ** 0.7
    v = 0.78 + 0.28 * grain + tone - 0.4 * seam - 0.25 * np.clip(knot, 0, 1)
    return img(np.dstack([v * 1.05, v * 1.0, v * 0.9]))


def sand_wash():
    rng = np.random.default_rng(37)
    f, pool, ring = pigment(rng, 0.5, 0.68)
    ripple = np.sin((vnoise(rng, 6) * 9 + np.mgrid[0:N, 0:N][0] / N * 6) * np.pi * 2) * 0.5 + 0.5          # 물결 모양 자국
    grains = vnoise(rng, 200)
    v = 0.96 - 0.07 * pool - 0.06 * ring + 0.03 * ripple + (grains - .5) * 0.08
    a = np.dstack([v * 1.0, v * 0.99, v * 0.95])
    return img(paper(rng, a, 0.03))


def wash():
    rng = np.random.default_rng(41)
    f, pool, ring = pigment(rng, 0.45, 0.65); f2, pool2, ring2 = pigment(rng, 0.55, 0.75)
    v = 0.95 - 0.10 * pool - 0.07 * ring - 0.05 * pool2 - 0.04 * ring2
    tint = (vnoise(rng, 8) - .5) * 0.07                                                                  # 물감 색이 살짝 갈림
    a = np.dstack([v - tint, v, v + tint])
    return img(paper(rng, a, 0.04))


def pearl():
    rng = np.random.default_rng(43)
    f, pool, ring = pigment(rng, 0.45, 0.65)
    base = 0.97 - 0.06 * pool - 0.04 * ring
    h1 = vnoise(rng, 4) * 6.283 + vnoise(rng, 9) * 3.0                                                   # 무지개 광택 위상
    irid = np.dstack([np.sin(h1) * 0.5 + 0.5, np.sin(h1 + 2.1) * 0.5 + 0.5, np.sin(h1 + 4.2) * 0.5 + 0.5])   # 분홍→청록→보라
    amt = (0.04 + 0.06 * smooth(vnoise(rng, 6), 0.35, 0.75))[..., None]
    a = np.dstack([base, base, base]) * (1 - amt) + irid * amt * 1.05
    sp = smooth(vnoise(rng, 130), 0.9, 0.97)[..., None] * 0.18                                           # 반짝 점
    return img(paper(rng, np.clip(a + sp, 0, 1), 0.02))


ART = {"PierWood": pier_wood, "SandWash": sand_wash, "Wash": wash, "Pearl": pearl}

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); made = {}
    for name, fn in ART.items():
        im = fn(); im.save(os.path.join(OUT, name + ".png")); made[name] = im; print("✔", name)
    S = 200; out = Image.new("RGB", (len(made) * (S + 8), 2 * S + 8), (38, 34, 30))
    for k, (name, im) in enumerate(made.items()):
        out.paste(im.resize((S, S)), (k * (S + 8), 0)); t = im.resize((S // 2, S // 2))
        for i in range(2):
            for j in range(2): out.paste(t, (k * (S + 8) + i * (S // 2), S + 8 + j * (S // 2)))
    out.save(os.path.join(T.ROOT, "previews", "texture_sea.png"))
