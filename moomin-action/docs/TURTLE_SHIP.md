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

## 다음 단계(예정)
- 먼바다 경계 감지 → 거북선 등장 → 플레이어를 갑판 격투장으로 → 등딱지 열림 연출 → 보스전. 보스·기술은 사용자와 정한 뒤.
