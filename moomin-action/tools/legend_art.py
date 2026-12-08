"""레인보우 딸기 전설 두루마리 그림(UI/LegendScroll.cs) — 사용자 추천 연출: 오래된 양피지 위에 금빛 글자가 한 줄씩.
- Scroll.png : 낡은 양피지(누렇게 바랜 섬유결 · 얼룩 · 그을린 가장자리 · 찢긴 테두리) + 위아래 나무 두루마리 봉(금 마개)
- ImageFrame.png : 그림 틀(금박 이중 선 · 모서리 마름모, 9분할 테두리 FRAME_B — 2배 해상도)
1 UI 단위 = 1 픽셀(화면 1920×1080 기준). 배치 숫자는 UI/LegendScroll.cs · tools/legend_mock.py 와 같게.
실행: python3 tools/legend_art.py"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "UI", "Legend")
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(11)

# 배치(UI 단위) — LegendScroll.cs 의 SCROLL/PAPER/ROD 와 같게
SCROLL = (1860, 1064)      # 그림 전체(봉 포함) — 화면(1920×1080)을 거의 채움
PAPER = (1720, 964)        # 양피지
ROD_H = 46                 # 봉 굵기
FRAME = 192; FRAME_B = 60  # 그림 틀 원본 크기(픽셀, 2배 해상도 — UITheme.Art 는 pixelsPerUnit 200) · 9분할 테두리 60px = UI 30

GOLD = (214, 172, 92); GOLD_HI = (250, 226, 160); GOLD_DK = (120, 86, 38)


def noise(w, h, cell, amp):
    small = rng.normal(0, 1, (max(2, h // cell), max(2, w // cell))).astype(np.float32)
    img = Image.fromarray(((small * 40) + 128).clip(0, 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    return (np.asarray(img).astype(np.float32) - 128) / 40 * amp


def paper(w, h):
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    # 가장자리까지 거리(픽셀) + 찢긴 잡음 → 알파·그을림
    d = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy))
    d = d + noise(w, h, 18, 6) + noise(w, h, 5, 2.5)
    alpha = np.clip((d - 6) / 3, 0, 1)
    burn = np.clip(1 - (d - 6) / 34, 0, 1) ** 1.5               # 테두리 그을림
    # 바탕: 누렇게 바랜 양피지 → 가운데 밝게
    cx, cy = (xx - w / 2) / (w / 2), (yy - h / 2) / (h / 2)
    vign = np.clip(np.sqrt(cx ** 2 * 0.8 + cy ** 2), 0, 1.2)
    base = np.array((226, 201, 152), np.float32); edge = np.array((176, 134, 82), np.float32)
    rgb = base[None, None] * (1 - vign[..., None] * 0.75) + edge[None, None] * (vign[..., None] * 0.75)
    # 섬유결(가로) + 큰 얼룩 + 작은 반점
    fib = Image.fromarray((rng.normal(0, 1, (h, w)) * 30 + 128).clip(0, 255).astype(np.uint8)).resize((w // 8, h)).resize((w, h), Image.BILINEAR)
    rgb += ((np.asarray(fib).astype(np.float32) - 128) / 128 * 9)[..., None]
    rgb += noise(w, h, 90, 10)[..., None] * np.array([1.0, 0.95, 0.8])[None, None]
    stains = np.clip(noise(w, h, 140, 1.0) - 0.9, 0, 1)
    rgb -= (stains * 38)[..., None] * np.array([0.8, 1.0, 1.3])[None, None]
    specks = (rng.random((h, w)) > 0.9993).astype(np.float32)
    specks = np.asarray(Image.fromarray((specks * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))).astype(np.float32) / 255
    rgb -= (specks * 90)[..., None]
    # 그을린 가장자리
    burnt = np.array((70, 40, 18), np.float32)
    rgb = rgb * (1 - burn[..., None] * 0.85) + burnt[None, None] * (burn[..., None] * 0.85)
    # 접힌 자국(가로 두 줄 · 세로 한 줄)
    for fy in (h * 0.36, h * 0.68):
        rgb -= (np.exp(-((yy - fy) / 3.5) ** 2) * 16)[..., None]
        rgb += (np.exp(-((yy - fy - 5) / 4) ** 2) * 7)[..., None]
    rgb -= (np.exp(-((xx - w * 0.5) / 4) ** 2) * 10)[..., None]
    out = np.dstack([rgb.clip(0, 255), alpha * 255]).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def rod(w, h):
    """나무 봉: 세로 음영 원통 + 결 + 양끝 금 마개."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    v = (yy - h / 2) / (h / 2)
    shade = np.clip(1 - v ** 2, 0, 1) ** 0.5
    wood = np.array((96, 56, 30), np.float32)[None, None] * (0.45 + 0.75 * shade[..., None])
    grain = noise(w, h, 4, 8); wood += grain[..., None] * np.array([1, 0.7, 0.4])
    hl = np.exp(-((v + 0.45) / 0.12) ** 2) * 50; wood += hl[..., None]
    img = np.dstack([wood.clip(0, 255), np.full((h, w), 255, np.float32)]).astype(np.uint8)
    im = Image.fromarray(img, "RGBA")
    cap = 64
    capim = np.zeros((h, cap, 4), np.float32)
    gold = np.array(GOLD, np.float32)[None, None] * (0.5 + 0.7 * shade[:, :cap, None]) + (np.exp(-((v[:, :cap] + 0.4) / 0.15) ** 2) * 80)[..., None]
    capim[..., :3] = gold.clip(0, 255); capim[..., 3] = 255
    ring = Image.fromarray(capim.astype(np.uint8), "RGBA")
    dr = ImageDraw.Draw(ring)
    for x in (10, 22, cap - 12): dr.line([(x, 2), (x, h - 3)], fill=GOLD_DK + (255,), width=3)
    im.paste(ring, (0, 0)); im.paste(ring.transpose(Image.FLIP_LEFT_RIGHT), (w - cap, 0))
    # 둥근 끝
    m = Image.new("L", (w, h), 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, w - 1, h - 1], radius=h // 2 - 4, fill=255)
    im.putalpha(Image.fromarray(np.minimum(np.asarray(im.getchannel("A")), np.asarray(m))))
    return im


