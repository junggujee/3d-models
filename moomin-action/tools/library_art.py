"""왕궁 도서관 질감(사용자 참고 그림: 초록 다마스크 벽지 · 흰 바탕 회색 클로버 타일 · 보랏빛 꽃무늬 카펫 · 빽빽한 책등).
→ unity/Assets/Resources/World/Library/{Damask,Tile,Carpet,Books}.png
blender/build_castle_library.py 가 같은 그림을 미리보기 재질에 쓰고, Unity 는 CastleInterior.BuildLibrary 가 재질 이름(Lib_Damask …)으로 붙임.
UV 단위(Blender 스크립트와 같게): Damask 1.2m · Tile 1.4m · Carpet 1.0m · Books = 가로 7.2m × 한 층 책장 4.3m(가로로 이어지는 책 띠)."""
import os, math, random
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "World", "Library"); os.makedirs(OUT, exist_ok=True)
SS = 2   # 그린 뒤 반으로 줄여 부드럽게


def clover(d, cx, cy, r, fill):
    """네 잎 클로버(원 4개 + 가운데)"""
    for a in range(4):
        x = cx + math.cos(a * math.pi / 2) * r * 0.55; y = cy + math.sin(a * math.pi / 2) * r * 0.55
        d.ellipse((x - r * 0.48, y - r * 0.48, x + r * 0.48, y + r * 0.48), fill=fill)
    d.ellipse((cx - r * 0.3, cy - r * 0.3, cx + r * 0.3, cy + r * 0.3), fill=fill)


def damask():
    N = 256 * SS; im = Image.new("RGB", (N, N), (34, 104, 62)); d = ImageDraw.Draw(im)
    lite, mid = (64, 140, 84), (48, 122, 72)
    for k in range(-1, 2):                                   # 마름모 격자(이음매 없이)
        for s in (1, -1):
            d.line([(0 + k * N, N / 2 - s * N / 2), (N + k * N, N / 2 + s * N / 2)], fill=mid, width=5 * SS)
    for (cx, cy) in ((N / 2, N / 2), (0, 0), (N, 0), (0, N), (N, N)):
        clover(d, cx, cy, N * 0.16, lite)
        for a in range(4):                                   # 잎줄기
            x = cx + math.cos(a * math.pi / 2 + math.pi / 4) * N * 0.17; y = cy + math.sin(a * math.pi / 2 + math.pi / 4) * N * 0.17
            d.ellipse((x - N * 0.03, y - N * 0.06, x + N * 0.03, y + N * 0.06), fill=mid)
    for (cx, cy) in ((N / 2, 0), (0, N / 2), (N, N / 2), (N / 2, N)):   # 격자 교차점 작은 꽃
        clover(d, cx, cy, N * 0.07, mid); d.ellipse((cx - 5 * SS, cy - 5 * SS, cx + 5 * SS, cy + 5 * SS), fill=lite)
    im.filter(ImageFilter.GaussianBlur(0.6 * SS)).resize((256, 256), Image.LANCZOS).save(os.path.join(OUT, "Damask.png"))


def tile():
    N = 256 * SS; im = Image.new("RGB", (N, N), (238, 236, 230)); d = ImageDraw.Draw(im)
    g, g2 = (176, 176, 172), (206, 205, 200)
    d.polygon([(N / 2, N * 0.06), (N * 0.94, N / 2), (N / 2, N * 0.94), (N * 0.06, N / 2)], outline=g2, width=4 * SS)   # 안쪽 마름모
    clover(d, N / 2, N / 2, N * 0.2, g)
    for (cx, cy) in ((0, 0), (N, 0), (0, N), (N, N)): clover(d, cx, cy, N * 0.12, g)   # 모서리(이웃과 합쳐 큰 무늬)
    d.rectangle((0, 0, N - 1, N - 1), outline=(214, 212, 206), width=2 * SS)
    im.filter(ImageFilter.GaussianBlur(0.5 * SS)).resize((256, 256), Image.LANCZOS).save(os.path.join(OUT, "Tile.png"))


def carpet():
    N = 256 * SS; im = Image.new("RGB", (N, N), (142, 120, 140)); d = ImageDraw.Draw(im)
    dark, mid = (72, 56, 78), (112, 90, 112)
    for (cx, cy) in ((N / 2, N / 2), (0, 0), (N, 0), (0, N), (N, N)):
        for a in range(8):                                   # 꽃잎 8
            x = cx + math.cos(a * math.pi / 4) * N * 0.14; y = cy + math.sin(a * math.pi / 4) * N * 0.14
            d.ellipse((x - N * 0.06, y - N * 0.06, x + N * 0.06, y + N * 0.06), fill=dark)
        d.ellipse((cx - N * 0.07, cy - N * 0.07, cx + N * 0.07, cy + N * 0.07), fill=mid)
    for (cx, cy) in ((N / 2, 0), (0, N / 2), (N, N / 2), (N / 2, N)): clover(d, cx, cy, N * 0.1, mid)
    im.filter(ImageFilter.GaussianBlur(0.7 * SS)).resize((256, 256), Image.LANCZOS).save(os.path.join(OUT, "Carpet.png"))


def books():
    """가로 7.2m 책 띠(가로로 이어짐) × 선반 5칸(한 층 책장 4.3m). 진한 빨강·초록·남색·밤색·황갈 책등 + 금 띠, 가끔 기운 책·빈 틈."""
    random.seed(11); W, H = 2048, 1024; im = Image.new("RGB", (W, H), (40, 24, 14)); d = ImageDraw.Draw(im)
    cols = [(122, 26, 30), (150, 36, 38), (36, 92, 56), (52, 112, 66), (30, 44, 98), (44, 60, 126), (98, 60, 30), (168, 140, 92), (88, 30, 52), (60, 70, 40)]
    rows = 5; rh = H / rows
    for r in range(rows):
        y0 = r * rh; base = y0 + rh - 10
        d.rectangle((0, base, W, y0 + rh), fill=(86, 50, 26))                 # 선반 판
        d.rectangle((0, base, W, base + 3), fill=(120, 74, 38))
        x = 0
        while x < W:
            if random.random() < 0.05: x += random.randint(14, 40); continue   # 빈 틈
            w = random.randint(14, 30); h = rh * random.uniform(0.62, 0.9); c = random.choice(cols)
            if random.random() < 0.06 and x + 60 < W:                        # 기운 책
                d.polygon([(x, base), (x + w, base), (x + w + h * 0.35, base - h * 0.94), (x + h * 0.35, base - h * 0.94)], fill=c); x += int(w + h * 0.35) + 2; continue
            xe = min(W, x + w); d.rectangle((x, base - h, xe, base), fill=c)
            dk = tuple(int(v * 0.65) for v in c); d.line([(xe, base - h), (xe, base)], fill=dk, width=2)
            if random.random() < 0.7 and xe - x > 6:                          # 금 띠
                gy = base - h * random.uniform(0.75, 0.86); d.rectangle((x + 2, gy, xe - 2, gy + 4), fill=(214, 176, 92))
                d.rectangle((x + 2, base - h * 0.18, xe - 2, base - h * 0.18 + 3), fill=(190, 152, 80))
            x = xe + 1
        d.rectangle((0, y0, W, y0 + 6), fill=(60, 36, 18))                    # 위 선반 그림자
    im.save(os.path.join(OUT, "Books.png"))


if __name__ == "__main__":
    damask(); tile(); carpet(); books(); print("saved", OUT)
