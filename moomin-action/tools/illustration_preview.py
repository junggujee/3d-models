"""스킬 일러스트 v3 시제품(흑백 먹선풍): 인물 실루엣 + 마른 붓결 빛 획 + 먹 얼룩 바탕 + 흰 먹 튀김 + 하프톤 + 비네트, 속성색은 아주 조금.
(C# UI/SkillIllustration.cs 와 같은 알고리즘 — 한쪽을 바꾸면 다른 쪽도)"""
import math, random, numpy as np
from PIL import Image
W, H = 384, 200; ASP = W / H

def w32(a): return ((a + 2 ** 31) % 2 ** 32) - 2 ** 31
def hash2(x, y):
    """SkillPanelArt.Hash 와 같은 정수 해시(0..1)."""
    x = np.asarray(x, np.int64); y = np.asarray(y, np.int64)
    h = w32(x * 374761393 + y * 668265263); h = w32((h ^ (h >> 13)) * 1274126177); return ((h ^ (h >> 16)) & 0xffff) / 65535.0
def noise(x, y):
    xi = np.floor(x).astype(np.int64); yi = np.floor(y).astype(np.int64); tx = x - xi; ty = y - yi; tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty)
    a = hash2(xi, yi) + (hash2(xi + 1, yi) - hash2(xi, yi)) * tx; b = hash2(xi, yi + 1) + (hash2(xi + 1, yi + 1) - hash2(xi, yi + 1)) * tx
    return a + (b - a) * ty

def capsule(X, Y, a, b, r):
    pax, pay = X - a[0], Y - a[1]; bax, bay = b[0] - a[0], b[1] - a[1]
    h = np.clip((pax * bax + pay * bay) / max(1e-9, bax * bax + bay * bay), 0, 1)
    return np.hypot(pax - bax * h, pay - bay * h) - r

def prop_dist(X, Y, prop, fw, bw, wa, s):
    """무기 모양 SDF — C# SkillIllustration.PropDist 와 같은 도형(0 검 · 1 베개 방패 · 2 회전 쌍검)."""
    dx, dy = math.cos(wa), math.sin(wa); nx, ny = -dy, dx
    if prop == 1:
        c = (fw[0] + dx * .05 * s, fw[1] + dy * .05 * s)
        a = np.hypot(X - (c[0] + nx * .055 * s), Y - (c[1] + ny * .055 * s)) - .07 * s; b = np.hypot(X - (c[0] - nx * .055 * s), Y - (c[1] - ny * .055 * s)) - .07 * s
        return np.minimum(a, b)
    if prop == 2:
        d = np.full_like(X, 9.0)
        for h, sg in ((fw, 1), (bw, -1)):
            c = (h[0] + dx * .04 * s, h[1] + dy * .04 * s)
            for k in (-1, 1):
                m1 = (c[0] + nx * .09 * k * s + dx * .03 * sg * k * s, c[1] + ny * .09 * k * s + dy * .03 * sg * k * s); t1 = (c[0] + nx * .17 * k * s + dx * .09 * sg * k * s, c[1] + ny * .17 * k * s + dy * .09 * sg * k * s)
                d = np.minimum(d, capsule(X, Y, c, m1, .011 * s)); d = np.minimum(d, capsule(X, Y, m1, t1, .006 * s))
            d = np.minimum(d, np.hypot(X - c[0], Y - c[1]) - .016 * s)
        return d
    if prop == 3:   # 레이저 블레이더: 고리 + 양쪽 긴 광선
        a = (fw[0] + dx * .5 * s, fw[1] + dy * .5 * s); b = (fw[0] - dx * .38 * s, fw[1] - dy * .38 * s)
        return np.minimum(capsule(X, Y, b, a, .009 * s), np.abs(np.hypot(X - fw[0], Y - fw[1]) - .03 * s) - .007 * s)
    if prop == 4:   # 고순신 장검: 긴 날 + 코등이 + 손잡이
        tp = (fw[0] + dx * .5 * s, fw[1] + dy * .5 * s); g = (fw[0] + dx * .03 * s, fw[1] + dy * .03 * s)
        d = capsule(X, Y, fw, tp, .009 * s); d = np.minimum(d, capsule(X, Y, (g[0] - nx * .025 * s, g[1] - ny * .025 * s), (g[0] + nx * .025 * s, g[1] + ny * .025 * s), .006 * s))
        return np.minimum(d, capsule(X, Y, fw, (fw[0] - dx * .07 * s, fw[1] - dy * .07 * s), .007 * s))
    if prop == 5:   # 고순신 각궁: 휜 활대(끝 젖힘) + 뒷손까지 당긴 시위 + 메긴 화살
        def bow(k):
            e = .06 * (abs(k) - .85) / .15 if abs(k) > .85 else 0.0
            return (fw[0] + nx * .19 * k * s - dx * .05 * k * k * s + dx * e * s, fw[1] + ny * .19 * k * s - dy * .05 * k * k * s + dy * e * s)
        d = np.full_like(X, 9.0)
        for sg in (-1, 1):
            prev = fw
            for j in range(1, 9): q = bow(sg * j / 8); d = np.minimum(d, capsule(X, Y, prev, q, .007 * s)); prev = q
        t0, t1 = bow(-1), bow(1); d = np.minimum(d, capsule(X, Y, t0, bw, .0025 * s)); d = np.minimum(d, capsule(X, Y, bw, t1, .0025 * s))
        return np.minimum(d, capsule(X, Y, bw, (fw[0] + dx * .12 * s, fw[1] + dy * .12 * s), .0035 * s))
    wt = (fw[0] + dx * 0.34 * s, fw[1] + dy * 0.34 * s); return capsule(X, Y, fw, wt, 0.008 * s)

def general_head(X, Y, c):
    """고순신 머리 SDF(C# SkillIllustration.GeneralHead 와 같음): 둥근 고래 머리 · 주둥이 · 투구 · 차양 · 상모. 돌려줌: (거리, 밝은 곳 = 고래 눈 · 투구 금살)."""
    d = ell(X, Y, c, .085, .068); d = np.minimum(d, ell(X, Y, (c[0] + .075, c[1] - .02), .052, .034))
    dome = np.maximum(ell(X, Y, (c[0], c[1] + .035), .09, .07), (c[1] + .034) - Y); d = np.minimum(d, dome)
    d = np.minimum(d, capsule(X, Y, (c[0] - .1, c[1] + .034), (c[0] + .125, c[1] + .028), .006))
    for k in range(-3, 4): d = np.minimum(d, capsule(X, Y, (c[0], c[1] + .1), (c[0] - .03 + k * .03, c[1] + .16 - abs(k) * .022), .009))
    eye = np.hypot(X - c[0] - .045, Y - c[1] - .008) - .009
    rib = (dome < -.004) & ((np.abs(X - c[0]) < .0045) | (np.abs(X - c[0] - .045) < .004) | (np.abs(X - c[0] + .045) < .004))
    return d, (eye < 0) | rib

def hr(i):
    """고정 난수(C# SkillIllustration.Hr 와 같은 식)."""
    v = math.sin(i * 12.9898) * 43758.5453; return v - math.floor(v)

# ── 황제오리(천상국 뇌황) — C# SkillIllustration.EmperorScene / EmperorFigure 와 같음
def zig(stroke, x0, y0, x1, y1, n, amp, w, l, ac, seed):
    """번개 줄기(C# Zig): n 마디, 마디마다 Hr 로 옆으로 꺾음. 굵은 빛 + 가는 흰 심."""
    dx, dy = x1 - x0, y1 - y0; L = max(1e-5, math.hypot(dx, dy)); nx, ny = -dy / L, dx / L; px, py = x0, y0
    for k in range(1, n + 1):
        t = k / n; o = 0.0 if k == n else (hr(seed + k * 7) - .5) * 2 * amp; qx, qy = x0 + dx * t + nx * o, y0 + dy * t + ny * o
        stroke((px, py), (qx, qy), w, l, ac, taper=False); stroke((px, py), (qx, qy), w * .35, 1, 0, taper=False); px, py = qx, qy

