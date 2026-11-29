# 곰곰이의 동굴 (거대한 곰의 동지)

사용자 참고 그림: `docs/refs/bear_cave_mouth_ref.jpg`(숲속 만화풍 돌무더기 입구) · `docs/refs/bear_cave_plan_ref.png`(단면 설계도: 입구 → 채석장 → 하강 → 종간 → 보스의 방, 0m → -50m).

## 모델 — `blender/build_bear_cave.py [--preview]`
| 파일 | 내용 |
|---|---|
| `Resources/World/BearCaveMouth.fbx` | 로컬(원점 = 입구 바닥, 앞 = Blender -Y → Unity +Z). 회갈색 바위 아치 · 까만 입 · 덤불 · 충돌 `BearCaveMouth_Collision` · `Mark_CaveEnter` |
| `Resources/World/BearCave.fbx` | 맵 좌표 하늘(원점 Blender (150, -250, **520**) — 지형 레이(400m)보다 위). 바닥 `BearCave_Floor`(충돌 겸) · 벽 `BearCave` · 충돌 `BearCave_Collision` |
| `Resources/World/OreRock.fbx` | 광석 박힌 바위(동굴 · 산·숲 공용) |

구역(x = 동굴 안 거리 m): ① 입구 방 0~14(햇빛 틈 · 이끼 · 나무 계단) ② 채석장 22~54(-8m 턱 비계 · -15m 바닥 · 레일 · 광차 · 도르래 · 등불) ③ 하강 54~80(폭 3.4m 좁은 돌계단 통로, -15 → -30m) ④ 종간 80~112(종유석·석순 · 계단식 청록 물웅덩이 + 폭포 · 나무 다리 · 가시 함정 4) ⑤ 보스의 방 124~160(반지름 16.5m · 동심원 새김 바닥 · 횃불 · 벽의 거대한 곰 부조 · **곰곰이의 큰 침대**: 길이 6m · 곰 귀 머리판 · 큰 베개 · 체크무늬 이불 `BearCave_BlanketOn`(몸 모양으로 불룩)/`BearCave_BlanketOff`(발치에 둘둘) — Unity 가 잘 때/깼을 때 바꿔 보여 줌).
구역 경계(SEAMS)의 막음벽: 폭·천장 높이가 갑자기 바뀌는 곳에 바위 + 충돌 상자(없으면 하늘이 보이고 밖으로 걸어 나감).

표시: `Mark_CaveArrive/ArriveLook/Exit` · `Mark_BearBoss/BearLook`(침대 앞 바닥 = 깼을 때 자리) · `Mark_BearBed/BearPillow`(누울 자리 · 머리 끝) · `Mark_CaveCenter_1..5` · `Mark_CaveRock_1..15` · `Mark_Trap_1..4` · `Mark_CaveLamp_*` · `Mark_CaveTorch_*` · `Mark_Sky`.
미리보기: `previews/bear_cave_mouth|quarry|pools|boss|bed.png`. 초상화 `blender/render_bear_portrait.py` → `gomgomi_normal.png`(실제 모델, 졸린 눈).

## 런타임
- `World/BearCave.cs` — GameManager 가 CastleInterior 다음, NavMesh 전에 `BearCave.Ensure(this)`.
  - 입구: SpawnPoints nature 중 정한 숲 자리(`Forest` 배열 순서, 평평한 곳) → 광장 쪽을 바라봄. SeaGate 로 ↔ 입구 방.
  - **탈옥 루트**: 구래성 지하 광산 노역장 구석(`Mark_Rock_16` 바깥 1.7m)의 숨은 포탈 `EscapePortal`(6m 안에서만 보랏빛 소용돌이가 보임) → 동굴 채석장(한 방향). 지나가면 `CastleInterior.Escape()` = 수감 끝(곡괭이는 몰래 챙김).
  - 광석 바위 15: `MineRock`(prison 끔 · 맨손 3번 · 광석 2번 굴림 · 돌덩이 없음 · 40초 뒤 다시).
  - 가시 함정 `SpikeTrap`: 3.2초 주기 · 0.45초 예고(덜컹 · 돌가루) · 솟을 때 위에 있으면 최대 체력 8%.
  - 동굴 안 = 웨이브 멈춤(`BearCave.Inside`).
- 곰곰이 = **기존 중간 보스 코드 그대로**(`EnemyCombatController.ConfigureBearBoss` — 체력 ×5 · 위력 ×1.25 · 문장 Bear · 드롭 사골곰뼈 2 + 곰기름 1~2) + `World/BearSleeper.cs`(잠 ↔ 전투).
  - 잠: 플레이어 편 · 보스바 끔 · 침대에 등을 대고 누움(visual 회전 = LookRotation(위, 베개 쪽) → 바운드로 매트리스 위 · 머리 끝을 Mark_BearPillow 에) + 이불 덮음 · 숨 쉬듯 오르내림 · 베개 위 Z z z · 애니메이터 0.35배.
  - F 대화 `Story/BearStory.cs`: "…겨울잠을 방해하지 마라 곰… 자야한다 곰…" → 다시 잠듦 → 선택지 **곰을 흔들어 깨운다**(대화가 닫히면 전투) · **곰곰이를 쓰다듬기**(곰꿀 `bear_honey` 1 + 광석에서 나오는 꿀 `honey` 1, 한 마리당 한 번) · 물러난다.
  - 전투 중 플레이어가 동굴을 나가거나 40m 넘게 멀어지면 체력을 채우고 다시 잠듦.
  - 쓰러지면 기존 드롭 → 4.5초 뒤 **지친 곰곰이**(싸우지 않음 · 충돌 없음 · 쓰다듬기로 곰꿀 한 번 더) → `BearCave.RespawnSeconds`(**10분**) 뒤 새 곰곰이(잠든 채).
- 산·숲 광석 바위 `World/OreNodeSpawner.cs`(NavMesh 뒤): peaks + nature 자리마다 시작 18% · 최대 6 · 150초마다 35% 로 플레이어에게서 30m 넘게 떨어진 빈 자리에 하나 · 맨손 4번 · 광석 1 · 캐면 사라짐.
- 아이템 `bear_honey` 곰꿀(소모품 A, 체력 +80) — 아이콘 `render_item_icons.py`(곰 얼굴 꿀단지).

## 설정(세계관)
- 끼룩 전쟁: 오래전 고래족과 하프물범이 바다를 두고 싸움. 하프프 근위대가 그물·얼음 창으로 막아 냈고 셀 수 없이 많은 고래가 하프프에 붙잡힘 → 그 뒤로 고래 말("끼룩")을 하면 지하 광산으로 보내는 것이 하프프의 법. 여왕 왕국 소개(`QueenStory`)·돌고래 죄수(`DolphinStory`) 대사에 반영.
