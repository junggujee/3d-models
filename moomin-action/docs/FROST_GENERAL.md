# 서릿발 장군 · 고래 석방 → 삼국 동맹 (2026-12-09)

사용자 선택: 「석방 + 반대파 보스」 — 붙잡힌 고래들을 풀어 주면 세 나라가 손을 잡지만, 하프물범 강경파 보스가 석방을 막아선다.

## 이야기 사슬
| 순서 | 퀘스트 / 사건 | 누구 | 조건 → 결과 |
|---|---|---|---|
| ① | 「구름 위로 보내는 친서」(기존) | 여왕 → 황제 | 답신: 동맹은 고래들을 바다로 돌려보낸 뒤에 |
| ② | **「바다로 돌아가는 길」** `whale_release` | 여왕 | 레인보우 딸기 단서(도서관 「흩어진 전설의 책」)를 보여 주면 설득 → `release_order`. 단서가 없으면 도서관 사서를 알려 줌 |
| ③ | 노역장 방문 | 여왕 "지하 노역장으로 보내 주세요" | `CastleInterior.VisitDungeon` — 갇히지 않고 손님으로(출구 쇠창살 열림) |
| ④ | 명령서를 간수에게 | 간수 하프 | 완료 → 감방이 열림 → **「서릿발의 반란」** `frost_key` 수락 + 반란 난전 시작(아래 절) |
| ⑤ | 반란 난전 2막 | 고래 · 간수 · 근위병 ↔ 반란 하프 · 장군 | 2막 알현실에서 서릿발 장군을 꺾으면 승리 → `frost_key` 지급 |
| ⑥ | 열쇠를 여왕에게 | 여왕(승전 대화) | 고래 석방(`whales_freed`) + **「세 나라의 약속」** `triple_pact` 수락 → 대화가 닫히면 **선착장 방류 연출**(고래 60 마리가 다리 끝에서 바다로 — `World/WhaleSeaRelease.cs`) |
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

## 서릿발의 반란 — 고래 vs 반란 하프 난전 (사용자 요청)
여왕이 고래 석방을 허가 → 간수가 감방을 열자 석방에 반대한 서릿발 장군의 반란 하프들이 들이닥침. 민미는 고래 편.
사용자 선택: 전장 = **노역장 → 알현실 2막** · 규모 = **고래 20 vs 반란 16** · 장군 = **증원이 끝나면 등장** · 간수와 여왕 근위병 3 도 아군.

- 흐름: 여왕 「바다로 돌아가는 길」(release_order) → 간수 "감방을 열어 주세요!" → TurnIn + 「서릿발의 반란」(FrostKey, giver 여왕) 수락 → 대화가 닫히면 `RebellionBattle.Begin`
  - 1막 노역장: 돌고래 20 + 간수 ↔ 반란 선봉 6(출구 계단 Mark_ExitGate) → 2 이하면 증원 2 → 전멸 → 3초 뒤 암전, 알현실로
  - 2막 알현실: 살아남은 고래 + 간수(1막에서 살았으면) + 근위병 3 이 왕좌 앞 ↔ 본대 5(정문 Mark_ExitDoor) → 증원 3 → 증원이 다 나오면 서릿발 장군(`FrostGeneral.SetupBattle` — 대화 없이 보스바 전투, 고래도 노림)
  - 승리 = 장군 격파: 남은 병사 항복(팀 Player · 슬픈 몸짓 · 사라짐) · 서릿발 열쇠 지급 · 여왕 승전 대화 `RebellionStory.Victory` → "서릿발 열쇠를 바친다" = `RebellionBattle.Conclude`(TurnIn · FreeWhales · 「세 나라의 약속」) → 고래들이 정문으로 우르르 → 선착장 방류 연출(아래 절) · 삐진 장군은 노역장에
  - 패배 = 살아 있는 고래 3 이하: 간수 대화 `RebellionStory.Retry` → 다시(1막 20마리 / 2막 시작 때 수, 최소 12 · 민미 회복) 또는 물러남(돌고래 죄수 다시 · 간수 "다시 막자!")
  - 저장·불러오기로 끊기면 간수에게서 1막부터 다시. 열쇠를 가진 채면 여왕 메뉴 "서릿발 열쇠를 바친다"