def emp_scene(sid, fx, stroke, arc, ASP):
    """황제오리 기술 장면 → 자세 (ox, 기울기, 앞날개 각, 창 각)."""
    Z = lambda *a: zig(stroke, *a)
    if sid == "EMP_THRUST":
        Z(fx + .45, .52, ASP + .05, .55, 9, .05, .028, 1, .4, 11)
        for k in range(4): Z(fx + .7 + k * .22, .54, fx + .8 + k * .24, .54 + (.22 if k % 2 == 0 else -.2), 4, .03, .008, .85, 0, 30 + k * 9)
        for k in range(16): y = .2 + .6 * hr(k + 70); x0 = fx * hr(k + 90); stroke((x0, y), (x0 - .2 - .3 * hr(k + 110), y), .003, .45, 0)
        return (fx, 14, -2, 2)
    if sid == "EMP_SWEEP":
        arc((fx + .1, .45), .95, .32, 160, -30, .035, 1, .3, n=30); arc((fx + .1, .43), .8, .25, 150, -20, .012, .85, 0, n=26)
        for k in range(7):
            a = math.radians(150 - 170 * k / 6); x0, y0 = fx + .1 + math.cos(a) * .95, .45 + math.sin(a) * .32; Z(x0, y0, x0 + .06, y0 + .16 * (hr(k + 3) - .3), 3, .025, .006, .9, 0, 50 + k * 5)
        return (fx, -4, 25, -15)
    if sid == "EMP_HAMMER":
        cx = fx + .5
        for k in range(12):
            a = math.radians(20 + 140 * hr(k + 200)); l = .25 + .4 * hr(k + 220)
            Z(cx, .05, cx + math.cos(a) * l * 1.4, .05 + math.sin(a) * l, 4, .03, .007 + .01 * hr(k + 240), .95, 1 if hr(k) > .6 else 0, 260 + k * 11)
        for k in range(3): arc((cx, .05), .3 + k * .2, .05 + k * .025, 0, 180, .01, .8, .35, n=22)
        return (fx, 12, -35, -60)
    if sid == "EMP_BOLT":
        for k in (-1, 0, 1): Z(fx + .42, .66, ASP + .05, .66 + k * .24, 8, .04, .016, 1, .4 if k == 0 else 0, 300 + k * 17)
        for k in range(10): a = math.radians(-40 + 80 * hr(k + 320)); stroke((fx + .42, .66), (fx + .42 + math.cos(a) * .12, .66 + math.sin(a) * .1), .005, .9, 0)
        return (fx, 4, 18, 32)
    if sid == "EMP_STORM":
        for k in range(4): arc((fx, .4 + k * .06), .45 + k * .14, .12 + k * .04, k * 50, k * 50 + 320, .014, .9, .4 if k == 0 else 0, n=32)
        for k in range(8):
            a = math.radians(k * 45); x0, y0 = fx + math.cos(a) * (.5 + .2 * hr(k + 400)), .45 + math.sin(a) * .18; Z(x0, y0, x0 + .05, y0 + .18, 3, .03, .006, .9, 0, 410 + k * 3)
        for k in range(4): arc((fx, .05), .3 + k * .16, .03 + k * .015, 0, 360, .006, .6, 0, n=30)
        return (fx, 0, 0, 0)
    if sid == "EMP_SMITE":
        Z(fx + .2, 1.05, fx + .12, .86, 4, .03, .02, 1, .3, 500)
        Z(fx + .75, 1.05, fx + .85, .04, 10, .07, .04, 1, .5, 520); Z(fx + 1.2, 1.05, fx + 1.25, .3, 7, .05, .016, .85, 0, 540)
        for k in range(5): arc((fx + .3 + k * .3, 1.0), .2, .06, 180, 360, .02, .5, 0, n=16)
        for k in range(3): arc((fx + .85, .04), .2 + k * .14, .04 + k * .02, 0, 180, .009, .8, .4, n=20)
        return (fx, -6, 78, 88)
    if sid == "EMP_SCEPTER":
        for k in range(3): arc((fx + .25, .5), .3 + k * .05, .38 + k * .05, -70, 70, .014 - k * .003, .9, .4 if k == 0 else 0, n=20)
        Z(fx + .35, .52, ASP + .1, .55, 7, .04, .02, 1, .3, 600)
        return (fx, 20, 0, 2)
    if sid == "EMP_ORIBEON":
        for k in range(7): arc((fx + .05 + k * .26, .98 + .03 * hr(k + 900)), .2, .08, 180, 360, .03, .55, 0, n=16)
        for k in range(7): x0 = fx + .3 + k * .2; Z(x0, .94, x0 + .06 * (hr(k + 910) - .5), .05, 8, .05, .01 + .016 * hr(k + 920), 1, .4 if k % 3 == 0 else 0, 930 + k * 13)
        cx = fx + .95; stroke((cx - .55, .05), (cx + .55, .05), .012, .9, .4); stroke((cx, .01), (cx, .14), .012, .9, .4)
        for k in range(5):
            a0, a1 = math.radians(90 + k * 144), math.radians(90 + (k + 1) * 144); stroke((cx + math.cos(a0) * .42, .07 + math.sin(a0) * .06), (cx + math.cos(a1) * .42, .07 + math.sin(a1) * .06), .006, .8, 0); stroke((cx, .07), (cx + math.cos(a0) * .42, .07 + math.sin(a0) * .06), .004, .7, 0)
        return (fx, 10, -30, -55)
    if sid == "EMP_KIRUK":   # 사용자 구상안 그림 2: 먹구름 속 후광 고리 · 햇살 · 번개 기둥 — 빛나는 거대 황제가 삼지창을 겨눔, 오른쪽 아래 민미
        ox, cy = fx + .2, .62
        for k in range(8): arc((fx - .45 + k * .3, .98 + .04 * hr(k + 940)), .24, .09, 180, 360, .035, .5, 0, n=16)
        for k in range(4):
            y = .45 + .12 * k; arc((fx - .55 + (k % 2) * .1, y), .16, .07, 0, 360, .025, .45, 0, n=14); arc((fx + 1.55 - (k % 2) * .1, y), .16, .07, 0, 360, .025, .45, 0, n=14)
        arc((ox, cy + .18), .56, .12, 0, 360, .02, 1, .4, n=44); arc((ox, cy + .18), .64, .15, 0, 360, .008, .8, 0, n=44)
        for k in range(13): x1 = ox - .9 + 1.8 * k / 12; stroke((ox + (x1 - ox) * .15, cy + .15), (x1, .02), .004 + .01 * hr(k + 945), .55, 0)
        for k in range(4):
            x0 = fx - .45 + k * .22 if k < 2 else fx + 1.25 + (k - 2) * .22; Z(x0, 1.0, x0 + .05 * (hr(k + 950) - .5), .02, 9, .05, .012 + .01 * hr(k + 960), 1, .4 if k % 2 == 0 else 0, 970 + k * 11)
        mx, my = ox + .8, .07; arc((mx, my), .05, .045, 0, 360, .014, .85, 0, n=20)
        for k in range(10):
            a = math.radians(k * 36 + 10); stroke((mx + math.cos(a) * .07, my + math.sin(a) * .06), (mx + math.cos(a) * .15, my + math.sin(a) * .12), .005, .9, 0)
        return (ox, 0, -20, -35, 1.4, -.08, True)
    for k in range(3): arc((fx - .02, .62), .22 + k * .1, .22 + k * .1, 0, 360, .008, .8, .4, n=30)   # EMP_JUDGMENT
    for k in range(7):
        x0 = fx + .4 + k * .2; Z(x0, 1.05, x0 + .05 * (hr(k + 700) - .5), .04 + .1 * hr(k + 720), 8, .05, .012 + .02 * hr(k + 740), 1, 1 if hr(k) > .5 else 0, 760 + k * 13)
    for k in range(14): x0 = fx - .5 + 2 * hr(k + 800); stroke((x0, .03), (x0 + .1 * (hr(k + 820) - .5), .03 + .06 * hr(k + 840)), .006, .7, 0)
    return (fx, -10, 96, 92)

