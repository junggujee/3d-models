"""
마을·성·산 질감을 손그림 수채화풍으로(docs/TEXTURES.md — 사용자 결정). 사진 질감의 구조(기와 줄 · 돌 블록 · 회벽)는 살리고
  ① 색 면을 뭉개 물감 번짐(wash)처럼 ② 색 경계 안쪽을 짙게(수채화 가장자리 고임) ③ 물감 농도 얼룩 ④ 연필·잉크 윤곽선 ⑤ 종이결로 바꿈.
이음매 없이 반복되는 질감이 유지되도록 모든 필터를 '감싸기(wrap)' 로 처리.
사용:  python3 tools/city_watercolor.py [파일이름 …]     (없으면 전부)
입력 = tools/city_src_textures/(원본 사진 질감 — 맨 처음 실행 때 unity/Assets/City/Textures 에서 한 번 복사해 둠, 이후 항상 여기서 읽음 → 다시 돌려도 덧칠되지 않음)
출력 = unity/Assets/City/Textures/ 같은 이름(FBX 재질이 이 파일을 그대로 가리킴 — 모델·UV 는 그대로)
blender/build_map.py 로 지도를 다시 만들면 원본 사진 질감이 다시 생기니, 그 뒤엔 `rm -r tools/city_src_textures` 후 이 스크립트를 다시 돌릴 것.
미리보기: previews/city_textures_watercolor.png (전 / 후)
"""
import os, sys, glob, shutil
import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DST = os.path.join(ROOT, "unity", "Assets", "City", "Textures")
SRC = os.path.join(ROOT, "tools", "city_src_textures")
PRE = os.path.join(ROOT, "previews")
PAPER = np.array([0.98, 0.955, 0.90], np.float32)   # 따뜻한 수채화 종이
INK = np.array([0.30, 0.22, 0.20], np.float32)      # 연필·갈색 잉크

# 종류별 손맛: median = 뭉개는 정도(1.0 = 기본) · lines = 윤곽선 세기 · edge = 가장자리 고임 · blot = 농도 얼룩 · light = 밝게(종이 쪽) · lo/hi = 윤곽선 민감도
STYLE = {
    "wall":  dict(median=3.0, lines=0.10, edge=0.30, blot=0.20, light=0.34, lift=0.10, quant=10, lo=0.45, hi=0.9, grain=0.07, flow=0.5),
    "roof":  dict(median=2.2, lines=0.75, edge=0.40, blot=0.16, light=0.34, lift=0.30, quant=7,  lo=0.16, hi=0.55, grain=0.06, flow=0.7),
    "stone": dict(median=2.0, lines=0.80, edge=0.35, blot=0.17, light=0.34, lift=0.14, quant=8,  lo=0.14, hi=0.50, grain=0.06, flow=0.6),
    "rock":  dict(median=2.6, lines=0.55, edge=0.40, blot=0.24, light=0.30, lift=0.14, quant=8,  lo=0.18, hi=0.60, grain=0.06, flow=0.8),
    "grass": dict(median=3.2, lines=0.00, edge=0.00, blot=0.28, light=0.30, lift=0.08, quant=9,  lo=0.9, hi=1.0, grain=0.08, dabs=True, flow=0.9),
    "snow":  dict(median=2.0, lines=0.00, edge=0.00, blot=0.16, light=0.40, lift=0.04, quant=0,  lo=0.9, hi=1.0, grain=0.07, flow=0.6),
    "wood":  dict(median=2.4, lines=0.45, edge=0.25, blot=0.18, light=0.30, lift=0.24, quant=8,  lo=0.26, hi=0.7, grain=0.06, flow=0.6),
    "paving": dict(median=2.0, lines=0.70, edge=0.25, blot=0.18, light=0.34, lift=0.10, quant=8, lo=0.16, hi=0.5, grain=0.06, flow=0.6),
    "dirt":  dict(median=3.0, lines=0.25, edge=0.25, blot=0.26, light=0.28, lift=0.10, quant=9,  lo=0.4, hi=0.9, grain=0.07, flow=0.8),
    "water": dict(median=3.0, lines=0.10, edge=0.15, blot=0.14, light=0.20, lift=0.06, quant=0,  lo=0.4, hi=0.9, grain=0.05, flow=0.5),
    "straw": dict(median=2.8, lines=0.15, edge=0.15, blot=0.20, light=0.28, lift=0.08, quant=9,  lo=0.5, hi=0.95, grain=0.06, flow=0.6),
}
KIND = {   # 파일 이름 → 종류(원본 사진 질감 tmp*.jpg 는 아래 EXTRA 에서 눈으로 확인한 것)
    "Castle_Stone.jpg": "stone", "Mountain_Grass.jpg": "grass", "Mountain_Snow.jpg": "snow",
    "Rock_Gray.jpg": "rock", "Rock_Light.jpg": "rock", "Rock_Moss.jpg": "rock",
    "Roof_BlueGray.jpg": "roof", "Roof_Brown.jpg": "roof", "Roof_Red.jpg": "roof", "Roof_Slate.jpg": "roof", "Roof_Terracotta.jpg": "roof",
    "Wall_Cream.jpg": "wall", "Wall_Ochre.jpg": "wall", "Wall_Rose.jpg": "wall", "Wall_Sage.jpg": "wall", "Wall_White.jpg": "wall",
    # 지도 원본 재질(build_map.py 가 파일 이름을 무작위로 지음 — 눈으로 구분): 물 · 밀짚 · 이엉 · 판석 · 지붕널 · 보도 · 잔디 · 판자 · 나무 · 돌담 · 흙 · 회벽
    "tmp36cdgt1i.jpg": "water", "tmp6f1ft1dz.jpg": "straw", "tmp_iqzriu_.jpg": "straw", "tmpj80xb8wb.jpg": "paving", "tmpnje_i994.jpg": "roof",
    "tmpog0iacpz.jpg": "paving", "tmpqiktg9du.jpg": "grass", "tmpsrz2y4_v.jpg": "wood", "tmputfgsdw8.jpg": "wood", "tmpv6p54kbp.jpg": "stone",
    "tmpwbib1eig.jpg": "dirt", "tmpy0wnf5y2.jpg": "wall",
}


