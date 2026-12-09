"""들판 꾸미기 그림(그래픽 개선 Phase 2) → unity/Assets/Resources/World/Field/

- GrassClump.png : 잔디 다발(알파 컷아웃) 256×256 — 아래가 짙고 끝이 밝은 풀잎 20~30장
- Flowers.png    : 들꽃 2×2 아틀라스 512×512 (흰 데이지 · 노랑 미나리아재비 · 분홍 토끼풀 · 하늘 물망초)
- GroundMacro.png: 잔디 바닥 큰 얼룩(이음매 없는 512 회색, 평균 0.5 → Standard 셰이더 Detail ×2 에서 평균 1)
                   밝은 풀 · 짙은 풀 · 살짝 누런 흙 기운이 수십 m 단위로 번갈아 보이게
미리보기 previews/field_art.png
사용: python3 tools/field_art.py
"""
import os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "unity/Assets/Resources/World/Field")
rng = np.random.default_rng(7)


def tiled_noise(n, octaves):
    """이음매 없는 값 노이즈(FFT 저역 통과 — 주기 경계 자동)."""
    acc = np.zeros((n, n))
    for cells, amp in octaves:
        w = rng.standard_normal((n, n))
        f = np.fft.fft2(w)
        ky = np.fft.fftfreq(n)[:, None]; kx = np.fft.fftfreq(n)[None, :]
        k = np.sqrt(kx * kx + ky * ky)
        f *= np.exp(-(k * n / cells) ** 2)
        v = np.real(np.fft.ifft2(f)); v = (v - v.mean()) / (v.std() + 1e-9)
        acc += v * amp
    return acc


def ground_macro():
    n = 512
    big = tiled_noise(n, [(3, 1.0), (7, 0.55), (16, 0.25)])
    fine = tiled_noise(n, [(40, 1.0)])
    dry = tiled_noise(n, [(5, 1.0)])
    lum = 0.5 + 0.075 * np.tanh(big * 0.9) + 0.02 * fine           # 밝은/짙은 풀
    dry_m = np.clip((dry - 0.6) * 0.9, 0, 1)                        # 드문 누런 흙 기운
    r = lum + 0.05 * dry_m; g = lum - 0.01 * dry_m; b = lum - 0.06 * dry_m
    img = np.stack([r, g, b], -1)
    img = img - img.mean() + 0.5                                     # 평균 0.5(×2 = 원래 색)
    return Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8), "RGB")


def grass_clump():
    S = 512
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    blades = 30
    for i in range(blades):
        x0 = S * (0.18 + 0.64 * rng.random()); lean = (rng.random() - 0.5) * 0.9
        h = S * (0.55 + 0.42 * rng.random()); w = S * (0.018 + 0.016 * rng.random())
        shade = rng.random()
        base = np.array([0.17, 0.27, 0.10]) * (0.8 + 0.3 * shade); tip = np.array([0.46, 0.58, 0.27]) * (0.85 + 0.25 * shade)   # 바닥 잔디(평균 0.40,0.48,0.30)와 어울리게
        steps = 18
        for s in range(steps):
            t0, t1 = s / steps, (s + 1) / steps
            def pt(t, side):
                x = x0 + lean * h * t * t + side * w * (1 - t) ** 0.8
                y = S - 2 - h * t
                return (x, y)
            c = base + (tip - base) * (t0 ** 0.8)
            col = tuple(int(255 * v) for v in np.clip(c, 0, 1)) + (255,)
            d.polygon([pt(t0, -1), pt(t0, 1), pt(t1, 1), pt(t1, -1)], fill=col)
    return im.resize((256, 256), Image.LANCZOS)


def flower(kind):
    S = 512
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    # 줄기와 잎
    for k in range(3):
        x = S * (0.3 + 0.2 * k) + (rng.random() - 0.5) * 30; top = S * (0.28 + 0.15 * rng.random())
        d.line([(x, S - 2), (x + (rng.random() - 0.5) * 40, top)], fill=(58, 104, 40, 255), width=9)
        d.ellipse([x - 40, S * 0.72 - 14, x + 6, S * 0.72 + 14], fill=(70, 120, 46, 255))
        cx, cy = x + (rng.random() - 0.5) * 40, top
        petal, center, r = {
            "daisy": ((250, 248, 236), (240, 196, 60), 52),
            "butter": ((250, 212, 60), (210, 150, 30), 44),
            "clover": ((236, 150, 190), (200, 90, 140), 46),
            "forget": ((140, 186, 246), (250, 230, 120), 40),
        }[kind]
        n = 12 if kind == "daisy" else (5 if kind != "clover" else 16)
        for p in range(n):
            a = 2 * math.pi * p / n; pr = r * (0.55 if kind == "clover" else 0.62)
            px, py = cx + math.cos(a) * r * 0.55, cy + math.sin(a) * r * 0.55
            d.ellipse([px - pr * 0.55, py - pr * 0.55, px + pr * 0.55, py + pr * 0.55], fill=petal + (255,))
        d.ellipse([cx - r * 0.28, cy - r * 0.28, cx + r * 0.28, cy + r * 0.28], fill=center + (255,))
    return im.resize((256, 256), Image.LANCZOS)


def main():
    os.makedirs(OUT, exist_ok=True)
    g = ground_macro(); g.save(os.path.join(OUT, "GroundMacro.png"))
    c = grass_clump(); c.save(os.path.join(OUT, "GrassClump.png"))
    atlas = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    for i, k in enumerate(["daisy", "butter", "clover", "forget"]):
        atlas.paste(flower(k), ((i % 2) * 256, (1 - i // 2) * 256))   # UV(0,0) 이 왼쪽 아래: 0=왼아래 1=오른아래 2=왼위 3=오른위
    atlas.save(os.path.join(OUT, "Flowers.png"))
    # 미리보기
    pv = Image.new("RGB", (1536, 512), (60, 70, 60))
    pv.paste(g.resize((512, 512)), (0, 0))
    bg = Image.new("RGBA", (512, 512), (120, 150, 200, 255)); bg.alpha_composite(c.resize((512, 512))); pv.paste(bg.convert("RGB"), (512, 0))
    bg = Image.new("RGBA", (512, 512), (120, 150, 200, 255)); bg.alpha_composite(atlas); pv.paste(bg.convert("RGB"), (1024, 0))
    pv.save(os.path.join(ROOT, "previews/field_art.png"))
    print("ok", OUT)


if __name__ == "__main__":
    main()