def emperor(X, Y, pose):
    """황제오리 실루엣 SDF → (몸 거리, 밝은 곳(관 · 눈), 흰 털, 창 거리, 관, 눈). pose[4] 크기 · pose[5] 위로 · pose[6] 빛나는 모습(C# EmpPose.s/oy/radiant)."""
    ox, lean, fa, wa = pose[0], math.radians(pose[1]), math.radians(pose[2]), math.radians(pose[3])
    sc, oy = (pose[4], pose[5]) if len(pose) > 4 else (1.0, 0.0)
    X, Y = ox + (X - ox) / sc, (Y - oy) / sc
    up = (math.sin(lean), math.cos(lean)); body = (ox, .3); head = (body[0] + up[0] * .21 + .03, body[1] + up[1] * .21); sh = (body[0] + up[0] * .07 + .06, body[1] + up[1] * .07)
    hand = (sh[0] + math.cos(fa) * .15, sh[1] + math.sin(fa) * .15); dx, dy = math.cos(wa), math.sin(wa); nx, ny = -dy, dx
    tip = (hand[0] + dx * .36, hand[1] + dy * .36); butt = (hand[0] - dx * .2, hand[1] - dy * .2)
    d = ell(X, Y, body, .17, .155, lean); d = np.minimum(d, np.hypot(X - head[0], Y - head[1]) - .1); d = np.minimum(d, ell(X, Y, (head[0] + .11, head[1] - .02), .06, .024, -.1))
    robe = np.minimum(capsule(X, Y, (body[0] - .06, body[1] + .1), (body[0] - .3, .03), .07), ell(X, Y, (body[0] - .2, .06), .18, .055)); d = np.minimum(d, robe)
    d = np.minimum(d, capsule(X, Y, sh, hand, .03)); d = np.minimum(d, ell(X, Y, (body[0] + .05, .02), .07, .02))
    cb = (head[0], head[1] + .085); crown = np.maximum(np.abs(X - cb[0]) - .065, np.abs(Y - cb[1] - .02) - .025)
    for k in (-1, 0, 1): crown = np.minimum(crown, capsule(X, Y, (cb[0] + k * .045, cb[1] + .04), (cb[0] + k * .055, cb[1] + .085 - abs(k) * .02), .008))
    crown = np.minimum(crown, np.hypot(X - cb[0], Y - cb[1] - .1) - .016); d = np.minimum(d, crown)
    eye = np.hypot(X - head[0] - .045, Y - head[1] - .02) - .011
    fur = (np.abs(robe) < .008) & (Y < .1)
    spear = capsule(X, Y, butt, tip, .007)
    for k in (-1, 0, 1):
        b0 = (tip[0] + nx * k * .035, tip[1] + ny * k * .035); ln = .1 if k == 0 else .07; b1 = (b0[0] + dx * ln + nx * k * .012, b0[1] + dy * ln + ny * k * .012)
        spear = np.minimum(spear, capsule(X, Y, b0, b1, .006))
    spear = np.minimum(spear, capsule(X, Y, (tip[0] - nx * .04, tip[1] - ny * .04), (tip[0] + nx * .04, tip[1] + ny * .04), .006))
    return d * sc, (crown < 0) | (eye < 0), fur & (d < .004), spear * sc, crown < 0, eye < 0

def gen_scene(sid, fx, stroke, arc, ASP):
    """고순신 기술 장면(C# SkillIllustration.GeneralScene 과 같음) → (자세, 소품 4 장검 · 5 각궁)."""
    D = math.radians
    if sid == "GOSUN_CRANE":
        for k in range(3): arc((fx + .35 + k * .08, .45 - k * .04), .85 - k * .12, .5 - k * .07, 205 - k * 12, 55 + k * 10, .035 - k * .008, 1, .3 if k == 0 else 0, n=26)
        for k in range(18):
            a = D(60 + 140 * k / 17); x0, y0 = fx + .35 + math.cos(a) * .82, .45 + math.sin(a) * .5; stroke((x0, y0), (x0 + math.cos(a) * .09, y0 + math.sin(a) * .07 - .02), .006, .8, 1 if hr(k) > .6 else 0)
        return (10, 60, 200, -60, -120, 40), 4
    if sid == "GOSUN_SWEEP":
        arc((fx, .42), .95, .2, 0, 360, .03, 1, .3, n=40); arc((fx, .4), .78, .15, 20, 340, .012, .85, 0, n=36)
        for k in range(24):
            a = D(k * 15); x0, y0 = fx + math.cos(a) * .95, .42 + math.sin(a) * .2; stroke((x0, y0), (x0 - math.sin(a) * .12, y0 + math.cos(a) * .03), .005, .75)
        for k in range(16): x0 = fx - .8 + 1.6 * hr(k + 40); stroke((x0, .04), (x0 + .05, .04 + .08 * hr(k + 70)), .008, .6)
        return (0, 0, 180, -70, -110, 0), 4
    if sid == "GOSUN_CLEAVE":
        stroke((fx + .42, 1.05), (fx + .42, .03), .045, 1, .3, taper=False); stroke((fx + .42, 1.05), (fx + .42, .03), .015, 1, 0, taper=False)
        for k in range(24):
            a = D(15 + 150 * hr(k + 3)); l = .2 + .5 * hr(k + 9); stroke((fx + .42, .04), (fx + .42 + math.cos(a) * l * 1.4, .04 + math.sin(a) * l * .6), .008 + .02 * hr(k + 5), .9, 1 if hr(k) > .6 else 0)
        for k in range(3): arc((fx + .42, .04), .3 + k * .2, .04 + k * .02, 0, 180, .009, .75, .3, n=22)
        return (12, -40, -60, -65, -115, -75), 4
    if sid == "GOSUN_RUSH":
        for k in range(34):
            y = .06 + .88 * hr(k + 11); x0 = fx * hr(k + 50); stroke((x0, y), (x0 - .3 - .5 * hr(k + 90), y), .002 + .01 * hr(k + 30), .3 + .6 * hr(k + 60), 1 if hr(k) > .75 else 0)
        stroke((fx + .3, .5), (ASP + .1, .53), .03, 1, .2)
        return (45, -5, 160, -20, -170, 2), 4
    if sid == "GOSUN_ARROW":
        for k in (-1, 0, 1):
            y0, y1 = .6, .6 + k * .2; stroke((fx + .28, y0), (ASP + .05, y1), .012, 1, .4 if k == 0 else 0, taper=False)
            hx, hy = fx + .28 + (ASP - fx - .23) * .7, y0 + (y1 - y0) * .7
            stroke((hx - .05, hy + .03), (hx + .02, hy + (y1 - y0) * .03), .007, 1, 0, taper=False); stroke((hx - .05, hy - .03), (hx + .02, hy + (y1 - y0) * .03), .007, 1, 0, taper=False)
            for j in range(6):
                t = .1 + .12 * j; stroke((fx + .28 + (ASP - fx - .23) * t, y0 + (y1 - y0) * t + .02 * (hr(j + k * 7 + 20) - .5)), (fx + .2 + (ASP - fx - .23) * t, y0 + (y1 - y0) * t), .003, .6)
        return (5, 0, 180, -60, -120, 0), 5
    if sid == "GOSUN_RAIN":
        for k in range(4):
            px, py = fx + .22, .7
            for j in range(1, 13):
                u = j / 12; nx, ny = fx + .22 + (.9 + .1 * k) * u, .7 + math.sin(u * math.pi) * .28 - .15 * u; stroke((px, py), (nx, ny), .004, .7, 0, taper=False); px, py = nx, ny
        for k in range(30): x0, y0 = fx + .6 + .9 * hr(k + 100), .25 + .7 * hr(k + 140); stroke((x0, y0), (x0 + .05, y0 - .16), .006, .9, 1 if hr(k) > .7 else 0)
        arc((fx + 1.05, .07), .42, .05, 0, 360, .01, .8, .4, n=30)
        return (-5, 55, 215, -60, -120, 55), 5
    if sid == "GOSUN_WING":
        for k in range(16):
            a = D(k * 22.5); stroke((fx + .1 + math.cos(a) * .3, .5 + math.sin(a) * .22), (fx + .1 + math.cos(a) * .62, .5 + math.sin(a) * .45), .007, 1, .5 if k % 4 == 0 else 0, taper=False)
        arc((fx + .1, .5), .8, .55, 100, 15, .02, .8, .3, n=22); arc((fx + .1, .5), .8, .55, 165, 260, .02, .8, .3, n=22)
        return (0, 40, 220, -60, -120, 40), 5
    if sid == "GOSUN_WHIRL":
        for k in range(6): arc((fx + .1, .12), .25 + k * .14, .04 + k * .025, k * 40, k * 40 + 300, .012, .85, .4, n=26)
        for k in range(5):
            x0 = fx - .55 + k * .3 + (.3 if k >= 2 else 0)
            for j in range(4): stroke((x0 + .02 * (j - 1.5), .1), (x0 + .03 * (j - 1.5), .55 + .3 * hr(k * 4 + j)), .01 + .01 * hr(k + j + 200), .85, 1 if j == 1 else 0, taper=False)
        return (0, 30, 150, -70, -110, 20), 4
    if sid == "GOSUN_COUNTER":
        for k in range(3): arc((fx + .2, .5), .32 + k * .05, .38 + k * .05, -70, 70, .014 - k * .003, .9, .4 if k == 0 else 0, n=20)
        for k in range(6):
            a = D(-55 + 22 * k); x0, y0 = fx + .2 + math.cos(a) * .32, .5 + math.sin(a) * .38; stroke((x0, y0), (x0 + .06, y0 + .02), .006, .8)
        stroke((fx + .3, .52), (ASP + .1, .55), .028, 1, .2)
        for k in range(14):
            a = D(-60 + 120 * hr(k + 500)); stroke((fx + .55, .53), (fx + .55 + math.cos(a) * (.1 + .2 * hr(k + 520)), .53 + math.sin(a) * (.1 + .2 * hr(k + 540))), .006, .85, 1 if hr(k) > .6 else 0)
        return (30, 5, 190, -30, -150, 2), 4
    for k in range(14): x0 = fx - .2 + .7 * hr(k + 300); stroke((x0, 1.05), (x0 + .12, .62 + .1 * hr(k + 330)), .003 + .005 * hr(k + 360), .7)
    for k in range(28):
        a = D(10 + 160 * hr(k + 400)); l = .25 + .6 * hr(k + 430); stroke((fx + .45, .04), (fx + .45 + math.cos(a) * l * 1.5, .04 + math.sin(a) * l * .8), .01 + .025 * hr(k + 460), 1, 1 if hr(k) > .55 else 0)
    for k in range(4): arc((fx + .45, .04), .35 + k * .2, .05 + k * .025, 0, 180, .01, .8, .4, n=24)
    return (40, 100, 70, -30, -150, -60), 4

