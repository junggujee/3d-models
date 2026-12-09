# 서릿발 장군 · 고래 석방 → 삼국 동맹 (2026-12-09)

사용자 선택: 「석방 + 반대파 보스」 — 붙잡힌 고래들을 풀어 주면 세 나라가 손을 잡지만, 하프물범 강경파 보스가 석방을 막아선다.

## 이야기 사슬
| 순서 | 퀘스트 / 사건 | 누구 | 조건 → 결과 |
|---|---|---|---|
| ① | 「구름 위로 보내는 친서」(기존) | 여왕 → 황제 | 답신: 동맹은 고래들을 바다로 돌려보낸 뒤에 |
| ② | **「바다로 돌아가는 길」** `whale_release` | 여왕 | 레인보우 딸기 단서(도서관 「흩어진 전설의 책」)를 보여 주면 설득 → `release_order`. 단서가 없으면 도서관 사서를 알려 줌 |
| ③ | 노역장 방문 | 여왕 "지하 노역장으로 보내 주세요" | `CastleInterior.VisitDungeon` — 갇히지 않고 손님으로(출구 쇠창살 열림) |
| ④ | 명령서를 간수에게 | 간수 하프 | 완료 → **「서릿발 장군의 열쇠」** `frost_key` 수락 + 노역장 가운데에 장군 등장 |
| ⑤ | 서릿발 장군 보스전 | 장군 | 꺾으면 `frost_key` + 서릿발 조각 |
| ⑥ | 열쇠를 간수에게 | 간수 하프 | 감방이 모두 열림 → 돌고래들이 기뻐 뛰다가 출구로 사라짐(`whales_freed` — 이후 노역장에 돌고래를 세우지 않음) + **「세 나라의 약속」** `triple_pact` 수락 |
| ⑦ | 황제에게 소식 | 황제오리 | "붙잡혔던 고래들이 바다로 돌아갔어요" → `alliance_pact` + 폭풍 망토(없으면) |
| ⑧ | 서약서를 여왕에게 | 여왕 | 옥새 → 삼국 동맹 · 다음 이야기 예고: "세 친구가 처음 만난 바다"(레인보우 딸기 지도의 일곱 빛깔 점) |

기록(퀘스트와 별개): `frost_defeated` · `whales_freed`. 아이템: `release_order` · `frost_key` · `alliance_pact`(열쇠) · `frost_shard`(재료) · `sword_rime`(제작 무기).

## 서릿발 장군
- 구래성 광산 감독관 하프물범. 끼룩 전쟁 때 부하들이 고래 꼬리에 날아간 일로 고래라면 이를 감. 말투 "~다!" · 꺾인 뒤 "흥"(삐짐) — `Story/FrostGeneralStory.cs`(Intro · Rechallenge · Defeat · Sulk)
- 모델 `blender/build_joraeng.py --frost [--preview]` → `Models/FrostGeneral.fbx`(조랭하프 몸 + 장비를 직접 묶음: FrostHelmet@head · FrostArmor@body(가슴판 눈꽃 문장 · 어깨 판 · 허리띠 · 남색 망토 + 흰 털 깃) · FrostSpear@flip.R) + 초상화 frost_*(`tools/portrait_art.py frost` — 찌푸림 troubled = Windup 자세) · 미리보기 previews/frost_general_*.png · frost_portraits_sheet.png
- 전투 클립(이 옵션일 때만 추가 — Joraeng.fbx 는 그대로): Run17 · Windup20 · Attack1 24(찌르기, 타격 11) · Attack2 24(휘두르기 11) · Attack3 30(뛰어 내려찍기 13) · Shout34(호령 14) · Guard12(루프) · Dodge20 · Hit18 · Death40
- 프리팹 FrostGeneral(`MoominSetup.BuildMonster` × 1.5 · 체력 1300 · 경직 420 · 파랑 · minWave 999) · 문장 BossEmblem_FrostGeneral(`tools/boss_bar_art.py frost`)
- 런타임 `World/FrostGeneral.cs` ← `CastleInterior.SpawnFrostGeneral`(퀘스트 중 = 싸울 장군 · 꺾은 뒤 = 삐진 NPC, F 대화 · 재대결). 열쇠를 줍기 전에 다시 불러오면 다시 싸워 열쇠가 또 떨어짐

### 규칙 `Crafting/FrostGeneralMath.cs`(순수 C#, status_tests)
- 얼음 갑옷 0~3겹: 겹마다 받는 피해 -15%(`CharacterStats.equipDamageReduction`) · 합에서 지면 -1 · 경직이 깨지면 0 · 14초마다 +1(2단계 10초) · 한파 호령 = 3
- 냉기(민미) 0~5: 장군 기술이 맞을 때마다(기술마다 한 번) +1, 고드름 비 +2 → 5 = 1.6초 얼어붙음(`ICombatant.Stagger`) → 0. 6초 안 맞으면 1씩 녹음
- 고드름 투척 수 = 3 + 깨진 겹 수(공용 에셋 대신 사본의 projectileCount)
- 50% → 2단계(한파 호령 바로 + 눈보라 휘몰이 · 고드름 비, 이동 +15%) · 25% → 만년설 감옥(한 번, 1.4초 뜸)

### 기술 FROST_*(`SkillLibrary`)
| id | 이름 | 내용 |
|---|---|---|
| FROST_THRUST | 서릿발 찌르기 | 2코인 찌르기 · 합 가능 · 침잠 |
| FROST_SWEEP | 빙결 휘두르기 | 220° 2코인 · 합 가능 |
| FROST_SLAM | 빙하 내려찍기 | 원 4.2m · 합 불가 · 충격파 |
| FROST_ICICLE | 고드름 투척 | 투사체 3~6 부채꼴 |
| FROST_SHOUT | 한파 호령 | 2단계 · 원 6m · 갑옷 3겹 회복 · 침잠 + 위력 감소 |
| FROST_BLIZZARD | 눈보라 휘몰이 | 2단계 · 원 5m 4번 |
| FROST_RAIN | 고드름 비 | 2단계 · 포물선 6발 · 냉기 +2 |
| FROST_GLACIER | 만년설 감옥 | 필살기 · 원 6m · 방어 불가 · 합 불가 · 회피 가능 |