- 규칙 `Crafting/RebellionMath.cs`(status_tests): 수 · 증원 시점 · 장군 등장 · 막 승리 · 재도전 고래 수 · 아군 피해/간격/체력(돌고래 6/2.2초/60 · 간수·근위병 9/1.8초/160·140) · 상대 점수(민미 ×0.8) · 추적 줄
- 반란 하프 병사 `blender/build_joraeng.py --rebel` → Models/FrostRebel.fbx(장군 몸·클립 그대로, 작은 쇠 투구 + 고드름 하나 + 붉은 반란 띠 · 어깨띠 · 붉은 목도리, 망토·얼음 날개 없음) · 초상화 rebel_* · 프리팹 FrostRebel(체력 150 · ×1.1 · minWave 999) · 기술 REBEL_THRUST/REBEL_SWEEP
- 적의 상대 고르기 `EnemyBrain.pickTarget`(없으면 예전처럼 플레이어). 아군 `World/SkirmishAlly.cs`(팀 Player + Pet 레이어 캡슐 → 적 공격이 맞음, NavMesh 없이 레이로 걷기/콩콩, 박치기는 `TakeDamage`+`AddStagger`)
- 추적 줄 `Quests.Tracker` 맨 위 "⚔ 서릿발의 반란 — 1막 노역장 · 고래 14/20 · 반란군 5"

### 시작 · 승리 · 패배 연출 + 바다로 돌려보내기 (사용자 요청 "잘 마무리 · 고래들은 대규모로 바다로 통통 튀어 들어감")
- 시작: 쿵(Rumble · 흔들림) + 1막 동안 노역장 천장 붉은 경보등(`RebellionBattle.Alarm` — 재도전 때 다시 켬) → 선봉 6 이 다 내려오면 대화 `RebellionStory.Vanguard`(반란 병사 → 간수 → 돌고래 1번, 줄마다 초상화 `DialogueExt.By`) → 닫히면 `RebellionBattle.Battle` "전투 개시 — 고래를 지켜라!" · 2막 첫 물결 땐 병사 외침(Toast)
- 장군 2막 외침은 알현실용(`FrostGeneral.BattleLines` · 필살기 "이 알현실을 통째로 얼려 주마")
- 승리: 장군이 쓰러지면 느리게(`HitStop.Do(1.3, 0.25)`) + 쾅 + 얼음 조각 → 병사 항복 + 항복 외침 3 → 여왕 승전 대화 앞에 장군의 패배 두 줄(초상화 frost) → 열쇠를 바침(`Finish` → `Conclude` → `WhaleSeaRelease.Queue`) → 고래들이 정문으로 우르르(1.8초) → 암전 속 `RebellionBattle.Shutdown`
- 패배: 느리게(0.9초 · 0.3) + 반란군 Shout · "고래들을 다시 감방으로!" → 남은 고래가 0.3초마다 하나씩 붉은 불꽃과 함께 끌려감 → 간수 재도전 대화
- **선착장 방류** `World/WhaleSeaRelease.cs`(대화가 닫힌 뒤 시작 · 여왕 메뉴로 열쇠를 바쳐도 같음):
  - 민미 = 다리 끝 왼쪽 H(42.5, -4) · 입력 잠금 · 배웅하는 간수(손 흔들기) · 카메라 4컷(다리 옆 → 다리 끝 → 바다에서 크게 → 바다 쪽으로)
  - 고래 `RebellionMath.ReleaseCount` 60 마리, 0.12초 간격: 해변 쪽 a -6~-2 에서 다리를 통통(한 번 1.0~1.25m · 0.3초 · 납작 늘어남) → 다리 끝에서 부채꼴(b -1.6~4.2) → 도약(`RebellionMath.LeapHeight/LeapSlope` 포물선 · 높이 2~3m · 5마리 중 1마리 공중제비) → 첨벙 → 잠겼다 떠올라 물 뿜기(60%) → 바다 쪽으로 통통 헤엄(물거품) 5~7초 → 사라짐
  - 철썩이 · 간수 외침 6줄(Toast) · 3초 뒤부터 아무 키 = 건너뛰기(암전) · 끝: "고래들이 바다로 돌아갔다!" → 배웅 대화 `RebellionStory.Farewell`(돌고래 1번 · 간수 · 철썩이) → 민미는 선착장에 남음(「세 나라의 약속」 진행 — 열기구로 황제에게)
  - 좌표 = build_seaside.py 의 H(a, b, c), 1m = |Mark_HarborSea − Mark_Harbor| / 60 · 다리 높이는 아래로 쏜 레이 · 해수면 `Ocean.SurfaceAt`. 선착장이 없으면 알림만