def figure(X, Y, pose, ox, s, prop=0, general=False):
    """실루엣 SDF. 좌표: x 0..ASP, y 0(아래)..1(위). pose = (몸 기울기, 앞팔 각도, 뒷팔 각도, 앞다리, 뒷다리, 무기 각도)"""
    lean, fa, ba, fl, bl, wa = [math.radians(v) for v in pose]
    hip = (ox, 0.30 * s + 0.05); up = (math.sin(lean), math.cos(lean))
    chest = (hip[0] + up[0] * 0.22 * s, hip[1] + up[1] * 0.22 * s); head = (chest[0] + up[0] * 0.09 * s, chest[1] + up[1] * 0.09 * s)
    def limb(o, ang, l1, l2, bend):
        e = (o[0] + math.cos(ang) * l1 * s, o[1] + math.sin(ang) * l1 * s); w = (e[0] + math.cos(ang + bend) * l2 * s, e[1] + math.sin(ang + bend) * l2 * s); return e, w
    fe, fw = limb(chest, fa, 0.12, 0.11, -0.3); be, bw = limb(chest, ba, 0.11, 0.1, 0.4)
    fk, ff = limb(hip, fl, 0.15, 0.15, -0.5); bk, bf = limb(hip, bl, 0.15, 0.15, 0.6)
    d = np.hypot(X - head[0], Y - head[1]) - 0.05 * s
    if general:   # 고순신: 크고 둥근 고래 머리 + 투구
        head = (chest[0] + up[0] * 0.12 * s, chest[1] + up[1] * 0.12 * s); d, figure.bright = general_head(X, Y, head)
    for a, b, r in ((hip, chest, 0.05), (chest, fe, 0.022), (fe, fw, 0.02), (chest, be, 0.022), (be, bw, 0.02), (hip, fk, 0.03), (fk, ff, 0.026), (hip, bk, 0.03), (bk, bf, 0.026)):
        d = np.minimum(d, capsule(X, Y, a, b, r * s))
    # 망토(뒤로 펄럭이는 삼각형 근사: 굵어지는 캡슐 2개)
    cape = (chest[0] - 0.18 * s, chest[1] - 0.12 * s); d = np.minimum(d, capsule(X, Y, chest, cape, 0.045 * s))
    wt = (fw[0] + math.cos(wa) * 0.34 * s, fw[1] + math.sin(wa) * 0.34 * s)
    return d, prop_dist(X, Y, prop, fw, bw, wa, s), wt

def ell(X, Y, c, rx, ry, rot=0.0):
    """회전한 타원 SDF(근사)."""
    ca, sa = math.cos(rot), math.sin(rot); dx, dy = X - c[0], Y - c[1]; u = dx * ca + dy * sa; v = -dx * sa + dy * ca
    return (np.hypot(u / rx, v / ry) - 1) * min(rx, ry)

def whale(X, Y, c, s, tilt, jaw=0.0, curl=0.0):
    """고래고래 옆모습 실루엣 SDF(오른쪽을 봄). c = 몸 중심, s = 크기, tilt = 기울기(도, + = 주둥이가 위), jaw = 입 벌림(라디안), curl = 꼬리 휨(+ 위).
    반환: (sdf, 주둥이 끝, 숨구멍, 지느러미 위치)"""
    t = math.radians(tilt); ct, st = math.cos(t), math.sin(t)
    P = lambda x, y: (c[0] + (x * ct - y * st) * s, c[1] + (x * st + y * ct) * s)
    d = ell(X, Y, P(0, 0), .32 * s, .13 * s, t)                                            # 몸
    d = np.minimum(d, ell(X, Y, P(.2, .03), .14 * s, .12 * s, t))                           # 볼록한 이마
    d = np.minimum(d, ell(X, Y, P(.37, -.005), .13 * s, .035 * s, t + jaw * .5))           # 위 주둥이
    d = np.minimum(d, ell(X, Y, P(.33, -.05), .11 * s, .028 * s, t - jaw))                 # 아래턱
    d = np.minimum(d, ell(X, Y, P(.02, .14), .05 * s, .07 * s, t - .5))                    # 등지느러미
    d = np.minimum(d, ell(X, Y, P(.14, -.12), .08 * s, .028 * s, t - .6))                  # 가슴지느러미
    pts = [P(-.22 - .34 * k / 8, curl * .18 * (k / 8) ** 2) for k in range(9)]
    for k in range(8): d = np.minimum(d, capsule(X, Y, pts[k], pts[k + 1], (.1 - .075 * k / 8) * s))   # 가늘어지는 꼬리
    end = pts[-1]; ft = t + math.atan2(curl * .36, -.34)
    for sg in (1, -1): d = np.minimum(d, ell(X, Y, (end[0] - .03 * s, end[1] + sg * .05 * s), .09 * s, .025 * s, ft + sg * 1.0))   # 갈라진 꼬리 지느러미
    return d, P(.5, -.02), P(.16, .15), P(.14, -.12)

