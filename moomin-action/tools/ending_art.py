"""베타 테스트 완결 엔딩 그림(UI/BetaEnding.cs · 글 Story/BetaEndingText.cs) — 실루엣 + 빛 번짐 풍경 5장, 1920×1080 jpg.
  dawn   : 새벽 선착장 — 장밋빛 수평선 · 반쯤 뜬 해 · 바다 물빛 길 · 다리 실루엣 · 바다로 뛰어드는 고래 떼와 물보라
  harpp  : 하프프 — 언덕 위 구래성(탑 · 깃발) 아침 햇살 · 앞쪽 꽃밭(꽃이 피는 노역장)
  sky    : 천상국 — 뭉게구름 · 떠 있는 섬과 성 첨탑 · 풍선고래 열기구 · 빛줄기
  sea    : 고래바다왕국 — 노을 바다 · 등불을 켠 거북선(등대 빛) · 물을 뿜는 고래 · 수면 아래 산호 도시
  shadow : 흑막 — 빛 없는 바다 밑 · 위에서 떨어지는 가는 빛 · 검은 깃털 · 두건 쓴 그림자 · 붉은 눈 · 손 위 무지개 딸기 조각
출력: unity/Assets/Resources/UI/Ending/<이름>.jpg · previews/beta_ending_art.jpg(모음)
사용자가 직접 그린 그림을 같은 이름으로 넣으면 그것을 씀(UI/BetaEnding 은 Resources 에서 이름으로 읽음).
실행: python3 tools/ending_art.py"""
import os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "UI", "Ending"); os.makedirs(OUT, exist_ok=True)
PRE = os.path.join(ROOT, "previews")
W, H = 1920, 1080
rng = np.random.default_rng(7)


def grad(stops):
    """세로 그라데이션: [(y0~1, (r,g,b)), ...]"""
    ys = np.linspace(0, 1, H)[:, None]; img = np.zeros((H, 1, 3), np.float32)
    for (y0, c0), (y1, c1) in zip(stops, stops[1:]):
        m = (ys >= y0) & (ys <= y1); t = np.clip((ys - y0) / max(1e-6, y1 - y0), 0, 1); t = t * t * (3 - 2 * t)
        img = np.where(m[..., None], np.array(c0, np.float32) * (1 - t[..., None]) + np.array(c1, np.float32) * t[..., None], img)
    return np.repeat(img, W, axis=1)


def glow(img, cx, cy, r, color, k=1.0):
    yy, xx = np.mgrid[0:H, 0:W]; d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / r
    a = np.exp(-d * d * 2.2) * k
    return img + a[..., None] * np.array(color, np.float32)


def to_img(a): return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
def arr(im): return np.asarray(im).astype(np.float32)


def layer(draw_fn, blur=0):
    """흑백 마스크 층(그린 곳 = 255) → (mask array 0~1)."""
    m = Image.new("L", (W, H), 0); draw_fn(ImageDraw.Draw(m))
    if blur: m = m.filter(ImageFilter.GaussianBlur(blur))
    return arr(m)[..., None] / 255.0


def paint(img, mask, color): return img * (1 - mask) + np.array(color, np.float32) * mask


def grain(img, amp=6):
    return img + rng.normal(0, amp, (H, W, 1)).astype(np.float32)


