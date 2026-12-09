"""베타 완결 엔딩 화면 미리보기(UI/BetaEnding.cs 배치 숫자와 같게): 장면 한 장 · 흑막 · 크레딧 · 보상 카드 → previews/beta_ending_mock.jpg
실행: python3 tools/beta_ending_mock.py (먼저 tools/ending_art.py)"""
import os
from PIL import Image, ImageDraw, ImageFont, ImageFilter
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); R = os.path.join(ROOT, "unity", "Assets", "Resources")
F = os.path.join(R, "Fonts"); DISP = os.path.join(F, "HeirOfLight-Bold.ttf"); HEAD = os.path.join(F, "HeirOfLight-Regular.ttf"); BODY = os.path.join(F, "NanumMyeongjo.ttf")
W, H = 1920, 1080; GOLD = (246, 214, 120); CREAM = (255, 245, 224); BLOOD = (255, 82, 76)
def font(p, s): return ImageFont.truetype(p, s)
def ctext(d, y, t, f, c, cx=W // 2): w = d.textlength(t, font=f); d.text((cx - w / 2, y), t, font=f, fill=c)
def band(im):
    g = Image.new("L", (1, 640)); [g.putpixel((0, y), int(255 * 0.9 * (y / 639) ** 0.8)) for y in range(640)]
    g = g.resize((W, 640)); black = Image.new("RGB", (W, 640), 0); im.paste(black, (0, H - 640), g)
def page(img, heading, lines, dark=False):
    im = Image.open(os.path.join(R, "UI", "Ending", img + ".jpg")).convert("RGB").resize((W, H)); band(im); d = ImageDraw.Draw(im)
    ctext(d, H - 372 - 40, heading, font(DISP, 54), BLOOD if dark else GOLD)
    for i, l in enumerate(lines): ctext(d, H - (300 - i * 52) - 22, l, font(BODY, 31), BLOOD if dark and l.startswith('"') else CREAM)
    return im
a = page("harpp", "하프프 — 땅의 왕국", ["여왕 하프리나는 끼룩 전쟁의 마지막 감옥을 허물고, 그 자리를 꽃이 피는 노역장으로 바꾸었다.", "서릿발 장군은 벌로 꽃밭을 가꾼다. 투덜거리면서도, 얼음 대신 물을 주는 손길은 날마다 부드러워졌다."])
b = page("shadow", "??? — 정체를 알 수 없는 그림자", ["아무도 찾지 않는 바다 밑바닥, 빛조차 닿지 않는 곳.", "\"세 친구가 다시 손을 잡았다고? …후후, 재미있군.\"", "\"레인보우 딸기는 일곱 빛깔로 흩어졌다. 그리고 그 첫 번째 조각은… 이미 내 손 안에 있다.\""], True)
c = Image.open(os.path.join(R, "World", "Murals", "mural_1.jpg")).convert("RGB").resize((W, H)); c = Image.blend(Image.new("RGB", (W, H)), c, 0.12); d = ImageDraw.Draw(c); y = 150
for role, name in [("게임 디렉터", "이선우"), ("기획 · 시나리오", "클로드 (Claude)"), ("프로그래밍", "클로드 (Claude)"), ("3D 모델링 · 애니메이션", "클로드 (Claude)"), ("UI · 그래픽 · 일러스트", "클로드 (Claude)")]:
    ctext(d, y, role, font(HEAD, 28), GOLD); ctext(d, y + 44, name, font(BODY, 46 if name == "이선우" else 38), CREAM); y += 42 + 66 + 54
e = Image.new("RGB", (W, H)); d = ImageDraw.Draw(e); x0, y0 = W // 2 - 500, H // 2 - 310
d.rectangle([x0, y0, x0 + 1000, y0 + 620], fill=(16, 18, 30), outline=(214, 172, 92), width=6)
ctext(d, y0 + 40, "— 베타 클리어 보상 —", font(DISP, 46), GOLD)
ic = Image.open(os.path.join(R, "ItemIcons", "minmi_wings.png")).convert("RGBA").resize((300, 300)); e.paste(ic, (W // 2 - 150, H // 2 - 50 - 150), ic)
ctext(d, y0 + 620 - 175 - 28, "민미 날개", font(HEAD, 40), CREAM)
ctext(d, y0 + 620 - 112 - 14, "「민미 날개」 — 장신구 칸에 끼우고 V 로 날아오르기 · Space 위로 · Ctrl 아래로 · V 다시 = 내려앉기", font(BODY, 22), (216, 228, 255))
ctext(d, y0 + 620 - 46 - 12, "클릭하면 모험으로 돌아갑니다", font(BODY, 20), (140, 140, 150))
sheet = Image.new("RGB", (W, H)); [sheet.paste(im.resize((W // 2, H // 2)), ((i % 2) * W // 2, (i // 2) * H // 2)) for i, im in enumerate([a, b, c, e])]
sheet.save(os.path.join(ROOT, "previews", "beta_ending_mock.jpg"), quality=88); print("✔ previews/beta_ending_mock.jpg")
