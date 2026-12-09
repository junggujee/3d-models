"""성 안 질감 6종 (방마다 다르게 — docs/TEXTURES.md)
  알현실   : Marble(대리석 + 금빛 결) · GoldCarpet(붉은 벨벳 위 금박)
  도서관   : DarkWood(짙은 나무결) · Parchment(양피지)
  지하감옥 : WetStone(젖은 돌) · RustIron(녹슨 쇠)
→ unity/Assets/Resources/World/Castle/<이름>.png (512, 이음매 없음, 알베도만 — 입체감은 그림자 쪽 어둡기로 구워 넣음)
  · 한 장이 덮는 길이는 TILE_M (blender/lib.py box_uv_mats 의 인자 · Unity CastleTextures 와 같게)
  · 알베도 평균 ≈ 1 인 것(KEEP 아님)은 Unity 재질의 원래 색에 곱해짐 → 방마다 색 단계(Hall_Marble · Dun_StoneDark …)가 그대로 유지
  · KEEP(GoldCarpet · RustIron)은 색이 그림에 들어 있어 재질 색을 흰색으로 바꿈
미리보기: previews/texture_castle.png"""
import os, sys
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import texture_art as T
from texture_art import vnoise, worley, smooth, blur, N

ROOT = T.ROOT
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "World", "Castle")
TILE_M = {"Marble": 3.0, "GoldCarpet": 2.0, "DarkWood": 1.6, "Parchment": 1.2, "WetStone": 2.0, "RustIron": 1.0}
KEEP = {"GoldCarpet", "RustIron"}


def img(a): return Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
def gray(v): return np.dstack([v, v, v])
def lerp(a, b, t): return a + (b - a) * t[..., None]
def shade(h, k): """높이 → 틈은 어둡고 볼록한 곳은 밝은 구운 명암""" ; return 1 - k + k * h


def marble():
    """흰 대리석: 회색·금빛 결(ridged 노이즈) + 구름 얼룩 + 거울 같은 평탄한 면."""
    rng = np.random.default_rng(3)
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N
    warp = (vnoise(rng, 6) - .5) * 1.4 + (vnoise(rng, 14) - .5) * 0.5
    vein = 1 - np.abs(np.sin((x * 3 + y * 2 + warp) * np.pi))             # 결: 1 = 결 한가운데
    vein2 = 1 - np.abs(np.sin((x * 2 - y * 4 + warp * 1.3 + 0.37) * np.pi))
    v1 = smooth(vein, 0.86, 0.985); v2 = smooth(vein2, 0.9, 0.99) * 0.7
    cloud = vnoise(rng, 5) * 0.6 + vnoise(rng, 12) * 0.4
    base = 0.93 + (cloud - .5) * 0.08
    a = gray(base)
    a = lerp(a, np.dstack([0.62, 0.62, 0.66]) * np.ones((N, N, 3)), np.clip(v1 + v2, 0, 1) * 0.8)       # 회색 결
    gold = smooth(vnoise(rng, 7), 0.45, 0.7) * smooth(vein, 0.8, 0.97)                                  # 일부 결은 금빛
    a = lerp(a, np.dstack([0.8, 0.62, 0.32]) * np.ones((N, N, 3)), gold * 0.8)
    return img(a)


def gold_carpet():
    """붉은 벨벳 + 금박(불규칙한 조각으로 붙은 금박 · 가장자리는 들뜸) + 금실 마름모 무늬."""
    rng = np.random.default_rng(8)
    fib = np.zeros((N, N), np.float32)
    for _ in range(6000):
        x0, y0 = rng.random(2) * N; a = rng.random() * 6.283; ln = rng.integers(6, 14)
        xs, ys = x0 + np.cumsum(np.cos(a + np.zeros(ln))), y0 + np.cumsum(np.sin(a + np.zeros(ln)))
        np.add.at(fib, (ys.astype(int) % N, xs.astype(int) % N), 0.22)
    nap = np.clip(blur(fib, 1), 0, 1) * 0.6 + vnoise(rng, 80) * 0.4                                    # 벨벳 결
    red = np.dstack([0.58 + 0.2 * nap, 0.04 + 0.05 * nap, 0.07 + 0.05 * nap])
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N
    dia = np.abs(((x * 4) % 1) - .5) + np.abs(((y * 4) % 1) - .5)                                        # 마름모 격자(이음매 없음)
    line = smooth(1 - np.abs(dia - 0.38) * 30, 0.3, 0.95)
    cells = worley(rng, 7, 0.95)                                                                          # 금박 조각
    leaf = smooth(1 - cells, 0.55, 0.8) * smooth(vnoise(rng, 8), 0.6, 0.72)
    crinkle = vnoise(rng, 40) * 0.5 + vnoise(rng, 120) * 0.5
    goldc = np.dstack([0.88 + 0.12 * crinkle, 0.66 + 0.16 * crinkle, 0.2 + 0.12 * crinkle])
    mask = np.clip(line * 0.9 + leaf * 0.85, 0, 1)
    a = lerp(red, goldc, mask)
    return img(a)