def smin(a, b, k=40.0):
    h = np.clip(0.5 + 0.5 * (b - a) * k, 0, 1); return b * (1 - h) + a * h - h * (1 - h) / k

def boxd(u, v, hx, hy):
    qx, qy = np.abs(u) - hx, np.abs(v) - hy; return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0)

def cube(X, Y, c, s, sx, sy, tilt, kind):
    """일반 몬스터 실루엣 SDF(C# SkillIllustration.CubeSdf 와 같음). kind = "slime"(핑크큐브: 혹 3×3 이 뭉친 네모) | "block"(그린볼런: 계단 모서리 + 가운데 구멍 + 오른쪽 톱니).
    sx·sy = 늘어남(1 이 기본), tilt = 기울기(도, + 반시계). 반환: (sdf, 얼굴 좌표 함수 P(lx, ly))."""
    t = math.radians(tilt); ct, st = math.cos(t), math.sin(t); dx, dy = X - c[0], Y - c[1]
    u = (dx * ct + dy * st) / (s * sx); v = (-dx * st + dy * ct) / (s * sy); k = s * min(sx, sy)
    P = lambda lx, ly: (c[0] + (lx * sx * ct - ly * sy * st) * s, c[1] + (lx * sx * st + ly * sy * ct) * s)
    if kind == "seal":   # 하프물범 옆모습(C# CubeSdf seal 과 같음)
        d = (np.hypot(u / .3, (v + .02) / .19) - 1) * .19
        d = np.minimum(d, (np.hypot((u - .08) / .09, (v + .2) / .035) - 1) * .035); d = np.minimum(d, (np.hypot((u + .32) / .08, (v + .08) / .03) - 1) * .03)
        return d * k, P
    if kind == "slime":
        d = None
        for i in (-1, 0, 1):
            for j in (-1, 0, 1):
                e = np.hypot(u - i * .13, v - j * .13) - .085; d = e if d is None else smin(d, e)
        return d * k, P
    d = boxd(u, v, .2, .2)
    for i in (-1, 1):
        for j in (-1, 1): d = np.maximum(d, -boxd(u - i * .2, v - j * .2, .055, .055))   # 계단 모서리
    d = np.maximum(d, -boxd(u, v, .07, .07))                                              # 가운데 구멍
    return d * k, P

def gear(X, Y, c, r):
    """톱니바퀴 SDF(이 8개 + 구멍) — 던진 톱니(밝게)."""
    dx, dy = X - c[0], Y - c[1]; rr = np.hypot(dx, dy); th = np.arctan2(dy, dx)
    R_ = np.where(np.cos(8 * th) > 0.3, r, r * .74); return np.maximum(rr - R_, -(rr - r * .3))

def laser_patterns(sid, fx, stroke, arc):
    """레이저 블레이더 스킬마다 다른 빛 무늬(난수 없음)."""
    if sid == "LASER_2": arc((fx + .45, .45), .95, .16, 200, -20, .03, 1, 0, 28); arc((fx + .4, .52), .7, .1, 195, -10, .015, .9, 0, 24)
    elif sid == "LASER_3": stroke((fx + .5, .02), (fx + .5, .98), .022, 1, 0); stroke((fx - .1, .5), (fx + 1.1, .5), .02, 1, 0)
    elif sid == "LASER_Q":
        arc((fx + 1.05, .6), .17, .1, 0, 360, .018, 1, 0, 30); arc((fx + 1.05, .6), .1, .06, 0, 360, .01, 1, 0, 24)
        for k in range(5): y = .52 + k * .04; stroke((fx + .35, y), (fx + .88, .6 + (y - .6) * .4), .006, .8, 0)
    elif sid == "LASER_E":
        for rx, ry in ((.5, .18), (.72, .26), (.95, .34)): arc((fx, .42), rx, ry, 0, 360, .012, .9, 0, 36)
    elif sid == "LASER_R":
        arc((fx + .05, .5), .85, .48, 0, 360, .03, 1, 0, 40)
        for k in range(16):
            a = k * math.pi * 2 / 16; stroke((fx + .05 + math.cos(a) * .3, .5 + math.sin(a) * .17), (fx + .05 + math.cos(a) * .55, .5 + math.sin(a) * .31), .008, .85, 0)

