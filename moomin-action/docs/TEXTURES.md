# 질감 계획 (사용자 결정)

현재: Unity `Standard` 단색 + 노멀 맵 3종(Fur · Pebble · Weave, `tools/fabric_normals.py` · `pebble_normal.py`).
목표: 파트별로 알베도(색 무늬) + 노멀 맵을 만들어 재질 이름으로 붙임(`MoominSetup.NormalMapped` 방식 확장).

| 파트 | 결정 |
|---|---|
| 마을 건물(집 · 지붕 · 성벽 · 산) | 손그림 수채화풍(붓결 · 번짐 · 종이 결) |
| 성 안(알현실 · 도서관 · 지하감옥) | 방마다 다르게 — 알현실 대리석 + 금박 카펫 / 도서관 짙은 원목 + 양피지 / 지하감옥 젖은 돌 + 녹슨 쇠 |
| 선착장 · 바다 · 용궁 | 맑은 수채화 + 진주빛(바닷속 광택 · 번짐), 선착장 나무는 따뜻한 나무결 |
| 천상국 | 솜구름 + 금빛 번개 장식(성은 흰 대리석에 금) |
| 대장간 · 곰곰이 동굴 · 거북선 | 각각 사실적으로(그을린 쇠 · 젖은 바위 · 낡은 판자와 청록 칠) |
| 민미 | 보송한 양털 · 펠트(몸 = 털결, 옷 · 머리띠 = 펠트 짜임) |
| NPC(조랭하프족 · 하프물범 여왕) | 보송한 물범 털 + 천 옷(여왕 망토 무늬 = 사용자 사진 그대로) |
| 보스 · 몬스터 | 종류별로 — 곰 거친 털 · 고래/물범 매끈한 고무/가죽 · 맨두 찐빵 반죽 · 오리 깃털결 · 서릿발 장군 서리 낀 금속 + 얼음 갑옷 |
| 말랑이 · 그린볼런 | 이미 질감 있음(Jelly · Plastic) — 유지 |

## 방식(계획)
1. `tools/texture_art.py` — 스타일별 타일링 텍스처 생성(알베도 + 노멀, Python/numpy/PIL) → `unity/Assets/Models/Textures/`
2. `MoominSetup` — 재질 이름 → 텍스처 매핑 표 한 곳(`TextureMap`), 단색 재질은 그대로 두고 알베도에 곱해 색 톤 유지
3. 파트 하나씩: 생성 → 미리보기 이미지(previews/) → 사용자 확인 → 다음 파트
4. 월드 건물은 UV 가 박스 투영이라 타일 크기(tile)만 맞추면 됨. 캐릭터는 UV 없는 곳은 박스 투영 UV 를 Blender 에서 추가

## 진행
- ✔ 민미(2026-12): `tools/texture_art.py` → Wool_/Felt_ Albedo·Normal(512, 이음매 없음) · `blender/lib.py box_uv`(몸 좌표 상자 투영 UV, 타일 0.6m — **Moomin.fbx 에 UV 가 새로 생김**) · `MoominSetup.Textured`(알베도+노멀 재질)로 프리팹 적용(몸 = Moomin_Wool, 눈·눈썹 = 펠트).
  미리보기 `previews/minmi_wool_front|back|close.png`(`blender/build_moomin.py --texture-preview` — 렌더만 하고 내보내지 않음, FBX 는 옵션 없이 다시 실행).
  Unity 에서 확인할 것: ① 메뉴 `3. 프리팹 만들기`(또는 한 번에 설정) 다시 실행 ② 털결이 너무 굵거나 가늘면 `WOOL_TILE`(texture_art.py)·`box_uv(body, 0.6)`·`Textured` 의 bump 값 ③ 몸통에서 투영 축이 바뀌는 곳의 이음매가 거슬리면 알려 주세요.
- ☐ 마을 건물 → 성 안 → 바다·용궁 → 천상국 → 대장간·동굴·거북선 → NPC → 보스·몬스터