def dark_wood():
    """짙은 나무: 세로 결 + 옹이 + 잔 갈라짐. 알베도 평균 ≈ 1."""
    rng = np.random.default_rng(12)
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N
    warp = (vnoise(rng, 4) - .5) * 0.5 + (vnoise(rng, 10) - .5) * 0.15
    ring = np.sin((x * 14 + warp * 6) * np.pi * 2) * 0.5 + 0.5
    g = vnoise(rng, 110)
    for k in range(1, 18): g = g + np.roll(vnoise(rng, 110) if k % 6 == 0 else g, k * 7, 0) * 0.0
    gl = sum(np.roll(g, k, 0) for k in range(0, 48, 3)) / 16                                              # 세로로 길게 늘임
    ring = ring * 0.45 + gl * 0.55
    streak = vnoise(rng, 3)                                                                              # 널빤지 같은 큰 색 차이
    ln = np.zeros((N, N), np.float32)
    for _ in range(40):                                                                                  # 가늘고 긴 홈
        x0 = rng.integers(0, N); y0 = rng.integers(0, N); L = rng.integers(40, 160)
        ln[(y0 + np.arange(L)) % N, (x0 + (np.sin(np.arange(L) / 9.0) * 1.5).astype(int)) % N] = 1
    ln = blur(ln, 1)
    v = 0.62 + 0.42 * ring + 0.08 * (streak - .5) - 0.35 * ln
    a = np.dstack([v * 1.04, v * 0.98, v * 0.9])
    return img(a)


def parchment():
    """양피지: 크림색 섬유 + 물 얼룩 + 가장자리 누렇게 + 잔 주름 + 군데군데 먹물 점."""
    rng = np.random.default_rng(15)
    fib = np.zeros((N, N), np.float32)
    for _ in range(5000):
        x0, y0 = rng.random(2) * N; a = rng.random() * 6.283; ln = rng.integers(10, 26)
        xs, ys = x0 + np.cumsum(np.cos(a + np.zeros(ln))), y0 + np.cumsum(np.sin(a + np.zeros(ln)))
        np.add.at(fib, (ys.astype(int) % N, xs.astype(int) % N), 0.2)
    fib = np.clip(blur(fib, 1), 0, 1)
    stain = vnoise(rng, 5) * 0.6 + vnoise(rng, 11) * 0.4
    ring = smooth(1 - np.abs(stain - 0.55) * 14, 0.3, 0.95)                                               # 얼룩 둘레 고리
    crease = np.abs(vnoise(rng, 8) - 0.5); crease = smooth(1 - crease * 24, 0.1, 0.95) * 0.5
    v = 0.93 - 0.10 * stain + 0.05 * fib - 0.12 * ring - 0.08 * crease
    a = np.dstack([v * 1.02, v * 0.97, v * 0.86])
    ink = smooth(vnoise(rng, 60), 0.82, 0.95) * 0.35
    return img(a - ink[..., None] * np.array([0.3, 0.35, 0.5]))