def render(motif, seed, accent, subject="human", prop=0, laser_scene=None, scene=None):
    rng = np.random.default_rng(seed); R = lambda a, b: a + rng.random() * (b - a)
    xs = (np.arange(W) + .5) / W * ASP; ys = (np.arange(H) + .5) / H; X, Y = np.meshgrid(xs, ys[::-1])
    # 바탕: 어두운 종이 + 먹 얼룩(낮은 주파수 노이즈) + 거친 입자
    lum = 0.13 + 0.08 * Y + rng.random((H, W)) * 0.05 + (noise(X * 4 + seed, Y * 4) - .5) * 0.2 + (noise(X * 13, Y * 13 + seed) - .5) * 0.06; glow = np.zeros_like(X); acc = np.zeros_like(X)
    def stroke(a, b, w, l=1.0, ac=0.0, taper=True):
        nonlocal lum, glow, acc
        pax, pay = X - a[0], Y - a[1]; bax, bay = b[0] - a[0], b[1] - a[1]
        L = max(1e-9, math.hypot(bax, bay)); h = np.clip((pax * bax + pay * bay) / (L * L), 0, 1); t = np.sin(np.pi * np.clip(h, .02, .98)) if taper else 1
        d = np.hypot(pax - bax * h, pay - bay * h) - w * t; core = np.clip(0.5 - d * H * 0.8, 0, 1)
        across = (pax * -bay + pay * bax) / L                                   # 획을 가로지르는 좌표 → 마른 붓결(획 방향 줄무늬)
        core = core * np.clip(0.45 + 0.75 * noise(h * L * 8, across * 260 + 17), 0, 1)
        lum = np.maximum(lum, core * l); glow += np.exp(-np.maximum(d, 0) * 40) * w * 6 * l; acc = np.maximum(acc, core * ac)
    def arc(c, rx, ry, a0, a1, w, l=1, ac=0, n=24):
        P = lambda t: (c[0] + math.cos(math.radians(a0 + (a1 - a0) * t)) * rx, c[1] + math.sin(math.radians(a0 + (a1 - a0) * t)) * ry)
        for k in range(n): stroke(P(k / n), P((k + 1) / n), w * max(.12, math.sin(math.pi * (k + .5) / n)), l, ac, taper=False)
    fx = R(0.45, 0.7)
    lum = lum + 0.22 * np.exp(-((X - fx - 0.35) ** 2 / 0.25 + (Y - 0.5) ** 2 / 0.35)) * (0.6 + 0.8 * noise(X * 6, Y * 6 + 3))   # 연기 같은 밝은 배경(실루엣이 보이게)
    W_ = None; C_ = None; G_ = None; EP_ = None   # 고래 · 일반 몬스터 실루엣 설정
    if subject == "whale":
        if motif == "Beam":     # 주둥이를 들고 앞으로 굵은 빛줄기 + 결 + 고리
            W_ = ((fx - .25, .4), 1.0, 14, .45, -.4); _, tip, _, _ = whale(X, Y, *W_[:3], W_[3], W_[4])
            stroke(tip, (ASP + .1, tip[1] + .1), .075, 1, .3, taper=False); stroke(tip, (ASP + .1, tip[1] + .1), .03, 1, 0, taper=False)
            for k in range(22): o = R(-.12, .12); stroke((tip[0] + R(0, .3), tip[1] + o), (ASP + .1, tip[1] + .1 + o * 1.6), R(.002, .008), R(.5, .95), R(0, 1) > .6)
            for k in range(5): cx = tip[0] + .15 + k * (ASP - tip[0]) / 5; arc((cx, tip[1] + .1 * (cx - tip[0]) / (ASP - tip[0])), .025, .13, 0, 360, .006, .8, .4, n=16)
        elif motif == "Leap":   # 하늘에서 내리꽂힘 + 땅에서 솟는 충격 가시 + 낮게 퍼지는 충격파
            W_ = ((fx + .3, .6), .8, -28, .1, .7); c = (fx + .45, .04)
            for k in range(24): a = math.radians(R(10, 170)); l = R(.15, .55); stroke(c, (c[0] + math.cos(a) * l * 1.6, c[1] + math.sin(a) * l), R(.008, .03), R(.6, 1), R(0, 1) > .6)
            for k in range(3): arc(c, .3 + k * .18, .05 + k * .025, 0, 180, .01, .8, .3, n=20)
            for k in range(14): x0 = fx + R(-.1, .5); stroke((x0, R(.75, 1)), (x0 + .1, R(.45, .6)), R(.002, .006), R(.4, .8))
        elif motif == "Spout":  # 숨구멍에서 하늘로 치솟는 물기둥 + 흩날리는 물방울
            W_ = ((fx + .15, .26), .95, 4, .05, .2); _, _, hole, _ = whale(X, Y, *W_[:3], W_[3], W_[4])
            for k in range(10): o = R(-.035, .035); stroke((hole[0] + o, hole[1]), (hole[0] + o * 2.5, 1.05), R(.01, .03), R(.7, 1), R(0, 1) > .5, taper=False)
            for k in range(40): a = math.radians(R(20, 160)); l = R(.15, .5); p = (hole[0] + math.cos(a) * l * 1.3, .9 + math.sin(a) * l * .2 - l * .4); stroke(p, (p[0] + .01, p[1] - .02), R(.004, .012), R(.6, 1))
        elif motif == "Rush":   # 들이받음: 뒤로 흐르는 속도선 + 주둥이 끝 충격
            W_ = ((fx + .32, .45), .9, -6, .1, .1); _, tip, _, _ = whale(X, Y, *W_[:3], W_[3], W_[4])
            for k in range(34): y = R(.1, .9); x0 = R(0, fx); stroke((x0, y), (x0 - R(.3, .8), y), R(.002, .012), R(.3, .9), R(0, 1) > .75)
            for k in range(16): a = math.radians(R(-80, 80)); stroke(tip, (tip[0] + math.cos(a) * R(.1, .3), tip[1] + math.sin(a) * R(.1, .3)), R(.006, .02), R(.7, 1), R(0, 1) > .6)
        elif motif == "Barrage":  # 회전 탄막: 고래 둘레로 소용돌이치며 퍼지는 빛 구슬 + 도는 궤적
            W_ = ((fx + .2, .45), .85, 0, .25, .2); cx, cy = fx + .2, .45
            for k in range(26): t = k / 26; a = t * 4.2 * math.pi; r = .25 + t * .55; arc((cx + math.cos(a) * r * 1.2, cy + math.sin(a) * r * .8), .028, .028, 0, 360, .009, R(.75, 1), 1, n=10)
            for k in range(4): arc((cx, cy), .3 + k * .17, .2 + k * .12, R(0, 90), R(250, 360), .004, .6, .3, n=22)
        elif motif == "Bomb":     # 딸기 폭탄: 숨구멍에서 던진 딸기가 포물선으로 떨어져 퍽 터짐
            W_ = ((fx + .35, .3), .9, 8, .2, .3); _, _, hole, _ = whale(X, Y, *W_[:3], W_[3], W_[4])
            for k in range(4):
                tx, ty = hole[0] - .2 - k * .28, R(.05, .2); px, py = hole
                for j in range(1, 11):
                    u = j / 10; nx = hole[0] + (tx - hole[0]) * u; ny = hole[1] + (ty - hole[1]) * u + math.sin(u * math.pi) * .35; stroke((px, py), (nx, ny), .003, .5); px, py = nx, ny
                arc((tx, ty + .05), .05, .06, 0, 360, .016, 1, 1, n=14); stroke((tx - .03, ty + .11), (tx + .03, ty + .11), .012, .9, taper=False)
                for j in range(8): a = R(0, 6.28); stroke((tx, ty), (tx + math.cos(a) * .12, ty + math.sin(a) * .08), R(.004, .01), R(.6, 1), 1)
        elif motif == "Bubbles":  # 버블 감옥: 입에서 나온 커다란 물방울들(반짝임)
            W_ = ((fx - .1, .4), .9, 4, .45, -.2); _, tip, _, _ = whale(X, Y, *W_[:3], W_[3], W_[4])
            for k in range(6):
                r = R(.06, .16); bx = tip[0] + .15 + k * .16 + R(-.03, .03); by = tip[1] + R(-.15, .2)
                arc((bx, by), r, r, 0, 360, .006, 1, .4, n=20); arc((bx - r * .35, by + r * .35), r * .3, r * .3, 100, 170, .006, 1, 1, n=8)
        elif motif == "Flurry": # 지느러미 주변에 엇갈린 궤적
            W_ = ((fx + .3, .5), .9, 6, .05, -.3); _, _, _, fp = whale(X, Y, *W_[:3], W_[3], W_[4])
            for k in range(7): arc((fp[0] + R(-.05, .25), fp[1] + R(-.1, .05)), R(.12, .3), R(.1, .22), R(0, 360), R(0, 360), R(.006, .022), R(.6, 1), R(0, 1) > .5, n=14)
        else:                   # 꼬리 휘두르기: 꼬리를 휘감는 큰 호
            W_ = ((fx + .25, .42), .9, 0, .05, .9)
            arc((fx + .05, .35), .62, .42, 200, 40, .045, 1, .3, n=26)
            for k in range(7): arc((fx + .05 + R(-.05, .05), .35 + R(-.05, .05)), R(.5, .7), R(.32, .48), R(190, 215), R(30, 60), R(.002, .009), R(.5, .9), R(0, 1) > .6)
        pose = None
    elif subject in ("slime", "block", "seal"):   # 일반 몬스터: 핑크큐브말랑이 · 그린볼런 · 펫 하프물범
        kind = subject; G_ = None
        if motif == "Thrust":    # 쭈욱 늘어나 찌르기: 오른쪽으로 길게
            C_ = ((fx + .28, .36), 1.0, 2.1, .68, 0); tip = (fx + .28 + .21 * 2.1, .36)
            for k in range(18): y = R(.15, .75); stroke((R(tip[0] - .1, ASP), y), (ASP + .2, .36 + (y - .36) * .3), R(.002, .008), R(.4, .9), R(0, 1) > .7)
            for k in range(12): a = math.radians(R(-70, 70)); stroke(tip, (tip[0] + math.cos(a) * R(.08, .22), tip[1] + math.sin(a) * R(.08, .22)), R(.005, .015), R(.7, 1), R(0, 1) > .6)
        elif motif == "Flurry":  # 통통 연속: 땅 위로 튀어 온 궤적 세 번
            C_ = ((fx + .38, .5), .85, .88, 1.18, -6)
            for k in range(3): arc((fx - .45 + k * .3, .22), .15, .2 + k * .03, 180, 0, .012, .9, .4, n=16)
            for k in range(3): arc((fx - .3 + k * .3, .12), .07, .02, 0, 360, .006, .6, .2, n=12)
        elif motif == "Smash":   # 블럭 박치기: 앞으로 기울며 쿵 + 충격
            C_ = ((fx + .25, .4), 1.0, 1, 1, -22); c = (fx + .55, .2)
            for k in range(22): a = math.radians(R(-60, 120)); l = R(.15, .5); stroke(c, (c[0] + math.cos(a) * l, c[1] + math.sin(a) * l), R(.008, .03), R(.6, 1), R(0, 1) > .6)
        elif motif == "Throw":   # 톱니 던지기: 블럭이 비틀어 던진 톱니가 빙글 날아감
            C_ = ((fx - .1, .38), .9, 1, 1, 8); G_ = ((fx + .62, .55), .09)
            for k in range(16): y = R(.42, .68); x0 = R(fx + .05, fx + .5); stroke((x0, y), (x0 - R(.15, .45), y - .04), R(.002, .01), R(.4, .9), R(0, 1) > .6)
            for k in range(3): arc(G_[0], .13 + k * .03, .13 + k * .03, R(0, 90) + 120 * k, R(0, 90) + 120 * k + 70, .006, .9, .5, n=10)
        else:                    # 말랑 박치기(Rush): 옆으로 눌리며 들이받음 + 속도선
            C_ = ((fx + .3, .4), 1.0, 1.25, .84, -8)
            for k in range(34): y = R(.1, .9); x0 = R(0, fx); stroke((x0, y), (x0 - R(.3, .8), y), R(.002, .012), R(.3, .9), R(0, 1) > .75)
        pose = None
    elif subject == "emperor":   # 황제오리: 스킬 id 마다 정해진 장면(C# EmperorScene)
        EP_ = emp_scene(scene, fx, stroke, arc, ASP); pose = None
    elif subject == "general":   # 고순신: 스킬 id 마다 정해진 장면(C# GeneralScene)
        pose, prop = gen_scene(scene, fx, stroke, arc, ASP)
    elif motif == "Slash":
        pose = (15, 70, 200, -60, -120, 30); arc((fx + 0.5, 0.2), 1.0, 0.75, 180, 75, 0.05, 1, 0.3)
        for k in range(8): arc((fx + 0.5 + R(-.1, .1), 0.2 + R(-.1, .1)), R(.85, 1.1), R(.6, .85), R(170, 190), R(70, 90), R(.002, .01), R(.5, .9), R(0, 1) > .6)
    elif motif == "Thrust":
        pose = (35, 5, 190, -30, -150, 2); stroke((fx + .2, .47), (ASP, .5), .05, 1, .2)
        for k in range(18): y = R(.1, .9); stroke((R(fx + .3, ASP), y), (ASP + .2, .5 + (y - .5) * .3), R(.002, .008), R(.4, .9), R(0, 1) > .7)
    elif motif == "Smash":
        pose = (5, 100, 80, -70, -110, 95); c = (fx + .35, .05)
        for k in range(26): a = math.radians(R(15, 165)); l = R(.3, 1); stroke(c, (c[0] + math.cos(a) * l, c[1] + math.sin(a) * l), R(.01, .04), R(.6, 1), R(0, 1) > .6)
    elif motif == "Rush":
        pose = (45, -10, 160, -20, -170, -5)
        for k in range(36): y = R(.05, .95); x0 = R(0, ASP); stroke((x0, y), (x0 - R(.3, .9), y), R(.002, .012), R(.3, .9), R(0, 1) > .75)
    else:
        pose = (20, 40, 210, -55, -125, 60)
        for k in range(6): c = (fx + R(-.2, .6), R(.2, .8)); arc(c, R(.3, .6), R(.3, .5), R(0, 360), R(0, 360), R(.006, .025), R(.6, 1), R(0, 1) > .5, n=14)
    if laser_scene: laser_patterns(laser_scene, fx, stroke, arc)   # C# SkillIllustration.LaserScene 과 같음
    # 먹 얼룩(방울 + 주변 작은 튀김)
    for k in range(18):
        cx, cy, r = R(0, ASP), R(0, 1), R(.006, .03)
        for m in range(6):
            ox, oy, rr = (cx, cy, r) if m == 0 else (cx + R(-.08, .08), cy + R(-.06, .06), r * R(.12, .35))
            lum = np.where(np.hypot(X - ox, Y - oy) < rr, np.minimum(lum, .03), lum)
    # 흰 먹 튀김(연출 쪽에 몰림)
    for k in range(70):
        cx, cy, r = fx + R(-.3, 1.0), R(.05, .95), R(.0015, .006)
        glow = np.where(np.hypot(X - cx, Y - cy) < r, 2.5, glow)
    lum = np.clip(lum + glow * 0.35, 0, 1)
    lum = lum * lum * (3 - 2 * lum)                                              # 대비 올리기
    # 하프톤(중간 밝기 영역에 점무늬)
    cell = 6; gx = (np.arange(W) % cell - cell / 2) ; gy = (np.arange(H) % cell - cell / 2); GX, GY = np.meshgrid(gx, gy)
    dots = np.hypot(GX, GY) < (lum * cell * 0.75); mid = (lum > .15) & (lum < .6); lum = np.where(mid, np.where(dots, lum + .15, lum - .08), lum)
    # 실루엣(검정) + 가장자리 빛
    if EP_ is not None: d, eb, ef, esp, ecr, eey = emperor(X, Y, EP_); wd = np.full_like(X, 1.0)
    elif W_ is not None: d, _, hole, _ = whale(X, Y, *W_[:3], W_[3], W_[4]); wd = np.full_like(X, 1.0)
    elif C_ is not None:
        d, P = cube(X, Y, C_[0], C_[1], C_[2], C_[3], C_[4], subject); wd = np.full_like(X, 1.0)
        if subject == "block" and G_ is None and subject != "seal": d = np.minimum(d, gear(X, Y, P(.24, 0), .085 * C_[1]))   # 옆에 붙은 톱니
    else: d, wd, tip = figure(X, Y, pose, fx, 1.0, prop, subject == "general")
    rim = np.clip(1 - np.abs(d) * H * 0.35, 0, 1) * np.clip(glow, 0, 1)
    lum = np.where(d < 0, 0.02 + 0.15 * rim, lum); lum = np.maximum(lum, rim * 0.8)
    if subject == "general": lum = np.where(figure.bright, 0.8, lum)
    if EP_ is not None and len(EP_) > 6 and EP_[6]:   # 빛나는 강림(C# EmpPose.radiant): 밝은 몸 + 검은 윤곽 · 관 · 검은 눈 · 흰 창
        lum = np.where(d < 0, 0.74 + 0.2 * np.clip(-d * 8, 0, 1), lum); lum = np.where(np.abs(d) < 1.6 / H, 0.1, lum)
        lum = np.where(ecr, 0.97, lum); lum = np.where(eey, 0.08, lum); lum = np.where(esp < 0, 1.0, lum)
    elif EP_ is not None: lum = np.where(eb, 0.85, lum); lum = np.where(ef, np.maximum(lum, .7), lum); lum = np.where(esp < 0, 0.95, lum)   # 황제관·눈 · 망토 털 · 삼지창   # 투구 금테 · 고래 눈
    lum = np.where(wd < 0, 1.0 if prop == 3 else 0.9, lum)   # 무기(밝은 칼날)
    neon = np.exp(-np.maximum(wd, 0) * 38) if prop == 3 else None   # 레이저: 칼날 번짐
    if W_ is not None:   # 고래: 눈의 흰 점 + 숨구멍 물방울(밝게) — 실루엣이어도 고래고래로 알아보게
        c0, s0, t0 = W_[:3]; tt = math.radians(t0); ex, ey = c0[0] + (.27 * math.cos(tt) - .02 * math.sin(tt)) * s0, c0[1] + (.27 * math.sin(tt) + .02 * math.cos(tt)) * s0
        lum = np.where(np.hypot(X - ex, Y - ey) < .012 * s0, 0.95, lum)
        for dx, dy, rr in ((0, .05, .018), (.03, .075, .012), (-.03, .07, .012)): lum = np.where(np.hypot(X - hole[0] - dx * s0, Y - hole[1] - dy * s0) < rr * s0, 0.9, lum)
    if C_ is not None and subject == "slime":   # 핑크큐브: 흰 눈알 + 검은 눈동자 + 흰 미소
        for sg in (-1, 1):
            e = P(sg * .052, .06); lum = np.where(np.hypot(X - e[0], Y - e[1]) < .036 * C_[1], 0.92, lum); lum = np.where(np.hypot(X - e[0] - .004, Y - e[1]) < .015 * C_[1], 0.03, lum)
        for k in range(14):
            t0, t1 = -1 + 2 * k / 14, -1 + 2 * (k + 1) / 14; a, b = P(.11 * t0, -.045 + .035 * t0 * t0), P(.11 * t1, -.045 + .035 * t1 * t1)
            pax, pay = X - a[0], Y - a[1]; bax, bay = b[0] - a[0], b[1] - a[1]; h = np.clip((pax * bax + pay * bay) / max(1e-9, bax * bax + bay * bay), 0, 1)
            lum = np.where(np.hypot(pax - bax * h, pay - bay * h) < .012 * C_[1], 0.85, lum)
    if C_ is not None and subject == "seal":   # 물범: 흰 점 눈 · 회색 코
        e = P(.2, .03); lum = np.where(np.hypot(X - e[0], Y - e[1]) < .022 * C_[1], 0.92, lum); n = P(.29, -.04); lum = np.where(np.hypot(X - n[0], Y - n[1]) < .03 * C_[1], 0.6, lum)
    if G_ is not None and subject == "seal":   # 물방울
        dd = np.hypot(X - G_[0][0], Y - G_[0][1]); lum = np.where(dd < G_[1], np.where(dd < G_[1] * .55, 0.75, 0.92), lum); G_ = None
    if G_ is not None:   # 날아가는 톱니(밝게, 가운데 구멍은 어둡게)
        gd = gear(X, Y, G_[0], G_[1]); lum = np.where(gd < 0, 0.9, lum); lum = np.where(np.hypot(X - G_[0][0], Y - G_[0][1]) < G_[1] * .3, 0.05, lum)
    vig = np.clip(1 - (np.hypot((X / ASP - .5) * 1.6, (Y - .5) * 1.6) - .5) * 0.9, .5, 1); lum = lum * vig   # 비네트
    lum = np.clip(lum, 0, 1); acc = np.clip(acc, 0, 1) * (lum > .3) * 0.45      # 속성색은 아주 조금
    rgb = np.stack([lum] * 3, -1) * (1 - acc[..., None] * .8) + np.array(accent)[None, None, :] / 255 * acc[..., None] * np.maximum(lum, .6)[..., None]
    if neon is not None:   # C# SkillIllustration 의 laser 와 같음: 시안 네온 + 흰 심지
        n = np.clip(neon + np.clip(glow - 0.1, 0, 1) * 0.9, 0, 1); core = n ** 4
        col = np.array([0.25, 0.78, 1.0])[None, None, :] * (1 - core[..., None]) + core[..., None]
        rgb = rgb * (1 - np.clip(n * 1.1, 0, 1)[..., None]) + col * np.clip(n * 1.1, 0, 1)[..., None]
    return Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8))