### 마을 건물·벽·산 (수채화) — 적용됨 (2차: 지붕·돌·포장·나무를 더 평평하고 밝게)
- `tools/city_watercolor.py`가 `unity/Assets/City/Textures/*.jpg`를 같은 이름으로 수채화풍으로 바꿈 (모델·FBX는 그대로, 유니티에서 다시 임포트만 하면 됨).
- 원본은 `tools/city_src_textures/`에 보관 → 되돌리려면 그 파일들을 복사해 덮어쓰기. 스크립트는 항상 원본에서 읽으므로 재실행해도 겹쳐지지 않음.
- 강도 조절: 스크립트 상단 `STYLE`의 종류별 값(median 평탄화, quant 색 단계, lines 윤곽선, lift 밝기).
- `build_map.py`를 다시 돌리면 텍스처가 새로 만들어지므로 `tools/city_src_textures`를 지우고 이 스크립트를 다시 실행.
- 유니티에서의 모습은 미확인. 미리보기: `previews/city_textures_watercolor.png` (왼쪽 원본 | 오른쪽 수채화).

### 성 안 (방마다 다른 질감) — 적용됨
| 방 | 질감 | 재질 이름 |
|---|---|---|
| 알현실 | 대리석(회색·금빛 결) + 붉은 벨벳 위 금박 카펫 + 나무 | Hall_Marble/Stone/Hex/Vault · Hall_Carpet · Hall_Wood |
| 도서관 | 짙은 나무결 + 양피지(얼룩·섬유) | Lib_Wood* · Lib_Paper/Cream/CreamShade (기존 다마스크·타일·카펫·책등은 그대로) |
| 지하감옥 | 젖은 돌담(이끼 낀 줄눈·물 반짝) + 녹슨 쇠 + 나무 | Dun_Stone/StoneDark/Rock · Dun_Iron · Dun_Wood* |
- 그림 `tools/castle_texture_art.py` → `unity/Assets/Resources/World/Castle/*.png` (알베도만, 입체감은 명암으로 구움). 미리보기 `previews/texture_castle.png`.
- UV: `blender/lib.py box_uv_mats`(재질별 타일 길이 m)를 세 build_castle_*.py 가 부름 → FBX 3개 다시 내보냄. 타일 길이는 `castle_texture_art.py TILE_M` 과 같게.
- Unity: `World/CastleTextures.cs`가 재질 이름으로 복사본에 그림을 붙임(그림 파일이 없으면 원래 재질 그대로). 카펫·쇠는 색이 그림에 들어 있어 재질 색을 흰색으로.
- 확인할 것(유니티): 대리석 결 크기(3m) · 금박 양 · 젖은 돌 반짝임 정도 → 안 맞으면 `TILE_M`·`CastleTextures` 의 gloss 조절. 노멀 맵은 쓰지 않음(구운 명암만).

### 바다 · 선착장 · 용궁 — 적용됨
| 곳 | 질감 | 재질 이름 |
|---|---|---|
| 모래·젖은 모래·바다 밑 | 맑은 수채화 모래(물감 번짐 + 잔 알갱이, 4m) | Sea_Sand/WetSand/Bed |
| 선착장 나무 | 따뜻한 나뭇결(널빤지 이음 + 옹이, 1.6m) | Pier_Wood/WoodLight/DarkWood |
| 항구 건물·바위 | 맑은 수채화(투명 물감 + 가장자리 고임, 2.5m) | Harbor_Red/White/Blue/Roof · Sea_Rock |
| 용궁 돌·석상·지붕·조개 | 진주빛 수채화(분홍·청록·보라로 번지는 광택 + 반짝 점, 3m) | Palace_StoneA/B/Dark/Statue/White/Roof/Shell |
- 그림 `tools/sea_texture_art.py` → `Resources/World/Sea/*.png`, 미리보기 `previews/texture_sea.png`. UV 는 `box_uv_mats`(build_seaside.py · build_palace.py), 적용은 `CastleTextures.Seaside/Palace`(폴더 인자 "World/Sea/").
- **바다 물 자체는 셰이더**(`MoominOcean.shader`)라 이번엔 건드리지 않음 — 물을 수채화풍으로 바꾸려면 셰이더 수정이 필요(다음에 정할 일).
- 확인할 것(유니티): 진주빛 세기(약하면 `pearl()` 의 amt 올림) · 모래 수채화 번짐 크기.

