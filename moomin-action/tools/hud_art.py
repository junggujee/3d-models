"""HUD 장식 그림 v2(2026-12 그래픽 개선 — 사용자: "양피지·금박을 살려 더 정교하고 고급스럽게, 난잡하지 않은 귀족풍 서양 문양")
  python3 tools/hud_art.py   →  unity/Assets/Resources/UI/Hud/*.png  (게임: UI/HudArt.cs 가 불러 9분할 스프라이트로)
모든 그림은 2배 해상도(pixelsPerUnit 200). 9분할 테두리(2배 px)는 아래 BORDER 와 UI/HudArt.cs 의 표가 같아야 함.

  Panel      어두운 반투명 판 + 금 이중선 + 모서리 소용돌이 덩굴·백합·보석(9분할)
  Damask     판 안에 아주 옅게 까는 다마스크 무늬(이음매 없는 타일)
  Divider    제목 아래 금 줄 + 가운데 백합 문장
  BarFrame / BarFrameThin   게이지 틀(양끝 마름모 장식) · Fill(광택 채움) · Back(홈)
  Medal      레벨 원판(월계관 + 남색 법랑)
  Skill_Bronze/Silver/Gold/Diamond/Rainbow  스킬 칸 틀(등급별 금속 · 장식 단계)
  ItemSlot · KeyBadge  아이템 칸 · 단축키 방패
"""
import os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "unity", "Assets", "Resources", "UI", "Hud")
SS = 4   # 그릴 때 4배로 그리고 줄임(매끈한 선)

GOLD = np.array([0.93, 0.76, 0.40]); GOLD_HI = np.array([1.0, 0.95, 0.78]); GOLD_LO = np.array([0.45, 0.30, 0.10])
METALS = {
    "Bronze": (np.array([0.78, 0.50, 0.28]), np.array([1.0, 0.84, 0.66])),
    "Silver": (np.array([0.80, 0.83, 0.88]), np.array([1.0, 1.0, 1.0])),
    "Gold": (GOLD, GOLD_HI),
    "Diamond": (np.array([0.72, 0.90, 1.00]), np.array([1.0, 1.0, 1.0])),
    "Rainbow": (GOLD, GOLD_HI),
}
BORDER = {"Panel": 96, "BarFrame": (44, 0), "BarFrameThin": (30, 0), "ItemSlot": 40}


# ── 기본 도구 ─────────────────────────────────────────────────────────────
def canvas(w, h): return Image.new("L", (w * SS, h * SS), 0)
def to_arr(im): return np.asarray(im, np.float32) / 255.0
def blur(a, r):
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(r)); return to_arr(im)
def dilate(a, px):
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), "L"); k = int(px) * 2 + 1
    return to_arr(im.filter(ImageFilter.MaxFilter(k if k % 2 else k + 1)))


