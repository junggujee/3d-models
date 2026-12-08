"""전설 두루마리 미리보기(UI/LegendScroll.cs 배치 그대로) → previews/legend_scroll_mock.png · legend_mural_mock.png · legend_end_mock.png
배치 숫자는 LegendScroll.cs 상수와 같게. 실행: python3 tools/legend_mock.py"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RES = os.path.join(ROOT, "unity", "Assets", "Resources")
PREV = os.path.join(ROOT, "previews")
W, H = 1920, 1080

# LegendScroll.cs 와 같게
SCROLL = (1860, 1064); TITLE_Y = 418; HEAD_Y = 368; IMAGE_X = -310; IMAGE_Y = -40; IMAGE_W = 940; IMAGE_H = 700; FRAME_PAD = 16
TEXT_X = 505; TEXT_TOP = 320; TEXT_H = 700; TEXT_W = 560; LINE_GAP = 18; HINT_X = 505; HINT_Y = -438
TITLE_SIZE = 50; HEAD_SIZE = 28; LINE_SIZE = 29; HINT_SIZE = 18
GOLD_TOP = (250, 209, 107); GOLD_BOTTOM = (168, 107, 26); INK = (51, 26, 8)

F_BODY = os.path.join(RES, "Fonts", "NanumMyeongjo.ttf")
F_DISPLAY = os.path.join(RES, "Fonts", "HeirOfLight-Bold.ttf")
F_HEAD = os.path.join(RES, "Fonts", "HeirOfLight-Regular.ttf")


def sx(x): return W / 2 + x
def sy(y): return H / 2 - y


def gold_text(img, text, font, cx, top, width=None, anchor_center=True, alpha=1.0, glow=True):
    """금빛 글자(세로 그라데이션 + 갈색 그림자 + 은은한 빛). top = 글 상자 위. 줄바꿈은 width 로."""
    d0 = ImageDraw.Draw(img)
    lines = [text]
    if width:
        lines, cur = [], ""
        for ch in text:
            if d0.textlength(cur + ch, font=font) > width and cur: lines.append(cur); cur = ch
            else: cur += ch
        lines.append(cur)
    lh = int(font.size * 1.15 * 1.15)
    h = lh * len(lines) + 8
    mask = Image.new("L", (W, H), 0); dm = ImageDraw.Draw(mask)
    for i, l in enumerate(lines):
        w = dm.textlength(l, font=font); x = cx - w / 2
        dm.text((x, top + i * lh), l, font=font, fill=255)
    a = np.asarray(mask).astype(np.float32) / 255 * alpha
    if glow:
        g = np.asarray(mask.filter(ImageFilter.GaussianBlur(4))).astype(np.float32) / 255 * 0.55 * alpha
        lay = np.zeros((H, W, 4), np.float32); lay[..., 0] = 255; lay[..., 1] = 205; lay[..., 2] = 90; lay[..., 3] = g * 255
        img.alpha_composite(Image.fromarray(lay.astype(np.uint8), "RGBA"))
    sh = np.roll(np.roll(a, 2, 0), 2, 1) * 0.85
    lay = np.zeros((H, W, 4), np.float32); lay[..., :3] = INK; lay[..., 3] = sh * 255
    img.alpha_composite(Image.fromarray(lay.astype(np.uint8), "RGBA"))
    yy = np.arange(H, dtype=np.float32)[:, None]
    t = np.clip((yy - top) / max(1, lh), 0, 1) % 1.0 if len(lines) == 1 else np.clip(((yy - top) % lh) / lh, 0, 1)
    rgb = np.array(GOLD_TOP, np.float32)[None, None] * (1 - t[..., None]) + np.array(GOLD_BOTTOM, np.float32)[None, None] * t[..., None]
    lay = np.zeros((H, W, 4), np.float32); lay[..., :3] = np.broadcast_to(rgb, (H, W, 3)); lay[..., 3] = a * 255
    img.alpha_composite(Image.fromarray(lay.astype(np.uint8), "RGBA"))
    return h


def picture(img, name):
    p = os.path.join(RES, "World", "Murals", name + ".jpg") if name.startswith("mural_") else os.path.join(RES, "UI", "Legend", name + ".jpg")
    pic = Image.open(p).convert("RGB")
    a = pic.width / pic.height; s = min(IMAGE_W / a, IMAGE_H); pw, ph = int(s * a), int(s)
    fr = Image.open(os.path.join(RES, "UI", "Legend", "ImageFrame.png")).convert("RGBA")
    fw, fh = pw + FRAME_PAD * 2, ph + FRAME_PAD * 2
    b = 30  # 9분할(UI 30 = 원본 60px)
    src = fr; bs = 60; out = Image.new("RGBA", (fw, fh), (0, 0, 0, 0))
    def part(x0, y0, x1, y1, dx0, dy0, dx1, dy1):
        if dx1 > dx0 and dy1 > dy0: out.alpha_composite(src.crop((x0, y0, x1, y1)).resize((dx1 - dx0, dy1 - dy0)), (dx0, dy0))
    S = src.width
    for (x0, x1, dx0, dx1) in ((0, bs, 0, b), (bs, S - bs, b, fw - b), (S - bs, S, fw - b, fw)):
        for (y0, y1, dy0, dy1) in ((0, bs, 0, b), (bs, S - bs, b, fh - b), (S - bs, S, fh - b, fh)):
            part(x0, y0, x1, y1, dx0, dy0, dx1, dy1)
    img.alpha_composite(out, (int(sx(IMAGE_X - fw / 2)), int(sy(IMAGE_Y + fh / 2))))
    tint = np.asarray(pic.resize((pw, ph), Image.LANCZOS)).astype(np.float32) * np.array([1, .95, .86])
    img.paste(Image.fromarray(tint.clip(0, 255).astype(np.uint8)), (int(sx(IMAGE_X - pw / 2)), int(sy(IMAGE_Y + ph / 2))))


def base(title, head, image):
    bg = Image.open(os.path.join(RES, "World", "Murals", "mural_3.jpg")).convert("RGB").resize((W, H)).filter(ImageFilter.GaussianBlur(6))
    img = Image.fromarray((np.asarray(bg).astype(np.float32) * 0.12 + 4).astype(np.uint8)).convert("RGBA")
    sc = Image.open(os.path.join(RES, "UI", "Legend", "Scroll.png")).convert("RGBA")
    img.alpha_composite(sc, (int(sx(-SCROLL[0] / 2)), int(sy(SCROLL[1] / 2))))
    gold_text(img, title, ImageFont.truetype(F_DISPLAY, TITLE_SIZE), sx(0), sy(TITLE_Y) - TITLE_SIZE * 0.65)
    gold_text(img, head, ImageFont.truetype(F_HEAD, HEAD_SIZE), sx(0), sy(HEAD_Y) - HEAD_SIZE * 0.65, glow=False)
    picture(img, image)
    d = ImageDraw.Draw(img); f = ImageFont.truetype(F_BODY, HINT_SIZE); t = "클릭 · Space  다음      Esc  건너뛰기"
    d.text((sx(HINT_X) - d.textlength(t, font=f) / 2, sy(HINT_Y) - HINT_SIZE / 2), t, font=f, fill=(89, 56, 26, 217))
    return img


def lines(img, texts, last_alpha=1.0):
    f = ImageFont.truetype(F_BODY, LINE_SIZE); y = sy(TEXT_TOP)
    for i, t in enumerate(texts):
        h = gold_text(img, t, f, sx(TEXT_X), y, width=TEXT_W, alpha=last_alpha if i == len(texts) - 1 else 1.0)
        y += max(LINE_SIZE * 1.4, h) + LINE_GAP


def main():
    os.makedirs(PREV, exist_ok=True)
    import re
    src = open(os.path.join(ROOT, "unity", "Assets", "Scripts", "Story", "RainbowLegend.cs"), encoding="utf-8").read()
    ch4 = re.findall(r'new Line\("([^"]+)"', src.split("제4권")[1].split("제5권")[0])
    img = base("레인보우 딸기의 전설", "제4권 · 셋으로 나뉜 세상", "sea")
    lines(img, ch4[0:5], 0.55)
    img.convert("RGB").save(os.path.join(PREV, "legend_scroll_mock.png")); print("✔ legend_scroll_mock.png")

    ch2 = re.findall(r'new Line\("([^"]+)"', src.split("제2권")[1].split("제3권")[0])
    img = base("전설의 레인보우 딸기", "천상국 메인홀 벽화 · 제2권 · 일곱 빛깔의 열매", "mural_2")
    lines(img, ["바다 가장 깊은 곳에서 발견된 일곱 빛깔의 열매. 그 빛은 태양보다 영롱했다.", ch2[0], ch2[1]])
    img.convert("RGB").save(os.path.join(PREV, "legend_mural_mock.png")); print("✔ legend_mural_mock.png")

    img = Image.new("RGBA", (W, H), (0, 0, 0, 255))
    gold_text(img, "세 왕국의 전설은 지금도 이어지고 있다.", ImageFont.truetype(F_DISPLAY, 40), sx(0), sy(0) - 26)
    img.convert("RGB").save(os.path.join(PREV, "legend_end_mock.png")); print("✔ legend_end_mock.png")


if __name__ == "__main__":
    main()