def vignette(img, k=0.45):
    yy, xx = np.mgrid[0:H, 0:W]; d = np.sqrt(((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2)
    return img * (1 - k * np.clip(d - 0.55, 0, 1)[..., None] ** 1.5)


def whale(d, cx, cy, s, ang=0.0, flip=False):
    """고래 실루엣(옆모습): 몸통 타원 + 볼록한 이마 + 꼬리 지느러미. ang = 라디안(+ = 머리 위)."""
    pts = []
    for i in range(48):
        t = 2 * math.pi * i / 48; x = math.cos(t) * 1.0; y = math.sin(t) * (0.36 if math.sin(t) < 0 else 0.3)
        if x > 0.45: y -= 0.08 * (x - 0.45) / 0.55 * (1 if math.sin(t) < 0 else 0)
        pts.append((x, y))
    tail = [(-0.9, -0.02), (-1.35, -0.32), (-1.25, 0.0), (-1.38, 0.3), (-0.9, 0.04)]
    fin = [(0.1, 0.2), (-0.15, 0.48), (-0.2, 0.22)]
    def tr(p):
        x, y = p; x = -x if flip else x
        c, s_ = math.cos(ang), math.sin(ang); xr, yr = x * c - y * s_, x * s_ + y * c
        return (cx + xr * s, cy - yr * s)
    for poly in (pts, tail, fin): d.polygon([tr(p) for p in poly], fill=255)


def splash(d, cx, cy, s):
    for k in range(14):
        a = math.pi * (0.1 + 0.8 * k / 13); r = s * (0.6 + 0.6 * rng.random())
        x, y = cx + math.cos(a) * r * 1.3, cy - math.sin(a) * r
        rr = s * 0.07 * (0.5 + rng.random()); d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=255)
    d.ellipse([cx - s * 1.2, cy - s * 0.12, cx + s * 1.2, cy + s * 0.12], fill=255)


def stars(img, n, y_max, bright=200):
    a = img.copy()
    for _ in range(n):
        x, y = int(rng.random() * W), int(rng.random() * H * y_max); b = bright * (0.3 + 0.7 * rng.random()) * (1 - y / (H * y_max))
        a[max(0, y - 1):y + 2, max(0, x - 1):x + 2] += b * 0.35
        a[y, x] += b
    return a


def rays(img, cx, cy, n, color, spread, length, k=0.18, seed=1):
    r = np.random.default_rng(seed)
    m = Image.new("L", (W, H), 0); d = ImageDraw.Draw(m)
    for i in range(n):
        a = math.pi / 2 + (i / (n - 1) - 0.5) * spread + r.normal(0, 0.03); w = 0.012 + 0.02 * r.random()
        d.polygon([(cx, cy), (cx + math.cos(a - w) * length, cy + math.sin(a - w) * length), (cx + math.cos(a + w) * length, cy + math.sin(a + w) * length)], fill=int(120 + 120 * r.random()))
    mm = arr(m.filter(ImageFilter.GaussianBlur(18)))[..., None] / 255.0
    return img + mm * np.array(color, np.float32) * k


# ══ dawn ══
def dawn():
    img = grad([(0, (28, 30, 74)), (0.3, (92, 70, 128)), (0.5, (236, 140, 128)), (0.58, (255, 206, 150)), (0.6, (250, 196, 150)), (0.75, (96, 92, 140)), (1, (30, 34, 70))])
    img = stars(img, 160, 0.3, 160)
    HZ = int(H * 0.59)
    img = glow(img, W * 0.62, HZ, 380, (255, 190, 110), 0.9); img = glow(img, W * 0.62, HZ, 120, (255, 240, 200), 1.0)
    sun = layer(lambda d: d.ellipse([W * 0.62 - 70, HZ - 70, W * 0.62 + 70, HZ + 70], fill=255), 2)
    sun[HZ:] = 0; img = paint(img, sun, (255, 236, 196))
    # 바다 물빛 길(반짝이는 가로 줄)
    m = Image.new("L", (W, H), 0); d = ImageDraw.Draw(m)
    for i in range(240):
        y = HZ + 4 + (H - HZ) * (rng.random() ** 1.6); spread = 30 + (y - HZ) * 0.9; x = W * 0.62 + rng.normal(0, spread * 0.45)
        L = 8 + (y - HZ) * 0.12 * rng.random(); d.line([(x - L, y), (x + L, y)], fill=int(140 + 115 * rng.random()), width=2)
    img = img + arr(m.filter(ImageFilter.GaussianBlur(1.2)))[..., None] / 255.0 * np.array((255, 214, 160), np.float32) * 0.8
    # 다리(왼쪽 아래에서 바다로) 실루엣
    def pier(d):
        d.polygon([(0, H * 0.79), (W * 0.44, HZ + 26), (W * 0.47, HZ + 26), (W * 0.47, HZ + 34), (0, H * 0.86)], fill=255)
        for k in range(16):
            x = W * 0.47 * k / 15; y = H * 0.82 - (H * 0.82 - HZ - 30) * k / 15; d.rectangle([x - 4, y, x + 4, y + 30 - k], fill=255)
        for k in range(8):
            x = W * 0.06 + k * W * 0.055; y = H * 0.8 - (H * 0.8 - HZ - 26) * x / (W * 0.47); d.rectangle([x - 2, y - 46 + k * 3, x + 2, y], fill=255)
            d.ellipse([x - 7, y - 54 + k * 3, x + 7, y - 40 + k * 3], fill=255)
    img = paint(img, layer(pier, 0.8), (26, 22, 46))
    for k in range(8):                                          # 등불
        x = W * 0.06 + k * W * 0.055; y = H * 0.8 - (H * 0.8 - HZ - 26) * x / (W * 0.47) - 47 + k * 3; img = glow(img, x, y, 22, (255, 200, 120), 0.9)
    # 고래 떼(다리 끝에서 바다 쪽으로 · 공중 · 첨벙)
    def pod(d):
        for i in range(26):
            u = rng.random(); x = W * (0.49 + 0.45 * u); base = HZ + 8 + 40 * rng.random() * u
            ph = rng.random()
            if ph < 0.55:
                h = 40 + 120 * math.sin(math.pi * rng.random()); whale(d, x, base - h, 26 + 14 * (1 - u) + 8 * rng.random(), ang=rng.uniform(-0.7, 0.7))
            else:
                splash(d, x, base + 4, 24 + 10 * (1 - u))
    img = paint(img, layer(pod, 0.6), (34, 28, 58))
    def birds(d):
        for i in range(9):
            x, y, s = W * (0.2 + 0.5 * rng.random()), H * (0.15 + 0.2 * rng.random()), 10 + 8 * rng.random()
            d.line([(x - s, y - s * 0.3), (x, y), (x + s, y - s * 0.35)], fill=255, width=3)
    img = paint(img, layer(birds, 0.5), (50, 40, 80))
    return vignette(grain(img))


# ══ harpp ══
def harpp():
    img = grad([(0, (120, 170, 220)), (0.45, (250, 214, 168)), (0.62, (255, 236, 196)), (1, (120, 150, 90))])
    img = glow(img, W * 0.78, H * 0.3, 420, (255, 210, 140), 0.8); img = glow(img, W * 0.78, H * 0.3, 90, (255, 250, 230), 1.2)
    img = rays(img, W * 0.78, H * 0.3, 18, (255, 236, 190), 2.8, 1600, 0.14, 3)
    # 먼 산맥
    def hills(d, y0, amp, seed):
        r = np.random.default_rng(seed); pts = [(0, H)]
        for i in range(0, W + 40, 40): pts.append((i, y0 - amp * (0.5 + 0.5 * math.sin(i * 0.004 + seed)) - amp * 0.4 * r.random()))
        pts.append((W, H)); d.polygon(pts, fill=255)
    img = paint(img, layer(lambda d: hills(d, H * 0.6, 120, 2), 3), (170, 160, 190))
    img = paint(img, layer(lambda d: hills(d, H * 0.68, 70, 5), 1.5), (120, 130, 140))
    # 언덕 + 구래성
    def castle(d):
        d.ellipse([W * 0.12, H * 0.56, W * 0.72, H * 1.1], fill=255)
        cx, base = W * 0.42, H * 0.6
        d.rectangle([cx - 230, base - 110, cx + 230, base + 20], fill=255)          # 성벽
        for k in range(-5, 6): d.rectangle([cx + k * 42 - 12, base - 132, cx + k * 42 + 12, base - 108], fill=255)   # 흉벽
        for dx, h, w in ((-200, 260, 46), (200, 250, 46), (-90, 330, 54), (90, 320, 54), (0, 420, 70)):
            d.rectangle([cx + dx - w / 2, base - h, cx + dx + w / 2, base], fill=255)
            d.polygon([(cx + dx - w / 2 - 10, base - h), (cx + dx, base - h - w * 1.5), (cx + dx + w / 2 + 10, base - h)], fill=255)
            d.line([(cx + dx, base - h - w * 1.5), (cx + dx, base - h - w * 1.5 - 40)], fill=255, width=4)
            d.polygon([(cx + dx + 2, base - h - w * 1.5 - 40), (cx + dx + 34, base - h - w * 1.5 - 32), (cx + dx + 2, base - h - w * 1.5 - 24)], fill=255)
    img = paint(img, layer(castle, 1), (92, 70, 96))
    for dx, h in ((-90, 250), (90, 240), (0, 330), (-200, 200), (200, 190)):         # 창문 불빛
        img = glow(img, W * 0.42 + dx, H * 0.6 - h, 9, (255, 220, 140), 1.2)
    # 앞쪽 꽃밭
    img = paint(img, layer(lambda d: hills(d, H * 0.86, 40, 9), 1), (70, 110, 60))
    m = Image.new("RGB", (W, H), 0); d = ImageDraw.Draw(m); a = Image.new("L", (W, H), 0); da = ImageDraw.Draw(a)
    cols = [(255, 140, 170), (255, 220, 110), (250, 250, 250), (170, 150, 255), (255, 170, 90)]
    for i in range(1300):
        y = H * 0.84 + (H * 0.16) * rng.random() ** 0.7; x = rng.random() * W; s = 3 + (y - H * 0.84) / (H * 0.16) * 9 * rng.random()
        c = cols[int(rng.random() * len(cols))]; d.ellipse([x - s, y - s, x + s, y + s], fill=c); da.ellipse([x - s, y - s, x + s, y + s], fill=255)
    ma = arr(a.filter(ImageFilter.GaussianBlur(0.8)))[..., None] / 255.0
    img = img * (1 - ma) + arr(m.filter(ImageFilter.GaussianBlur(0.8))) * ma
    return vignette(grain(img, 5), 0.35)


# ══ sky ══
def sky():
    img = grad([(0, (60, 110, 200)), (0.5, (140, 190, 240)), (1, (230, 240, 255))])
    img = glow(img, W * 0.5, H * 0.12, 500, (255, 250, 220), 0.6)
    img = rays(img, W * 0.5, -100, 22, (255, 255, 235), 1.5, 1500, 0.16, 5)
    def clouds(d, y, n, smin, smax, seed):
        r = np.random.default_rng(seed)
        for i in range(n):
            x = r.random() * W; s = smin + (smax - smin) * r.random(); yy = y + r.normal(0, 30)
            for k in range(6): ox, oy, ss = r.normal(0, s * 0.6), r.normal(0, s * 0.18) - abs(r.normal(0, s * 0.2)), s * (0.5 + 0.5 * r.random()); d.ellipse([x + ox - ss, yy + oy - ss * 0.7, x + ox + ss, yy + oy + ss * 0.7], fill=255)
    far = layer(lambda d: clouds(d, H * 0.75, 18, 60, 130, 1), 8); img = paint(img, far * 0.85, (240, 244, 255))
    # 떠 있는 섬 + 성
    def island(d):
        cx, top = W * 0.56, H * 0.48
        pts = [(cx - 330, top)]
        for k in range(13): t = k / 12; pts.append((cx + 330 - 660 * t if False else cx - 330 + 660 * t, top + (10 if k % 2 else 0)))
        pts += [(cx + 330, top), (cx + 180, top + 120), (cx + 60, top + 260), (cx - 20, top + 330), (cx - 120, top + 200), (cx - 260, top + 90)]
        d.polygon(pts, fill=255)
        for dx, h, w in ((-200, 120, 40), (-110, 190, 50), (0, 290, 64), (110, 200, 50), (200, 130, 40)):
            d.rectangle([cx + dx - w / 2, top - h, cx + dx + w / 2, top], fill=255); d.polygon([(cx + dx - w / 2 - 8, top - h), (cx + dx, top - h - w * 2), (cx + dx + w / 2 + 8, top - h)], fill=255)
    img = paint(img, layer(island, 1.2), (120, 120, 170))
    img = paint(img, layer(lambda d: [d.polygon([(W * 0.56 - 330, H * 0.48), (W * 0.56 + 330, H * 0.48), (W * 0.56 + 300, H * 0.5), (W * 0.56 - 300, H * 0.5)], fill=255)], 2), (150, 210, 120))
    for dx, h in ((-110, 150), (0, 240), (110, 160)): img = glow(img, W * 0.56 + dx, H * 0.48 - h, 10, (255, 230, 120), 1.2)
    # 풍선고래 열기구(하늘색 고래 풍선 + 바구니)
    def balloons(d):
        for cx, cy, s, fl in ((W * 0.17, H * 0.32, 70, False), (W * 0.86, H * 0.22, 54, True), (W * 0.3, H * 0.6, 40, True)):
            whale(d, cx, cy, s, 0.05, fl); d.line([(cx - s * 0.3, cy + s * 0.3), (cx - s * 0.2, cy + s * 0.9)], fill=255, width=2); d.line([(cx + s * 0.3, cy + s * 0.3), (cx + s * 0.2, cy + s * 0.9)], fill=255, width=2)
            d.rectangle([cx - s * 0.25, cy + s * 0.9, cx + s * 0.25, cy + s * 1.15], fill=255)
    img = paint(img, layer(balloons, 1), (110, 160, 220))
    near = layer(lambda d: clouds(d, H * 0.95, 16, 110, 220, 4), 10); img = paint(img, near, (252, 252, 255))
    return vignette(grain(img, 4), 0.3)


# ══ sea ══
def sea():
    img = grad([(0, (40, 30, 80)), (0.35, (200, 90, 110)), (0.5, (255, 170, 110)), (0.52, (255, 190, 130)), (0.53, (70, 70, 130)), (1, (10, 30, 70))])
    HZ = int(H * 0.52)
    img = glow(img, W * 0.3, HZ - 10, 300, (255, 150, 90), 0.9); img = glow(img, W * 0.3, HZ - 10, 70, (255, 230, 170), 1.4)
    # 수면 아래 산호 도시(희미한 탑 실루엣 + 빛)
    def coral(d):
        for i in range(30):
            x = W * rng.random(); h = 60 + 220 * rng.random(); y = H * 0.98; w = 14 + 30 * rng.random()
            d.rectangle([x - w / 2, y - h, x + w / 2, y], fill=255); d.ellipse([x - w, y - h - w, x + w, y - h + w * 0.6], fill=255)
    cm = layer(coral, 4); img = paint(img, cm * 0.55, (30, 70, 110))
    for i in range(40): img = glow(img, W * rng.random(), H * (0.75 + 0.22 * rng.random()), 10 + 14 * rng.random(), (120, 220, 255), 0.35)
    # 물빛 줄
    m = Image.new("L", (W, H), 0); d = ImageDraw.Draw(m)
    for i in range(200):
        y = HZ + 3 + (H * 0.2) * rng.random() ** 1.5; x = W * 0.3 + rng.normal(0, 40 + (y - HZ) * 1.2); L = 6 + (y - HZ) * 0.15; d.line([(x - L, y), (x + L, y)], fill=200, width=2)
    img = img + arr(m.filter(ImageFilter.GaussianBlur(1)))[..., None] / 255.0 * np.array((255, 190, 140), np.float32) * 0.6
    # 거북선(오른쪽) + 등대 빛
    def ship(d):
        cx, y = W * 0.72, HZ + 18
        d.polygon([(cx - 260, y - 20), (cx + 240, y - 20), (cx + 190, y + 30), (cx - 210, y + 30)], fill=255)
        d.pieslice([cx - 210, y - 120, cx + 190, y + 60], 180, 360, fill=255)          # 등딱지
        d.ellipse([cx + 200, y - 70, cx + 290, y - 10], fill=255)                       # 고래 머리 뱃머리
        d.polygon([(cx - 250, y - 20), (cx - 320, y - 70), (cx - 300, y - 20), (cx - 330, y + 10)], fill=255)   # 꼬리
        d.rectangle([cx - 8, y - 210, cx + 8, y - 110], fill=255)
    img = paint(img, layer(ship, 1), (30, 24, 50))
    img = glow(img, W * 0.72, HZ - 196, 26, (255, 230, 150), 1.6)
    m = Image.new("L", (W, H), 0); d = ImageDraw.Draw(m); bx, by = W * 0.72, HZ - 196
    d.polygon([(bx, by), (bx - 900, by - 160), (bx - 900, by + 60)], fill=150); img = img + arr(m.filter(ImageFilter.GaussianBlur(26)))[..., None] / 255.0 * np.array((255, 230, 160), np.float32) * 0.35
    # 물 뿜는 고래들
    def spouts(d):
        for x, s in ((W * 0.12, 44), (W * 0.45, 36), (W * 0.56, 28)):
            d.pieslice([x - s * 1.4, HZ + 4 - s * 0.5, x + s * 1.4, HZ + 4 + s * 0.5], 180, 360, fill=255)
    img = paint(img, layer(spouts, 0.8), (26, 24, 52))
    for x, s in ((W * 0.12, 44), (W * 0.45, 36), (W * 0.56, 28)):
        def spray(d, x=x, s=s):
            for _ in range(9):
                ox, top, rr = rng.normal(0, s * 0.3), HZ - s * (0.6 + 1.6 * rng.random()) - 8, s * (0.12 + 0.12 * rng.random())
                d.ellipse([x + ox - rr, top - rr, x + ox + rr, top + rr * 2.5], fill=255)
        sm = layer(spray, 3)
        img = paint(img, sm * 0.8, (255, 230, 220))
    return vignette(grain(img, 5), 0.4)


# ══ shadow ══
def shadow():
    img = grad([(0, (6, 8, 18)), (0.6, (4, 4, 10)), (1, (0, 0, 0))])
    img = rays(img, W * 0.56, -60, 7, (120, 140, 200), 0.35, 1400, 0.22, 9)
    # 두건 쓴 그림자
    def figure(d):
        cx, base = W * 0.56, H * 1.02
        d.polygon([(cx - 330, base), (cx - 210, H * 0.62), (cx - 120, H * 0.42), (cx, H * 0.3), (cx + 120, H * 0.42), (cx + 210, H * 0.62), (cx + 330, base)], fill=255)
        d.ellipse([cx - 130, H * 0.28, cx + 130, H * 0.56], fill=255)
        d.polygon([(cx - 60, H * 0.31), (cx + 10, H * 0.18), (cx + 70, H * 0.33)], fill=255)          # 두건 끝
    fm = layer(figure, 2); img = img * (1 - fm) + np.array((2, 2, 6), np.float32) * fm
    rim = np.clip(arr(Image.fromarray((fm[..., 0] * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(10))) / 255.0 - fm[..., 0], 0, 1)[..., None]
    img = img + rim * np.array((70, 90, 160), np.float32) * 1.4
    for ex in (-42, 42): img = glow(img, W * 0.56 + ex, H * 0.44, 22, (255, 40, 40), 1.6); img = glow(img, W * 0.56 + ex, H * 0.44, 6, (255, 200, 200), 2.5)
    # 손 위 무지개 딸기 조각(일곱 빛 번짐)
    hx, hy = W * 0.56 + 160, H * 0.7
    for k, c in enumerate([(255, 70, 70), (255, 150, 60), (255, 230, 80), (90, 220, 110), (80, 150, 255), (140, 90, 255), (220, 90, 255)]):
        a = k / 7 * 2 * math.pi; img = glow(img, hx + math.cos(a) * 18, hy + math.sin(a) * 14, 60, c, 0.35)
    piece = layer(lambda d: d.polygon([(hx - 26, hy - 24), (hx + 30, hy - 18), (hx + 6, hy + 36)], fill=255), 1.5)
    img = paint(img, piece, (255, 200, 230)); img = glow(img, hx, hy, 20, (255, 255, 255), 1.0)
    # 검은 깃털(가장자리만 희미하게 빛남)
    def feathers(d):
        for i in range(26):
            x, y, L, a = W * rng.random(), H * rng.random(), 40 + 70 * rng.random(), rng.uniform(-1.2, 1.2) + math.pi / 2
            pts = []
            for k in range(20):
                t = 2 * math.pi * k / 20; px, py = math.cos(t) * L * 0.5, math.sin(t) * L * 0.13 * (1 - 0.5 * (math.cos(t) > 0))
                pts.append((x + px * math.cos(a) - py * math.sin(a), y + px * math.sin(a) + py * math.cos(a)))
            d.polygon(pts, fill=255)
    fe = layer(feathers, 1.2); edge = np.clip(arr(Image.fromarray((fe[..., 0] * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3))) / 255.0 - fe[..., 0] * 0.7, 0, 1)[..., None]
    img = img * (1 - fe * 0.9) + edge * np.array((60, 60, 110), np.float32)
    return vignette(grain(img, 4), 0.6)


ARTS = {"dawn": dawn, "harpp": harpp, "sky": sky, "sea": sea, "shadow": shadow}
thumbs = []
for name, fn in ARTS.items():
    im = to_img(fn()); im.save(os.path.join(OUT, name + ".jpg"), quality=90); thumbs.append(im.resize((640, 360))); print("✔", name)
sheet = Image.new("RGB", (640 * 3, 360 * 2), (20, 20, 20))
for i, t in enumerate(thumbs): sheet.paste(t, ((i % 3) * 640, (i // 3) * 360))
sheet.save(os.path.join(PRE, "beta_ending_art.jpg"), quality=88); print("✔ previews/beta_ending_art.jpg")