def scroll():
    W, H = SCROLL; pw, ph = PAPER
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    # 종이 그림자
    sh = Image.new("L", (W, H), 0); ImageDraw.Draw(sh).rectangle([(W - pw) // 2 + 10, (H - ph) // 2 + 18, (W + pw) // 2 + 10, (H + ph) // 2 + 18], fill=150)
    sh = sh.filter(ImageFilter.GaussianBlur(18)); img.paste(Image.new("RGBA", (W, H), (0, 0, 0, 255)), (0, 0), sh)
    p = paper(pw, ph); img.alpha_composite(p, ((W - pw) // 2, (H - ph) // 2))
    r = rod(W - 20, ROD_H)
    for y in ((H - ph) // 2 - ROD_H // 2, (H + ph) // 2 - ROD_H // 2):
        rs = Image.new("L", (W, H), 0); ImageDraw.Draw(rs).rounded_rectangle([14, y + 8, W - 6, y + ROD_H + 8], radius=20, fill=140)
        img.paste(Image.new("RGBA", (W, H), (0, 0, 0, 255)), (0, 0), rs.filter(ImageFilter.GaussianBlur(6)))
        img.alpha_composite(r, (10, y))
    return img


def frame():
    s = FRAME * 2; b = FRAME_B * 2
    im = Image.new("RGBA", (s, s), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, s - 1, s - 1], outline=GOLD_DK + (255,), width=10)
    d.rectangle([10, 10, s - 11, s - 11], outline=GOLD + (255,), width=14)
    d.rectangle([24, 24, s - 25, s - 25], outline=GOLD_HI + (220,), width=4)
    d.rectangle([40, 40, s - 41, s - 41], outline=GOLD_DK + (255,), width=6)
    for cx, cy in ((b // 2, b // 2), (s - b // 2, b // 2), (b // 2, s - b // 2), (s - b // 2, s - b // 2)):
        r = 30; d.polygon([(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)], fill=GOLD + (255,), outline=GOLD_DK + (255,))
        d.polygon([(cx, cy - 12), (cx + 12, cy), (cx, cy + 12), (cx - 12, cy)], fill=GOLD_HI + (255,))
    return im.resize((FRAME, FRAME), Image.LANCZOS)


def main():
    s = scroll(); s.save(os.path.join(OUT, "Scroll.png")); print("✔ Scroll", s.size)
    f = frame(); f.save(os.path.join(OUT, "ImageFrame.png")); print("✔ ImageFrame", f.size)


if __name__ == "__main__":
    main()
