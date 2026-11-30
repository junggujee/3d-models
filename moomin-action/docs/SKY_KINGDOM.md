# 천상국 — 구름 위에 뜬 번개오리의 왕국

사용자 참고 그림: `docs/refs/sky_kingdom/01~09`(성 외관 · 메인홀 · 성 안 광장 · 복도 · 영주의 거처) · 영주 모양 `docs/refs/thunder_duck_plush_ref.jpg`(노란 오리 인형).
정한 것(사용자): 자리 = 구름 위에 뜬 섬 · 영주 = **천둥번개 오리** · 가는 법 = **풍선고래 열기구**.

## 모델
| 스크립트 | 출력 | 내용 |
|---|---|---|
| `blender/build_sky_kingdom.py [--preview]` | Resources/World/SkyKingdom.fbx | 맵 좌표 하늘. 섬(OI = (-260, 260, 700)): 구름 받침 · 풀밭 · 대리석 길 · 촛대 가로등 · **열기구 착륙장** · 넓은 계단 · 성 외관(01: 흰 벽 + 금 띠 · 아르데코 탑 둘(3단 · 금 모서리 · 파란 띠) · 둥근 탑 둘 위 **오리 기사 석상** · 금빛 기하학 대문 + 번개 문장 · 파란 깃발 · 양 날개). 실내(ON = (700, 700, 900) — 바깥과 안 만남): A 메인홀(02·03: 격자 대리석 · 둥근 상감 메달 · 2층 회랑 + 금 난간 · **가운데 한 줄 → 층계참 → 양쪽으로 갈라져 회랑으로 오르는 대계단**(붉은 카펫) · 크리스털 샹들리에 3 · 오리 흉상 · 금 격자 천장 + 천창) → B 복도(05~07: 남색 무늬 카펫 · 하늘빛 유리 천장 · 거울 · 커튼 창 · 촛대 · 흰 소파 · 꽃) → C 성 안 광장(04: 격자 바닥 · 금 기둥 · **분수** · 초록 소파 응접 자리 · 큰 시계 · 나무 문) → D 영주의 거처(08·09: 살구빛 벽 + 금 액자 · 가죽 소파 · 붉은 융단 · **벽난로 + 둥근 거울** · 샹들리에 · 당구대 · 그림) |
| `blender/build_thunder_duck.py [--preview] [--portrait]` | Models/ThunderDuck.fbx · 초상화 duck_normal | 영주 **콰르릉 대공**: 노란 오리 인형(사용자 사진 — 큰 둥근 머리 · 검은 점 눈 · 옆으로 튀어나온 주황 부리 · 통통한 몸 · 뾰족 꼬리 · 작은 날개) + 번개 볏(빛남) · 번개 가시 금관 · 어깨 망토(먹구름빛 + 노란 번개 · 금 테) · 번개 홀(먹구름 + 빛나는 번개). 키 약 2.1m. 클립 Idle · Walk · Talk · Yes · No · Laugh · Thunder |
| `blender/build_whale_balloon.py [--preview]` | Resources/World/WhaleBalloon.fbx | 풍선고래 열기구: 대장장이와 같은 살구색 풍선 고래(점 눈 · 웃는 입 · 볼 · 지느러미 · 꼬리 · 분수) + 노끈 · 버들 바구니 · 모래주머니 · 버너 불꽃. Mark_Basket · Mark_Step |
미리보기: `previews/sky_exterior|island|hall|corridor|plaza|lord_room.png` · `thunder_duck_*.png` · `whale_balloon.png`

## 런타임
- `World/SkyKingdom.cs`(GameManager: CastleInterior 다음 · NavMesh 전 Ensure): 충돌 · 빛 재질 · 점광원(샹들리에 · 천창 · 분수 · 벽난로) · 섬과 실내 NavMesh(Extra) · 성 대문 ↔ 메인홀 정문(SeaGate) · 영주 생성 · 열기구 두 대 · 천상국 안 웨이브 멈춤(`Inside`).
- `World/WhaleBalloonRide.cs`: 마을 대장간 마당(Smithy Mark_Yard 바깥 6m) · 섬 착륙장. 바구니 앞에서 F, 또는 **풍선고래 대장장이 대화 "천상국에 데려다줘 (열기구)"** → 화면 어둡게 → 바구니에 탐 → 4.5초 둥실 떠오름(버너 불꽃 · 입력 잠금 · 옆에서 비추는 연출 카메라) → 화면 어둡게 → 도착지 하늘 26m 에서 3.8초 내려앉음 → 내림. 비행 중 웨이브 멈춤(`Busy`).
- `World/ThunderDuckLord.cs` + `Story/ThunderDuckStory.cs`: 영주의 거처 벽난로 앞. 처음 다가가면 "콰르릉!!" 번개(빛 번쩍 · 불꽃 · 흔들림) · F 대화(말끝 "꽥" · 천상국 이야기 · 아래 세상(끼룩 전쟁 · 고순신) 이야기 · 번개 보여 주기). 프리팹 Resources/Npc/ThunderDuck = GameManager.thunderDuckPrefab(MoominSetup).

## 다음에 할 수 있는 것
- 영주 퀘스트 · 오리 기사 석상 보스(성문 수호자) · 천상국 상점/보상 · 월드맵 핀.
