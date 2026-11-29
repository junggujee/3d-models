# 고래바다왕국 전투 함선 — 거북선

계획: 바다로 맵 밖(원판 밖 먼바다)까지 나가려는 플레이어를 막는 **강력한 보스** 시스템. 그 첫 단계로 고래바다왕국의 전투 함선 거북선 모델을 만듦.
참고 그림: `docs/refs/turtle_ship_ref.jpg`(거북선 옆모습) · `docs/refs/turtle_ship_whalehead_ref.jpg`(뱃머리 = 파란 고래 인형 머리).

## 모델 — `blender/build_turtle_ship.py [--preview]` → `Resources/World/TurtleShip.fbx` · `exports/TurtleShip.blend`
로컬 좌표: 원점 = 배 가운데 해수면 · 앞 = Blender -Y(Unity +Z) · 길이 44m · 폭 18m · 갑판 높이 3.0m.
| 물체 | 내용 |
|---|---|
| TurtleShip_Hull | 배 몸통(단면 로프트, 면 방향을 바깥으로 직접 맞춤 — 용골 · 진한 아랫단 · 창 띠) |
| TurtleShip_Deck | 갑판(위를 보는 면) |
| TurtleShip_Body | 안쪽 뱃전 벽 · 난간 · 네모 창 · 둥근 포구 · 노 24 · 돛대 2(대나무 살 돛) · 검은 깃발 3 · **뱃머리 고래 머리**(파란 머리 · 튀어나온 주둥이 · 하얀 턱 · 초승달 웃는 입 + 분홍 혀 · 검은 눈 · 작은 지느러미·귀) · 고물 고래 꼬리 · **격투장** |
| TurtleShip_ShellL / ShellR | 등딱지 두 쪽(진한 육각 판 무늬 · 가시 · 안쪽 나무 면 · 가장자리 테). **원점 = 경첩**(뱃전 위 x = ∓8.75, z 4.45, 배 길이 방향) |
| TurtleShip_Collision | 갑판 판 · 뱃전 벽(높이 2.4 — 바다로 못 떨어짐) · 몸통 · 뱃머리 |

격투장: 갑판 가운데(0, -1.5) 반지름 7m 판 바닥 · 고리 무늬 3 · 가운데 고래 문장 · 밧줄 기둥 8(앞뒤 두 곳은 드나드는 길) · 횃불 4.
표시: `Mark_ArenaCenter` · `Mark_BossSpawn` · `Mark_PlayerArrive` · `Mark_HingeL/R` · `Mark_Bow` · `Mark_Stern` · `Mark_ShipTorch_1..4`.

## 등딱지 열림(전투 시작 연출용)
- 두 쪽이 가운데 선에서 갈라져 양옆 경첩을 축으로 바깥으로 젖혀짐: Blender 에서 ShellL 은 Y 축 -115°, ShellR 은 +115°(미리보기 turtle_ship_open.png).
- Unity: 각 물체의 로컬 회전을 **배 앞뒤 축**(Blender Y → FBX 변환 뒤 Unity 의 앞뒤 축) 기준으로 0 → ∓115° 보간하면 됨. 돛대는 가운데 틈에 있어 열릴 때 걸리지 않음.

미리보기: `previews/turtle_ship_side|bow|open|arena.png`.

## 등장 연출 — `World/TurtleShipEncounter.cs` (GameManager: Palace 다음 Ensure)
스토리보드: `blender/render_turtle_encounter.py` → `previews/turtle_encounter_storyboard.png`(같은 모델로 4단계).
1. **감지**(0.5초마다): 헤엄 중이거나 통통배를 모는 중 · 용궁 돔 밖 · 섬 중심(Ocean.islandCenter)에서 `islandRadius + FarMargin(280m)` 넘음 · 쿨타임(90초) 지남. (용궁은 약 751m라 걸리지 않음, 통통배 한계는 HarborSea 에서 900m)
2. **등장·돌진**: 플레이어 기준 바깥쪽 ±55° 방향 95m 에 생성 → 경고 알림("고래바다왕국 영해 — 전투 북소리") → 초당 45°로 방향을 틀며 시속 24m/s(통통배 최고 12)로 쫓아옴 · 뱃머리 물보라 · 잔흔들림. 이때는 아직 조작 가능(도망쳐도 더 빠름).
3. **쾅!**: 뱃머리(Mark_Bow)가 6.5m 안(또는 14초) → 입력 잠금(`InputAdapter.Locked`) · 통통배 밀려나며 돎(`Boat.Knock`) · 큰 물보라 · 강한 흔들림 · 전투 알림 · 카메라는 부딪힌 자리 옆(`ThirdPersonCamera.Cinematic`).
4. **등딱지 열림**: 1.3초 뒤 카메라가 배 옆 62m · 위 34m 로 멀리 빠짐 → 1.1초 뒤 2.8초 동안 ShellL/R 이 경첩(원점)을 축으로 배 앞뒤 축 기준 115° 바깥으로 열림(열리는 방향 부호는 렌더러 위치로 자동 판정) · 먼지 · 덜컹 흔들림 · 갑판 횃불 점광원이 켜짐.
5. **격투장으로**: 화면 어두워짐 → 통통배에서 내림 · 헤엄 끝 · Mark_PlayerArrive 에서 격투장 가운데를 보고 섬 → 카메라 복귀 · 입력 풀림 · 알림 「거북선 격투장」 · `TurtleShipEncounter.ArenaReady` 사건(**보스는 여기에 붙일 예정**).
6. 격투장 고물 쪽 갑판의 문 "작은 배를 타고 선착장으로 돌아가기"(SeaGate) → 선착장 + 통통배도 선착장으로(`Boat.ReturnHome`) · 거북선 사라짐 · 쿨타임. 배에서 150m 넘게 떨어지면(되살아남 등) 자동 정리.
- 연출·격투장 동안 웨이브 멈춤(`TurtleShipEncounter.Busy`). 배는 파도에 맞춰 살짝 흔들림(Bob).
- `InputAdapter.Locked`: 이동·시점·공격·회피·방어·스킬·상호작용·헤엄·퀵슬롯 입력이 모두 0(메뉴 입력은 그대로) — 다른 연출에도 재사용.

## 남은 것
- 격투장 보스(누구 · 기술) — 사용자와 정한 뒤 `ArenaReady` 에 붙임. 갑판에는 NavMesh 가 없음(배가 실행 중에 생김) → 보스가 NavMeshAgent 를 쓰면 런타임 굽기 필요.
- 북소리 등 소리는 아직 없음(게임에 오디오 체계 없음 — 알림 글로 대신).