def smooth(a, lo, hi):
    t = np.clip((a - lo) / max(hi - lo, 1e-6), 0, 1)
    return t * t * (3 - 2 * t)


def wrap_filter(arr, fn, pad):
    """감싸기 패딩 → PIL 필터 → 잘라냄(타일 이음매 유지). arr: float(H,W,3) 0..1"""
    p = np.pad(arr, ((pad, pad), (pad, pad), (0, 0)), mode="wrap")
    im = fn(Image.fromarray((np.clip(p, 0, 1) * 255).astype(np.uint8)))
    return np.asarray(im, np.float32)[pad:-pad, pad:-pad] / 255.0


def blur1(a, sigma):
    """한 채널 가우시안 — FFT 로(주기 경계라 타일 이음매가 저절로 유지됨)."""
    h, w = a.shape; fy = np.fft.fftfreq(h)[:, None]; fx = np.fft.fftfreq(w)[None, :]
    k = np.exp(-2 * (np.pi * sigma) ** 2 * (fx * fx + fy * fy))
    return np.real(np.fft.ifft2(np.fft.fft2(a) * k)).astype(np.float32)


def vnoise(rng, cells, h, w):
    g = rng.random((cells, cells)).astype(np.float32)
    big = np.tile(g, (3, 3))
    im = Image.fromarray(big, "F").resize((3 * w, 3 * h), Image.BICUBIC)
    return np.asarray(im, np.float32)[h:2 * h, w:2 * w]