def metal(mask, base, hi, light=(-0.55, -0.65, 0.6), relief=2.2, hue=None):
    """마스크(4배 해상도) → 양각 금속 RGBA(4배). 높이 = 흐린 마스크, 노멀 → 확산 + 반사광. hue 가 있으면 픽셀별 기본색(무지개)."""
    h = blur(mask, 1.6 * SS)
    gy, gx = np.gradient(h)
    n = np.dstack([-gx * relief * SS, -gy * relief * SS, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    L = np.array(light); L = L / np.linalg.norm(L); H = L + np.array([0, 0, 1.0]); H = H / np.linalg.norm(H)
    diff = np.clip((n * L).sum(2), 0, 1); spec = np.clip((n * H).sum(2), 0, 1) ** 24
    yy = np.linspace(0, 1, mask.shape[0])[:, None]
    b = (hue if hue is not None else np.broadcast_to(base, mask.shape + (3,))) * (1.08 - 0.22 * yy)[..., None]
    rgb = b * (0.42 + 0.78 * diff[..., None]) + hi * spec[..., None] * 0.85
    return np.dstack([np.clip(rgb, 0, 1), np.clip(mask, 0, 1)])


def over(dst, src):
    a = src[..., 3:4]; out = dst.copy(); out[..., :3] = src[..., :3] * a + dst[..., :3] * dst[..., 3:4] * (1 - a)
    out[..., 3:4] = a + dst[..., 3:4] * (1 - a); nz = out[..., 3:4] > 1e-5; out[..., :3] = np.where(nz, out[..., :3] / np.maximum(out[..., 3:4], 1e-5), 0); return out


def outline(mask, px=1.6, color=(0.10, 0.06, 0.03), alpha=0.85):
    d = dilate(mask, px * SS); return np.dstack([np.broadcast_to(np.array(color), mask.shape + (3,)), d * alpha])


def save(arr4x, name):
    os.makedirs(OUT, exist_ok=True)
    im = Image.fromarray((np.clip(arr4x, 0, 1) * 255).astype(np.uint8), "RGBA")
    w, h = im.size; im = im.resize((w // SS * 2 // 2, h // SS * 2 // 2) if False else (w // (SS // 2), h // (SS // 2)), Image.LANCZOS)  # 4배 → 2배
    im.save(os.path.join(OUT, name + ".png")); print("✔", name, im.size)


def empty(w, h): return np.zeros((h * SS, w * SS, 4), np.float32)


# ── 장식 조각(4배 좌표로 그림) ─────────────────────────────────────────────
def stroke_path(d, pts, w0, w1):
    """폭이 w0→w1 로 가늘어지는 획."""
    n = len(pts)
    for i in range(n - 1):
        t = i / max(1, n - 2); w = w0 + (w1 - w0) * t
        d.line([pts[i], pts[i + 1]], fill=255, width=max(1, int(w)))
        r = w / 2; d.ellipse([pts[i][0] - r, pts[i][1] - r, pts[i][0] + r, pts[i][1] + r], fill=255)


def volute(d, cx, cy, r0, a0, turns, direction, w0, w1, k=0.22):
    """소용돌이: 중심 (cx, cy) 로 감겨 들어가는 나선(로그 나선)."""
    pts = []; steps = int(60 * turns)
    for i in range(steps + 1):
        t = i / steps * turns * 2 * math.pi; r = r0 * math.exp(-k * t)
        a = a0 + direction * t; pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    stroke_path(d, pts, w0, w1)
    d.ellipse([pts[-1][0] - w1 * 1.2, pts[-1][1] - w1 * 1.2, pts[-1][0] + w1 * 1.2, pts[-1][1] + w1 * 1.2], fill=255)


def leaf(d, x, y, ang, length, width):
    """뾰족한 잎(물방울 모양)."""
    pts = []
    for i in range(21):
        t = i / 20; w = math.sin(math.pi * t) ** 0.8 * width / 2
        pts.append((t * length, w))
    for i in range(20, -1, -1):
        t = i / 20; w = math.sin(math.pi * t) ** 0.8 * width / 2
        pts.append((t * length, -w))
    ca, sa = math.cos(ang), math.sin(ang)
    d.polygon([(x + px * ca - py * sa, y + px * sa + py * ca) for px, py in pts], fill=255)


def bezier(p0, p1, p2, p3, n=40):
    return [((1 - t) ** 3 * p0[0] + 3 * (1 - t) ** 2 * t * p1[0] + 3 * (1 - t) * t * t * p2[0] + t ** 3 * p3[0],
             (1 - t) ** 3 * p0[1] + 3 * (1 - t) ** 2 * t * p1[1] + 3 * (1 - t) * t * t * p2[1] + t ** 3 * p3[1]) for t in np.linspace(0, 1, n)]


def fleur(d, cx, cy, s, up=True):
    """백합 문장(fleur-de-lis): 가운데 큰 꽃잎 · 양옆으로 휘어 나갔다 말려 내려오는 꽃잎 · 가로 띠 · 아래 작은 세 갈래. 높이 ≈ s."""
    g = -1 if up else 1
    P = lambda x, y: (cx + x * s, cy + g * y * s)
    # 가운데 꽃잎(띠 위 0.02 → 위 0.62)
    leaf(d, P(0, 0.02)[0], P(0, 0.02)[1], -math.pi / 2 if up else math.pi / 2, s * 0.62, s * 0.26)
    for side in (-1, 1):
        pts = bezier(P(side * 0.07, 0.03), P(side * 0.18, 0.42), P(side * 0.52, 0.42), P(side * 0.44, 0.12))
        stroke_path(d, pts, s * 0.15, s * 0.06)
        r = s * 0.05; ex, ey = pts[-1]; d.ellipse([ex - r, ey - r, ex + r, ey + r], fill=255)
        low = bezier(P(side * 0.05, -0.06), P(side * 0.1, -0.2), P(side * 0.22, -0.22), P(side * 0.26, -0.16), 20)
        stroke_path(d, low, s * 0.07, s * 0.03)
    bx0, by = P(-0.24, -0.01); bx1, _ = P(0.24, -0.01)
    d.rounded_rectangle([bx0, by - s * 0.045, bx1, by + s * 0.045], radius=s * 0.03, fill=255)   # 띠
    leaf(d, P(0, -0.05)[0], P(0, -0.05)[1], math.pi / 2 if up else -math.pi / 2, s * 0.24, s * 0.1)


def gem(arr, cx, cy, r, color):
    """보석(4배 좌표): 둥근 컷 + 위쪽 반사."""
    H, W = arr.shape[:2]; yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    dd = np.hypot(xx - cx, yy - cy) / r; m = np.clip((1 - dd) * r * 0.5, 0, 1)
    c = np.array(color); shade = (1.15 - 0.55 * dd)[..., None] * c
    hl = np.clip(1 - np.hypot(xx - (cx - r * 0.35), yy - (cy - r * 0.35)) / (r * 0.35), 0, 1)[..., None]
    rgb = np.clip(shade + hl * 0.9, 0, 1)
    ring = np.clip(1 - np.abs(dd - 1.0) * r * 0.25, 0, 1)
    g = metal(ring * 0 + np.clip((1.18 - dd) * r * 0.5, 0, 1) - m * 0, GOLD, GOLD_HI)   # 금 받침
    arr[:] = over(arr, g)
    arr[:] = over(arr, np.dstack([rgb, m]))


# ── 판(9분할) ──────────────────────────────────────────────────────────
def corner_ornament(d, S, B, scale=1.0):
    """왼쪽 위 모서리 장식(4배): 모서리 보석 자리 둘레 L 브래킷 + 양쪽으로 말려 나가는 소용돌이 + 대각선 잎."""
    s = scale * SS
    o = 10 * s                                   # 바깥 선 위치
    # L 브래킷(굵은 짧은 선)
    stroke_path(d, [(o, o + 40 * s), (o, o + 6 * s)], 4.2 * s, 4.2 * s); stroke_path(d, [(o + 6 * s, o), (o + 40 * s, o)], 4.2 * s, 4.2 * s)
    # 소용돌이 두 개(대각선 대칭)
    volute(d, o + 30 * s, o + 18 * s, 14 * s, math.pi * 0.9, 1.15, 1, 3.4 * s, 1.4 * s)
    volute(d, o + 18 * s, o + 30 * s, 14 * s, -math.pi * 0.4, 1.15, -1, 3.4 * s, 1.4 * s)
    # 대각선 잎 + 작은 점
    leaf(d, o + 14 * s, o + 14 * s, math.pi / 4, 26 * s, 8 * s)
    for t in (52, 64):
        r = 2.2 * s; d.ellipse([o + t * s - r, o - r, o + t * s + r, o + r], fill=255); d.ellipse([o - r, o + t * s - r, o + r, o + t * s + r], fill=255)


def panel():
    W = H = 288 // 2  # 1배 기준 144 → 2배 저장 288
    w4, h4 = W * SS * 1, H * SS * 1
    arr = empty(W, H)
    yy, xx = np.mgrid[0:h4, 0:w4].astype(np.float32)
    # 바탕: 어두운 잉크 + 가장자리 조금 더 어둡게
    e = 10 * SS
    inside = np.clip(np.minimum(np.minimum(xx - e, w4 - 1 - e - xx), np.minimum(yy - e, h4 - 1 - e - yy)) / (2 * SS), 0, 1)
    vig = np.clip(np.minimum(np.minimum(xx, w4 - xx), np.minimum(yy, h4 - yy)) / (40 * SS), 0, 1)
    base = np.array([0.06, 0.05, 0.045]) + np.array([0.035, 0.028, 0.018]) * vig[..., None]
    arr[:] = over(arr, np.dstack([np.broadcast_to(base, (h4, w4, 3)) * 1, inside * 0.80]))
    # 금 이중선
    m = canvas(W, H); d = ImageDraw.Draw(m)
    o1, o2 = 10 * SS, 17 * SS
    d.rectangle([o1, o1, w4 - 1 - o1, h4 - 1 - o1], outline=255, width=int(2.4 * SS))
    d.rectangle([o2, o2, w4 - 1 - o2, h4 - 1 - o2], outline=255, width=int(1.1 * SS))
    for flipx in (False, True):
        for flipy in (False, True):
            c = canvas(W, H); cd = ImageDraw.Draw(c); corner_ornament(cd, W, 48)
            if flipx: c = c.transpose(Image.FLIP_LEFT_RIGHT)
            if flipy: c = c.transpose(Image.FLIP_TOP_BOTTOM)
            m = Image.fromarray(np.maximum(np.asarray(m), np.asarray(c)))
    mask = to_arr(m)
    arr[:] = over(arr, outline(mask, 1.2))
    arr[:] = over(arr, metal(mask, GOLD, GOLD_HI))
    for (cx, cy) in [(o1, o1), (w4 - 1 - o1, o1), (o1, h4 - 1 - o1), (w4 - 1 - o1, h4 - 1 - o1)]:
        gem(arr, cx, cy, 5.5 * SS, (0.55, 0.08, 0.12))
    save(arr, "Panel")


def damask():
    """이음매 없는 다마스크 타일 256(2배) — 아주 옅은 크림 선(알파 낮음, 게임에서 색·알파로 더 줄임)."""
    W = H = 128
    m = canvas(W, H); d = ImageDraw.Draw(m); S4 = W * SS
    for (cx, cy) in [(S4 / 2, S4 / 2), (0, 0), (S4, 0), (0, S4), (S4, S4)]:
        fleur(d, cx, cy + 10 * SS, 30 * SS)
        for k in range(4):
            a = k * math.pi / 2 + math.pi / 4
            volute(d, cx + math.cos(a) * 34 * SS, cy + math.sin(a) * 34 * SS, 12 * SS, a + math.pi, 1.0, 1 if k % 2 else -1, 2.2 * SS, 0.8 * SS)
    for (cx, cy) in [(S4 / 2, 0), (S4 / 2, S4), (0, S4 / 2), (S4, S4 / 2)]:
        r = 4 * SS; d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=255); leaf(d, cx, cy, math.pi / 2, 16 * SS, 6 * SS); leaf(d, cx, cy, -math.pi / 2, 16 * SS, 6 * SS)
    a = to_arr(m)
    arr = np.dstack([np.broadcast_to(np.array([0.95, 0.85, 0.62]), a.shape + (3,)), a * 0.55])
    save(arr, "Damask")


def divider():
    W, H = 320, 28
    m = canvas(W, H); d = ImageDraw.Draw(m); w4, h4 = W * SS, H * SS; cy = h4 / 2
    for side in (-1, 1):
        x0 = w4 / 2 + side * 26 * SS; x1 = w4 / 2 + side * (W / 2 - 8) * SS
        pts = [(x0 + (x1 - x0) * t, cy) for t in np.linspace(0, 1, 40)]
        stroke_path(d, pts, 2.6 * SS, 0.8 * SS)
        volute(d, w4 / 2 + side * 20 * SS, cy - 2 * SS, 8 * SS, math.pi / 2 if side > 0 else math.pi / 2, 1.0, -side, 2.2 * SS, 0.9 * SS)
        r = 1.8 * SS; xe = w4 / 2 + side * (W / 2 - 5) * SS; d.ellipse([xe - r, cy - r, xe + r, cy + r], fill=255)
    fleur(d, w4 / 2, cy + 3 * SS, 18 * SS)
    mask = to_arr(m); arr = empty(W, H)
    arr[:] = over(arr, outline(mask, 1.0)); arr[:] = over(arr, metal(mask, GOLD, GOLD_HI))
    save(arr, "Divider")


# ── 게이지 ───────────────────────────────────────────────────────────────
def bar_frame(name, W, H, ch):
    """가로 9분할(좌우 테두리 BORDER) — 가운데 홈 높이 ch(1배 px), 양끝 마름모 장식은 전체 높이."""
    m = canvas(W, H); d = ImageDraw.Draw(m); w4, h4 = W * SS, H * SS; cy = h4 / 2; hh = ch / 2 * SS
    e = (BORDER[name][0] // 2) * SS * 0.55
    d.rectangle([e, cy - hh - 1.8 * SS, w4 - e, cy - hh], fill=255); d.rectangle([e, cy + hh, w4 - e, cy + hh + 1.8 * SS], fill=255)
    for side in (0, 1):
        x = e if side == 0 else w4 - e; sg = -1 if side == 0 else 1
        dm = H / 2 * SS * 0.92
        d.polygon([(x + sg * dm * 0.9, cy), (x, cy - dm), (x - sg * dm * 0.35, cy), (x, cy + dm)], fill=255)
        r = 1.6 * SS; d.ellipse([x - sg * dm * 0.55 - r, cy - r, x - sg * dm * 0.55 + r, cy + r], fill=255)
    mask = to_arr(m); arr = empty(W, H)
    arr[:] = over(arr, outline(mask, 1.0)); arr[:] = over(arr, metal(mask, GOLD, GOLD_HI, relief=1.6))
    save(arr, name)


def bar_fill():
    W, H = 64, 16; arr = empty(W, H); h4 = H * SS
    y = np.linspace(0, 1, h4)[:, None] * np.ones((1, W * SS))
    v = 0.78 + 0.32 * np.exp(-((y - 0.28) / 0.16) ** 2) - 0.2 * y      # 위쪽 광택 띠
    arr[..., :3] = np.clip(v, 0, 1)[..., None]; arr[..., 3] = 1
    save(arr, "Fill")
    back = empty(W, H); back[..., :3] = np.array([0.04, 0.035, 0.03]) + 0.05 * y[..., None]; back[..., 3] = 0.85
    save(back, "Back")


def medal():
    W = H = 96; m = canvas(W, H); d = ImageDraw.Draw(m); c = W * SS / 2
    R = 44 * SS
    d.ellipse([c - R, c - R, c + R, c + R], outline=255, width=int(4 * SS))
    d.ellipse([c - R * 0.78, c - R * 0.78, c + R * 0.78, c + R * 0.78], outline=255, width=int(1.6 * SS))
    for side in (-1, 1):                                            # 월계관 잎
        for k in range(7):
            a = math.pi / 2 + side * (0.45 + k * 0.33)
            x, y = c + math.cos(a) * R * 0.9, c + math.sin(a) * R * 0.9
            leaf(d, x, y, a + side * math.pi * 0.62, 13 * SS, 5.5 * SS)
    mask = to_arr(m); arr = empty(W, H)
    yy, xx = np.mgrid[0:H * SS, 0:W * SS].astype(np.float32); dd = np.hypot(xx - c, yy - c) / (R * 0.78)
    enamel = np.clip((1 - dd) * 40, 0, 1); col = np.array([0.08, 0.12, 0.26]) * (1.25 - 0.5 * dd)[..., None]
    arr[:] = over(arr, np.dstack([np.clip(col, 0, 1), enamel]))
    arr[:] = over(arr, outline(mask, 1.2)); arr[:] = over(arr, metal(mask, GOLD, GOLD_HI))
    save(arr, "Medal")


# ── 스킬 칸(등급) ────────────────────────────────────────────────────────
def skill_frame(tier):
    W = H = 128; w4 = W * SS; c = w4 / 2
    inner, ring = 44 * SS, 7 * SS          # 창 반폭 44(1배) → 창 88px, 링 두께 7
    base, hi = METALS[tier]
    m = canvas(W, H); d = ImageDraw.Draw(m)
    rr = 10 * SS
    d.rounded_rectangle([c - inner - ring, c - inner - ring, c + inner + ring, c + inner + ring], radius=rr + ring, fill=255)
    d.rounded_rectangle([c - inner, c - inner, c + inner, c + inner], radius=rr, fill=0)
    level = {"Bronze": 0, "Silver": 1, "Gold": 2, "Diamond": 3, "Rainbow": 3}[tier]
    o = inner + ring
    # 모서리 장식: 브론즈 = 징 · 실버 = 잎 · 골드 이상 = 소용돌이 + 잎
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = c + sx * o, c + sy * o
            if level == 0:
                r = 4.5 * SS; d.ellipse([x - r, y - r, x + r, y + r], fill=255)
            else:
                leaf(d, x - sx * 3 * SS, y - sy * 3 * SS, math.atan2(sy, sx), 15 * SS, 6.5 * SS)
            if level >= 2:
                volute(d, x - sx * 16 * SS, y + sy * 4 * SS, 6.5 * SS, math.atan2(-sy, 0) if True else 0, 1.0, sx * sy, 2.6 * SS, 1.0 * SS)
                volute(d, x + sx * 4 * SS, y - sy * 16 * SS, 6.5 * SS, math.atan2(0, -sx), 1.0, -sx * sy, 2.6 * SS, 1.0 * SS)
    if level >= 2:                                            # 위 볏(문장)
        fleur(d, c, c - o - 3 * SS, 16 * SS)
    if level >= 1:                                            # 아래 작은 장식
        r = 3 * SS; d.ellipse([c - r, c + o + 2 * SS - r, c + r, c + o + 2 * SS + r], fill=255)
        for sx in (-1, 1): leaf(d, c + sx * 4 * SS, c + o + 2 * SS, 0 if sx > 0 else math.pi, 13 * SS, 4.5 * SS)
    # 안쪽 가는 선
    d.rounded_rectangle([c - inner + 2.5 * SS, c - inner + 2.5 * SS, c + inner - 2.5 * SS, c + inner - 2.5 * SS], radius=rr - 2 * SS, outline=255, width=int(1.0 * SS))
    mask = to_arr(m); arr = empty(W, H)
    hue = None
    if tier == "Rainbow":
        yy, xx = np.mgrid[0:w4, 0:w4].astype(np.float32); ang = (np.arctan2(yy - c, xx - c) / (2 * math.pi) + 0.25) % 1.0
        hh = ang[..., None] + np.array([0, 2 / 3, 1 / 3]); hue = (np.clip(np.abs((hh % 1.0) * 6 - 3) - 1, 0, 1) * 0.8 + 0.2) * 0.55 + GOLD * 0.45   # 보석 무지개 + 금빛
    if tier == "Diamond":
        yy, xx = np.mgrid[0:w4, 0:w4].astype(np.float32)
        facet = (np.floor((xx + yy) / (9 * SS)) % 2) * 0.12 + (np.floor((xx - yy) / (9 * SS)) % 2) * 0.08
        mask = np.clip(mask - facet * mask * 0.0, 0, 1)
        hue = np.broadcast_to(base, mask.shape + (3,)) * (0.9 + facet[..., None])
    arr[:] = over(arr, outline(mask, 1.4))
    arr[:] = over(arr, metal(mask, base, hi, hue=hue, relief=2.6))
    if tier == "Diamond":
        for sx in (-1, 1):
            for sy in (-1, 1): gem(arr, c + sx * o, c + sy * o, 4.2 * SS, (0.75, 0.95, 1.0))
        gem(arr, c, c - o - 9 * SS, 5 * SS, (0.85, 0.98, 1.0))
    elif tier == "Rainbow":
        cols = [(0.95, 0.2, 0.25), (1.0, 0.6, 0.15), (0.95, 0.9, 0.25), (0.3, 0.85, 0.35), (0.25, 0.5, 1.0), (0.65, 0.35, 0.95)]
        for k, (sx, sy) in enumerate([(-1, -1), (1, -1), (1, 1), (-1, 1)]): gem(arr, c + sx * o, c + sy * o, 4.2 * SS, cols[k])
        gem(arr, c, c - o - 9 * SS, 5 * SS, cols[5])
    elif tier == "Gold":
        gem(arr, c, c - o - 9 * SS, 4.2 * SS, (0.75, 0.1, 0.15))
    save(arr, "Skill_" + tier)


def item_slot():
    W = H = 96; w4 = W * SS; c = w4 / 2; R = 38 * SS
    m = canvas(W, H); d = ImageDraw.Draw(m)
    d.rounded_rectangle([c - R, c - R, c + R, c + R], radius=12 * SS, outline=255, width=int(2.4 * SS))
    d.rounded_rectangle([c - R + 5 * SS, c - R + 5 * SS, c + R - 5 * SS, c + R - 5 * SS], radius=8 * SS, outline=255, width=int(1.0 * SS))
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = c + sx * (R - 2 * SS), c + sy * (R - 2 * SS)
            leaf(d, x, y, math.atan2(sy, sx), 11 * SS, 4.5 * SS)
    mask = to_arr(m); arr = empty(W, H)
    yy, xx = np.mgrid[0:w4, 0:w4].astype(np.float32)
    q = np.maximum(np.abs(xx - c), np.abs(yy - c)); fill = np.clip((R - 2 * SS - q) / SS, 0, 1)
    col = np.array([0.06, 0.05, 0.045]) + 0.05 * (1 - np.clip(np.hypot(xx - c, yy - c) / R, 0, 1))[..., None]
    arr[:] = over(arr, np.dstack([np.clip(col, 0, 1), fill * 0.82]))
    arr[:] = over(arr, outline(mask, 1.0)); arr[:] = over(arr, metal(mask, GOLD, GOLD_HI))
    save(arr, "ItemSlot")
    # 단축키 방패
    W2 = 40; m = canvas(W2, W2); d = ImageDraw.Draw(m); s = W2 * SS
    shield = [(s * 0.14, s * 0.12), (s * 0.86, s * 0.12), (s * 0.86, s * 0.5), (s * 0.5, s * 0.92), (s * 0.14, s * 0.5)]
    d.polygon(shield, fill=255); inner_ = canvas(W2, W2); di = ImageDraw.Draw(inner_)
    di.polygon([(x * 0.84 + s * 0.08, y * 0.84 + s * 0.06) for x, y in shield], fill=255)
    ring_ = np.clip(to_arr(m) - to_arr(inner_), 0, 1); body = to_arr(inner_)
    arr = empty(W2, W2); arr[:] = over(arr, np.dstack([np.broadcast_to(np.array([0.30, 0.06, 0.08]), body.shape + (3,)), body * 0.95]))
    arr[:] = over(arr, outline(ring_, 0.8)); arr[:] = over(arr, metal(ring_, GOLD, GOLD_HI, relief=1.2))
    save(arr, "KeyBadge")


def main():
    panel(); damask(); divider()
    bar_frame("BarFrame", 160, 34, 18); bar_frame("BarFrameThin", 160, 22, 10); bar_fill()
    medal(); item_slot()
    for t in METALS: skill_frame(t)
    preview()


def preview():
    """미리보기: 밝은(풀) · 어두운 바탕 두 줄씩 → previews/hud_art.png"""
    rows = [["Panel", "Medal", "ItemSlot", "KeyBadge"], ["Skill_" + t for t in METALS], ["Divider", "BarFrame", "BarFrameThin"]]
    W = 1500; blocks = []
    for bg in [(120, 150, 110), (32, 30, 34)]:
        for r in rows:
            ims = [Image.open(os.path.join(OUT, n + ".png")) for n in r]; h = max(i.height for i in ims) + 20
            b = Image.new("RGB", (W, h), bg); x = 16
            for im in ims: b.paste(im, (x, (h - im.height) // 2), im); x += im.width + 24
            blocks.append(b)
    pv = Image.new("RGB", (W, sum(b.height for b in blocks))); y = 0
    for b in blocks: pv.paste(b, (0, y)); y += b.height
    pv.save(os.path.join(ROOT, "previews", "hud_art.png")); print("✔ previews/hud_art.png")


if __name__ == "__main__":
    main()