- 이후 대사: 철썩이 인사(방류 회상) · 간수(코끝이 찡) 추가

### 테스트 · 균형(사용자 요청 "구체적으로 잘 작동하는지 테스트")
Unity 가 없는 컨테이너라 세 단계로 확인.
1. **이름 대조**: 쓰는 마크 6개(Mark_DungeonCenter/ExitGate/Jailer · HallCenter/Throne/ExitDoor) · 리소스(JailerHelmet·JailerKeys·DolphinPickaxe·DolphinStripes) · 애니메이터 상태 · FrostRebel.fbx(클립 21개 · 메시 5개 전부 스킨 · 가중치 없는 점 0).
   → 고친 것: 조랭하프 애니메이터엔 Idle/Walk 상태가 없고 `Speed` 로 섞는 Locomotion 이라 아군 하프가 미끄러지듯 움직였음(SkirmishAlly.Loop) · 돌고래 프리팹의 몸길이 캡슐을 덮어쓰던 것.
2. **흐름 시나리오**(`RebellionFlow` — 막 흐름을 순수 C# 로 빼서 RebellionBattle 이 그대로 씀, status_tests 20개).
   → 고친 것: 첫 무리가 걸어 들어오는 2.5초 동안 "살아 있는 반란군 0" 이 증원 조건에 걸려 증원이 처음에 바로 나오고, 2막에선 **장군이 시작하자마자** 나오던 버그(Pending = 알렸지만 아직 안 나온 수).
3. **난전 시뮬레이션** `tools/rebellion_sim`(`dotnet run -c Release -- 300` — 실제 RebellionFlow/RebellionMath · LevelMath · EquipmentMath 를 그대로 컴파일, 0.05초 단위 2D 전투).
   → 고친 것: ① 장군의 빙하 내려찍기(광역 4.2m) 한 번에 뭉친 고래 18마리가 전멸 → 광역은 아군에게 ×0.35(`CombatResolver.ApplyHit`) · 장군은 민미를 훨씬 더 노림(×0.35) · 고래는 장군을 노리지 않고 병사만(장군만 남으면 물러나 응원)
   ② 고래 박치기마다 병사가 움찔해 꼼짝 못 함 → 1막을 구경만 해도 이김 → 박치기는 피해만(`LoseHealth`) · 경직 ×0.4
   ③ 레벨이 오를수록 어려워짐(반란군만 레벨 비례) → 아군 체력·박치기도 같은 레벨 곡선(`AllyHealth/AllyDamage(종류, 레벨)`)
   ④ 아군 레벨 1 → 반란군 코인 위력 +3 → 아군 레벨 = 민미 레벨
   ⑤ 돌고래 기본 체력 60 → 18(× 레벨 비율, Lv15 ≈ 31): 열심히 싸워도 고래를 절반쯤 잃는 긴장감
- 최종(가정: "보통" = 받는 피해 70% · 장군 기술 40%(예고를 보고 피함) · 물약 3, "잘함" = 무기 ×1.45 · 50% · 30%):
```
서릿발의 반란 시뮬레이션 — 프로필마다 300번 (재도전은 막마다 최대 3번)
Lv  민미        첫판승리  최종승리  민미사망  1막뒤고래  끝고래(승리시)  평균시간
 8  구경만 함           0%        0%        0%       -1.0           -1.0       86초
 8  보통             43%       47%       48%       15.5            8.4      120초
 8  잘함            100%      100%        0%       16.9           11.5      104초
15  구경만 함           0%        0%        0%       -1.0           -1.0       90초
15  보통             91%       95%        0%       16.1            9.6      119초
15  잘함            100%      100%        0%       18.0           13.7       98초
25  구경만 함           0%        0%        0%       -1.0           -1.0       87초
25  보통             97%       98%        0%       16.9           11.2      115초
25  잘함            100%      100%        0%       17.9           13.6       97초
```
- 읽는 법: 구경만 하면 언제나 1막에서 짐(패배 조건이 살아 있음) · 보통 실력이면 첫 판 90%대, 고래 약 10마리가 살아 돌아감 · Lv8 은 장군(최소 12레벨) 자체가 버거움(단독 보스전과 같은 난이도).
- 단순화(실제와 다른 점): 지형·길막힘 없음, 반란군의 방어·회피 없음, 민미의 회피·방어는 받는 피해 비율로 대신함. 값을 바꾸면 시뮬레이션을 다시 돌려 이 표를 고칠 것.