### 천상국 (솜구름 + 금빛 번개 장식) — 적용됨
| 곳 | 질감 | 재질 이름 |
|---|---|---|
| 구름 덩어리(섬 밑·둘레·쉼터 둔덕) | 솜구름(몽글한 솜뭉치 + 잔 솜털 + 틈은 옅은 하늘빛, 3m) | Sky_Cloud |
| 금 장식(기둥 머리·난간·테·액자) | 엇갈린 ⚡ 무늬 새김(볼록한 광택 금 + 음각 테두리 + 망치 자국, 1m) | Sky_Gold · Sky_GoldDeep |
| 흰 대리석 벽·석상 | 구름결 대리석 + 가는 금빛 번개 상감(3m) | Sky_Marble · Sky_White · Sky_Statue |
- 그림 `tools/sky_texture_art.py` → `Resources/World/Sky/*.png`, 미리보기 `previews/texture_sky.png`. UV `box_uv_mats`(build_sky_kingdom.py), 적용 `CastleTextures.Sky`(SkyKingdom.Ensure).
- 확인할 것(유니티): 번개 무늬 크기(1m 에 3×3개 — 작은 장식엔 촘촘할 수 있음 → `TILE_M["GoldBolt"]` 키움) · 솜구름 그늘 세기.

### 대장간 · 곰곰이 동굴 · 거북선 (사실적) — 적용됨
공용 질감 10종 `tools/real_texture_art.py` → `Resources/World/Real/*.png` (미리보기 `previews/texture_real.png` = 대표 재질 색을 곱한 실제 색).
| 곳 | 질감 |
|---|---|
| 대장간 | 거친 돌 쌓기(Smithy_Stone*) · 붉은 벽돌 어긋쌓기(Smithy_Brick) · 회벽 실금·빗물 얼룩(Smithy_Plaster) · 슬레이트 지붕(Smithy_Roof) · 낡은 널빤지(Smithy_Wood*) · 단조 쇠(Smithy_Iron) |
| 곰곰이 동굴 + 숲 입구 + 광석 바위 | 지층 바위(Cave_Rock* · Cave_Carve · CaveMouth_Stone/Patch) · 흙바닥 자갈·짚(Cave_Dirt) · 널빤지(Cave_Wood*) · 단조 쇠(Cave_Iron) |
| 거북선 | 널빤지(Ship_Wood* · Keel · Batten · Arena_Plank) · 육각 철판 등딱지 + 리벳 + 청록 녹(Ship_Shell — 색을 그림에 넣음) · 쇠 가시(Ship_Spike) · 돛 천(Ship_Sail) |
- 알베도 평균 0.8(대비를 키워 사실적인 음영) → 원래 재질 색보다 약 20% 어두움. 너무 어두우면 `norm1` 의 target 을 올림.
- 타일 길이는 `blender/lib.py REAL_TILES` = `real_texture_art.py TILE_M` = `CastleTextures.Real`(세 곳 같게). 고래 인형 머리(Whale_*)는 매끈하게 그대로.
- `CastleTextures` 는 이제 재질 복사본을 정적 캐시로 공유(광석 바위·거북선을 여러 번 만들어도 재질이 늘지 않음).