def wet_stone():
    """젖은 돌담: 줄지어 쌓은 다듬돌(줄마다 폭이 다름) + 어두운 줄눈(이끼) + 젖은 얼룩 + 물 반짝. 평균 ≈ 1."""
    rng = np.random.default_rng(19)
    blockid = np.zeros((N, N), np.float32); edge = np.zeros((N, N), np.float32); inner = np.zeros((N, N), np.float32)
    rows = 6; rh = N // rows
    for r in range(rows):
        cuts = np.sort(rng.integers(0, N, rng.integers(3, 5))); cuts = np.unique(np.concatenate([[0], cuts, [N]]))
        y0, y1 = r * rh, (r + 1) * rh
        edge[y0:y0 + 5, :] = 1
        for c0, c1 in zip(cuts[:-1], cuts[1:]):
            if c1 - c0 < 20: continue
            blockid[y0:y1, c0:c1] = rng.random() * 0.5 + 0.5
            edge[y0:y1, c0:c0 + 5] = 1
            inner[y0 + 5:y1, c0 + 5:c1] = 1
    edge = np.clip(blur(edge, 1) * 1.6, 0, 1)
    rough = vnoise(rng, 60) * 0.5 + vnoise(rng, 20) * 0.5
    wet = smooth(vnoise(rng, 6) * 0.7 + vnoise(rng, 16) * 0.3, 0.45, 0.7)
    v = (0.72 + 0.2 * blockid + 0.12 * (rough - .5)) * (1 - 0.65 * edge) * (1 - 0.2 * wet)
    a = np.dstack([v * 0.97, v * 1.0, v * 1.05])
    moss = smooth(vnoise(rng, 12), 0.6, 0.78) * (edge * 0.8 + 0.08)
    a = lerp(a, np.dstack([0.3, 0.4, 0.26]) * np.ones((N, N, 3)), moss * 0.7)
    glint = smooth(vnoise(rng, 110), 0.88, 0.96) * wet * (1 - edge)
    return img(a + glint[..., None] * 0.2)


def rust_iron():
    """녹슨 쇠: 어두운 철판 + 오렌지·갈색 녹 + 긁힘 + 리벳 줄 느낌의 얼룩. 색이 그림에 들어 있음(KEEP)."""
    rng = np.random.default_rng(23)
    scr = np.zeros((N, N), np.float32)
    for _ in range(260):
        x0, y0 = rng.random(2) * N; a = rng.random() * 6.283; L = rng.integers(20, 90)
        xs, ys = x0 + np.cumsum(np.full(L, np.cos(a))), y0 + np.cumsum(np.full(L, np.sin(a)))
        np.add.at(scr, (ys.astype(int) % N, xs.astype(int) % N), 0.5)
    scr = np.clip(blur(scr, 1), 0, 1)
    rust = smooth(vnoise(rng, 6) * 0.55 + vnoise(rng, 16) * 0.3 + vnoise(rng, 48) * 0.15, 0.5, 0.75)
    pit = smooth(vnoise(rng, 70), 0.7, 0.9)
    iron = 0.17 + 0.07 * vnoise(rng, 30) + 0.14 * scr
    base = np.dstack([iron, iron * 0.98, iron * 1.06])
    ru = np.dstack([0.46 + 0.2 * pit, 0.21 + 0.1 * pit, 0.08 + 0.04 * pit]) * (0.8 + 0.3 * vnoise(rng, 40))[..., None]
    a = lerp(base, ru, rust * 0.85)
    return img(a)


ART = {"Marble": marble, "GoldCarpet": gold_carpet, "DarkWood": dark_wood, "Parchment": parchment, "WetStone": wet_stone, "RustIron": rust_iron}


def sheet(ims):
    """미리보기: 한 장 + 2×2 반복(이음매 확인), 가로로 나열."""
    S = 200; out = Image.new("RGB", (len(ims) * (S + 8), 2 * S + 8), (38, 34, 30))
    for k, (name, im) in enumerate(ims.items()):
        out.paste(im.resize((S, S)), (k * (S + 8), 0))
        t = im.resize((S // 2, S // 2))
        for i in range(2):
            for j in range(2): out.paste(t, (k * (S + 8) + i * (S // 2), S + 8 + j * (S // 2)))
    os.makedirs(os.path.join(ROOT, "previews"), exist_ok=True); out.save(os.path.join(ROOT, "previews", "texture_castle.png"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); made = {}
    for name, fn in ART.items():
        if len(sys.argv) > 1 and name not in sys.argv[1:]: continue
        im = fn(); im.save(os.path.join(OUT, name + ".png")); made[name] = im; print("✔", name)
    sheet(made)