def watercolor(a, st, seed):
    h, w = a.shape[:2]; s = max(h, w) / 512.0; rng = np.random.default_rng(seed)
    orig_mean = a.reshape(-1, 3).mean(0)
    # ① 색 면 뭉개기(물감 번짐): 중간값 두 번 + 살짝 가우시안
    k = int(round(1.4 * s * st["median"])) * 2 + 1; k = max(5, min(k, 13))
    wash = a
    for _ in range(3): wash = wrap_filter(wash, lambda im: im.filter(ImageFilter.MedianFilter(k)), k * 2)
    wash = wrap_filter(wash, lambda im: im.filter(ImageFilter.GaussianBlur(1.6 * s)), int(6 * s) + 4)
    if st["quant"]:                                                  # 색 단계를 줄여 평평한 색 면(붓으로 한 번 칠한 듯) — 가장자리는 아래에서 번지게 흐림
        L = st["quant"]; q = np.round(wash * L) / L
        wash = wash * 0.35 + wrap_filter(q, lambda im: im.filter(ImageFilter.GaussianBlur(1.1 * s)), int(5 * s) + 4) * 0.65
    lum = wash @ np.array([0.3, 0.59, 0.11], np.float32)
    # ② 윤곽 = 밝기 변화가 큰 곳(원본 구조에서 뽑음 — 기와 줄 · 돌 틈)
    lb = blur1(a @ np.array([0.3, 0.59, 0.11], np.float32), 1.1 * s)
    gx = (np.roll(lb, -1, 1) - np.roll(lb, 1, 1)) * 0.5; gy = (np.roll(lb, -1, 0) - np.roll(lb, 1, 0)) * 0.5
    e = np.hypot(gx, gy); en = np.clip(e / (np.percentile(e, 97) + 1e-6), 0, 1)
    wob = 0.65 + 0.7 * vnoise(rng, int(40 * s), h, w)              # 손으로 그은 듯 끊기고 두꺼워지는 선
    line = smooth(en, st["lo"], st["hi"]) * np.clip(wob, 0, 1.2)
    # ③ 가장자리 고임: 윤곽 근처가 살짝 짙음(수채화가 마르며 가장자리에 모이는 효과)
    halo = np.clip(blur1(en, 3.0 * s) * 2.2, 0, 1)
    out = wash * (1 - st["edge"] * halo[..., None])
    # ④ 물감 농도 얼룩 + 색 번짐(따뜻/차가운 쪽으로 살짝)
    n1, n2 = vnoise(rng, 4, h, w), vnoise(rng, 11, h, w) * (0.6 + st["flow"] * 0.6)
    blot = (n1 - 0.5) * 1.2 + (n2 - 0.5) * 0.6
    out = out * (1 + st["blot"] * blot[..., None]) + (n1 - 0.5)[..., None] * np.array([0.015, 0.0, -0.015], np.float32)
    if st.get("dabs"):                                              # 풀밭: 붓 터치 자국(짧은 획이 겹침)
        d = np.zeros((h, w), np.float32)
        for _ in range(int(2600 * s * s)):
            x0, y0 = rng.random(2) * [w, h]; an = -1.2 + rng.random() * 0.5; ln = int(rng.integers(6, 14) * s) + 2
            xs = (x0 + np.cumsum(np.full(ln, np.cos(an)))).astype(int) % w; ys = (y0 + np.cumsum(np.full(ln, np.sin(an)))).astype(int) % h
            np.add.at(d, (ys, xs), (rng.random() - 0.5) * 0.5)
        d = blur1(d, 0.8 * s); out = out * (1 + d[..., None] * 0.9)
    # ⑤ 종이 쪽으로 밝게(수채화는 밝고 투명) + 윤곽선 + 종이결
    out = 1 - (1 - out) * (1 - st["lift"]); out = out ** 0.90; out = out * (1 - st["light"]) + (PAPER * out.mean(2, keepdims=True) * 1.04) * st["light"] + PAPER * st["light"] * 0.25
    out = out * (1 - st["lines"] * line[..., None] * 0.62) + INK * out * (st["lines"] * line[..., None] * 0.22)
    grain = blur1(rng.random((h, w)).astype(np.float32), 0.7 * s) - 0.5
    out = out * (1 + st["grain"] * 4 * grain[..., None])
    # 평균 색은 원본에 가깝게(장면 전체 색조 유지) — 80% 만 맞춤
    m = out.reshape(-1, 3).mean(0); fix = (orig_mean / np.maximum(m, 1e-4)) ** 0.8
    return np.clip(out * fix, 0, 1)


def main():
    os.makedirs(SRC, exist_ok=True)
    if not glob.glob(os.path.join(SRC, "*.jpg")):                    # 처음 한 번: 원본 사진 질감을 따로 보관
        for f in glob.glob(os.path.join(DST, "*.jpg")): shutil.copy(f, SRC)
    only = set(sys.argv[1:]); names = sorted(os.path.basename(f) for f in glob.glob(os.path.join(SRC, "*.jpg")))
    pairs = []
    for i, nm in enumerate(names):
        if only and nm not in only: continue
        st = STYLE[KIND.get(nm, "dirt")]
        src = np.asarray(Image.open(os.path.join(SRC, nm)).convert("RGB"), np.float32) / 255.0
        out = watercolor(src, st, 100 + i)
        Image.fromarray((out * 255).astype(np.uint8)).save(os.path.join(DST, nm), quality=93)
        pairs.append((nm, src, out)); print("✔", nm, KIND.get(nm, "dirt"))
    sheet(pairs)


def sheet(pairs):
    if not pairs: return
    os.makedirs(PRE, exist_ok=True); W = 190; cols = 4; rows = (len(pairs) + cols - 1) // cols
    from PIL import ImageDraw
    sh = Image.new("RGB", (cols * (2 * W + 8), rows * (W + 14)), (34, 30, 28)); d = ImageDraw.Draw(sh)
    for i, (nm, a, b) in enumerate(pairs):
        x, y = (i % cols) * (2 * W + 8), (i // cols) * (W + 14)
        for j, arr in enumerate((a, b)):
            sh.paste(Image.fromarray((arr * 255).astype(np.uint8)).resize((W, W)), (x + j * W, y + 14))
        d.text((x + 2, y + 1), nm, fill=(255, 235, 150))
    sh.save(os.path.join(PRE, "city_textures_watercolor.png"))


if __name__ == "__main__":
    main()