if __name__ == "__main__":
    acc = [(242, 199, 38), (51, 115, 242), (153, 77, 230), (219, 41, 51), (77, 191, 77)]
    out = Image.new("RGB", (W * 3 + 16, H * 2 + 12), (30, 30, 30))
    for i, m in enumerate(["Slash", "Thrust", "Smash", "Rush", "Flurry"]):
        out.paste(render(m, 7 + i, acc[i]), (4 + (i % 3) * (W + 4), 4 + (i // 3) * (H + 4)))
    import os; out.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "previews", "skill_illustrations.png"))
    # 고래고래 기술 6종(SkillLibrary WHALE_*: 박치기 Rush · 빔 Beam · 점프 Leap · 지느러미 Flurry · 꼬리 Slash · 물기둥 Spout)
    WH = [("Rush", "고래박치기", (51, 115, 242)), ("Beam", "고래빔", (51, 115, 242)), ("Leap", "점프 내려찍기", (153, 77, 230)),
          ("Flurry", "지느러미 연타", (77, 191, 77)), ("Slash", "꼬리 휘두르기", (51, 115, 242)), ("Spout", "물기둥", (51, 115, 242))]
    out = Image.new("RGB", (W * 3 + 16, H * 2 + 12), (30, 30, 30))
    for i, (m, nm, ac) in enumerate(WH): out.paste(render(m, 21 + i, ac, "whale"), (4 + (i % 3) * (W + 4), 4 + (i // 3) * (H + 4)))
    out.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "previews", "whale_skill_illustrations.png"))
    # 고래고래 임금님(용궁 보스) 2페이지 기술 5종(SkillLibrary KING_*): 각성 고래빔 Beam · 박치기 Rush · 회전 탄막 Barrage · 딸기 폭탄 Bomb · 버블 감옥 Bubbles
    KG = [("Beam", (153, 77, 230)), ("Rush", (51, 115, 242)), ("Barrage", (153, 77, 230)), ("Bomb", (219, 41, 51)), ("Bubbles", (51, 115, 242))]
    out = Image.new("RGB", (W * 3 + 16, H * 2 + 12), (30, 30, 30))
    for i, (m, ac) in enumerate(KG): out.paste(render(m, 61 + i, ac, "whale"), (4 + (i % 3) * (W + 4), 4 + (i // 3) * (H + 4)))
    out.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "previews", "king_skill_illustrations.png"))

    # 일반 몬스터 기술 5종: 핑크큐브말랑이(말랑 박치기 Rush · 쭈욱 늘이기 Thrust · 통통 연속 Flurry) · 그린볼런(블럭 박치기 Smash · 톱니 던지기 Throw)
    MON = [("Rush", "slime", (219, 41, 51)), ("Thrust", "slime", (219, 41, 51)), ("Flurry", "slime", (242, 140, 38)), ("Smash", "block", (77, 191, 77)), ("Throw", "block", (77, 191, 77))]
    out = Image.new("RGB", (W * 3 + 16, H * 2 + 12), (30, 30, 30))
    for i, (m, sub, ac) in enumerate(MON): out.paste(render(m, 41 + i, ac, sub), (4 + (i % 3) * (W + 4), 4 + (i // 3) * (H + 4)))
    out.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "previews", "monster_skill_illustrations.png"))
    # 거북선 보스 고순신 기술 9종(SkillLibrary GOSUN_* — 고래 머리 장수 실루엣 · 장검/각궁)
    GS = [("GOSUN_CRANE", (51, 115, 242)), ("GOSUN_SWEEP", (51, 115, 242)), ("GOSUN_CLEAVE", (153, 77, 230)), ("GOSUN_RUSH", (51, 115, 242)), ("GOSUN_ARROW", (77, 191, 77)),
          ("GOSUN_RAIN", (77, 191, 77)), ("GOSUN_WING", (153, 77, 230)), ("GOSUN_WHIRL", (51, 115, 242)), ("GOSUN_RESOLVE", (153, 77, 230)), ("GOSUN_COUNTER", (51, 115, 242))]
    out = Image.new("RGB", (W * 3 + 16, H * 4 + 20), (30, 30, 30))
    for i, (sid, ac) in enumerate(GS): out.paste(render("Slash", 81 + i, ac, "general", scene=sid), (4 + (i % 3) * (W + 4), 4 + (i // 3) * (H + 4)))
    out.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "previews", "gosunsin_skill_illustrations.png"))
    # 황제오리(천상국 뇌황) 기술 10종(SkillLibrary EMP_* — 둥근 오리 실루엣 · 황제관 · 망토 · 뇌정 삼지창, 번개 줄기)
    EMP = ["EMP_THRUST", "EMP_SWEEP", "EMP_HAMMER", "EMP_BOLT", "EMP_STORM", "EMP_SMITE", "EMP_SCEPTER", "EMP_JUDGMENT", "EMP_ORIBEON", "EMP_KIRUK"]
    EAC = {"EMP_JUDGMENT": (153, 77, 230), "EMP_KIRUK": (51, 115, 242)}
    out = Image.new("RGB", (W * 3 + 16, H * 4 + 20), (30, 30, 30))
    for i, sid in enumerate(EMP): out.paste(render("Slash", 101 + i, EAC.get(sid, (242, 199, 38)), "emperor", scene=sid), (4 + (i % 3) * (W + 4), 4 + (i // 3) * (H + 4)))
    out.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "previews", "emperor_skill_illustrations.png"))
    # 펫 하프물범 기술 2종(몽실 박치기 Rush · 물방울 뿜기 Throw)
    out = Image.new("RGB", (W * 2 + 12, H + 8), (30, 30, 30))
    for i, m in enumerate(["Rush", "Throw"]): out.paste(render(m, 61 + i, (51, 115, 242), "seal"), (4 + i * (W + 4), 4))
    out.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "previews", "seal_skill_illustrations.png"))