### NPC (조랭하프족 · 여왕 · 서릿발 장군 · 반란군) — 적용됨
- 몸: **보송한 물범 털** `SealFur_Albedo/Normal`(아래로 쓸린 털 1만 1천 올 + 세로 털 다발 + 끝은 밝게) — `tools/texture_art.py sealfur`. 몸 UV 는 원래 있던 회전체 UV(둘레 4 × 높이 2.4), Unity 타일 9.
- 목도리: **니트 천** `Knit_Albedo/Normal`(V 코 8 × 12단) — `texture_art.py knit`. 목도리에 UV 가 없어서 `box_uv(scarf, 0.12)` 추가(한 장 = 12cm), Unity 타일 1. 주민별 목도리 색은 그대로(Npc 의 MaterialPropertyBlock).
- 재질: MoominSetup 의 Joraeng · FrostGeneral · FrostRebel 프리팹(`Textured`). 여왕은 Joraeng 프리팹을 키운 것이라 같이 바뀜. **여왕 망토 무늬(사용자 사진)는 손대지 않음.**
- 모델 다시 내보내기: `build_joraeng.py [--frost|--rebel] --no-portrait`(새 옵션 — 초상화 원본 렌더를 건너뜀).
- 확인할 것(유니티): 메뉴 「3. 프리팹 만들기」 다시 실행 → 털 결 크기(타일 9) · 니트 코 크기(0.12m) · 털 범프(1.1).
- 남은 것: 여왕 장신구(망토 안감·흰 담비 털) · 사서 베레모 · 간수 가죽 같은 장신구 FBX 는 UV 가 없어 아직 민무늬.

### 보스 · 몬스터 (종류별) — 적용됨
| 대상 | 질감 | 재질(FBX) | 타일 |
|---|---|---|---|
| 곰곰이(SleepyBear) | 거친 털 RoughFur(길고 엉킨 가닥 · 뭉친 다발 · 뿌리 어둡게) | Bear_Fur/Dark/Cream/Stripe | 0.35m |
| 고래고래 · 임금님 · 돌고래 죄수 · 날파리 고래 | 매끈한 고무 Rubber(잔 모공 · 부드러운 주름 · 은은한 얼룩) | Whale_Blue/White/Dark/Pink · Fly_Blue/Belly | 0.8m |
| 물범 펫(Seal) | 매끈한 가죽 Rubber | Seal_Fur/Nose | 0.6m |
| 맨두 | 찐빵 반죽 Dough(보드라운 면 · 공기 구멍 · 밀가루 가루) | Mandu_Fur/Seam/Flipper | 0.4m |
| 콰르릉 대공 · 황제오리 · 미니 오리 | 깃털 Feather(엇갈려 겹친 깃 · 깃대 · 깃가지 결) | Duck_Feather/Belly · Emp_Feather · Mini_Feather | 0.25m |
| 서릿발 장군(+ 반란군 쇠) | 서리 낀 금속 FrostMetal(결 따라 긁힌 쇠 + 성에 결정) | Frost_Steel | 0.5m |
- 그림 `tools/texture_art.py roughfur|rubber|dough|feather|frostmetal` → `Models/Textures/*_Albedo/_Normal.png`.
- UV: `blender/lib.py CREATURE_TILES` — `export_all` 이 내보내기 직전 그 재질의 면에만 상자 투영 UV(다른 재질·다른 모델은 그대로). 모델 8개 다시 내보냄(애니메이션 수 그대로 확인).
- Unity: `MoominSetup.TextureCreatures`(프리팹 만들기 끝에서) — 프리팹을 열어 재질 이름으로 바꿈, 색은 원래 재질 색. 핑크큐브 · 그린볼런은 그대로.
- 얼음 갑옷(Frost_IceGlow)은 발광 재질이라 그대로. 임금님 금관·망토(Resources/Boss) · 고순신은 목록 밖.
- **주의**: `build_seal.py` 를 돌리면 펫 아이콘 `ItemIcons/pet_seal.png` 도 다시 그려짐(이번엔 원래 것으로 되돌림).
- 확인할 것(유니티): 메뉴 「3. 프리팹 만들기」 → 곰 털 굵기 · 깃털 크기(0.25m) · 고래 광택.
