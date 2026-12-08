# 천상국 — 구름 위에 뜬 번개오리의 왕국

사용자 참고 그림: `docs/refs/sky_kingdom/01~09`(성 외관 · 메인홀 · 성 안 광장 · 복도 · 영주의 거처) · 영주 모양 `docs/refs/thunder_duck_plush_ref.jpg`(노란 오리 인형).
정한 것(사용자): 자리 = 구름 위에 뜬 섬 · 영주 = **천둥번개 오리** · 가는 법 = **풍선고래 열기구**.

## 모델
| 스크립트 | 출력 | 내용 |
|---|---|---|
| `blender/build_sky_kingdom.py [--preview]` | Resources/World/SkyKingdom.fbx | 맵 좌표 하늘. 섬(OI = (-260, 260, 700)): 구름 받침 · 풀밭 · 대리석 길 · 촛대 가로등 · **열기구 착륙장** · 넓은 계단 · 성 외관(01: 흰 벽 + 금 띠 · 아르데코 탑 둘(3단 · 금 모서리 · 파란 띠) · 둥근 탑 둘 위 **오리 기사 석상** · 금빛 기하학 대문 + 번개 문장 · 파란 깃발 · 양 날개). 실내(ON = (700, 700, 900) — 바깥과 안 만남): A 메인홀(02·03: 격자 대리석 · 둥근 상감 메달 · 2층 회랑 + 금 난간 · **가운데 한 줄 → 층계참 → 양쪽으로 갈라져 회랑으로 오르는 대계단**(붉은 카펫) · 크리스털 샹들리에 3 · 오리 흉상 · 금 격자 천장 + 천창) → B 복도(05~07: 남색 무늬 카펫 · 하늘빛 유리 천장 · 거울 · 커튼 창 · 촛대 · 흰 소파 · 꽃) → C 성 안 광장(04: 격자 바닥 · 금 기둥 · **분수** · 초록 소파 응접 자리 · 큰 시계 · 나무 문) → D 영주의 거처(08·09: 살구빛 벽 + 금 액자 · 가죽 소파 · 붉은 융단 · **벽난로 + 둥근 거울** · 샹들리에 · 당구대 · 그림) |
| `blender/build_thunder_duck.py [--preview] [--portrait]` | Models/ThunderDuck.fbx · 초상화 duck_normal | 영주 **콰르릉 대공**: 노란 오리 인형(사용자 사진 — 큰 둥근 머리 · 검은 점 눈 · 옆으로 튀어나온 주황 부리 · 통통한 몸 · 뾰족 꼬리 · 작은 날개) + 번개 볏(빛남) · 번개 가시 금관 · 어깨 망토(먹구름빛 + 노란 번개 · 금 테) · 번개 홀(먹구름 + 빛나는 번개). 키 약 2.1m. 클립 Idle · Walk · Talk · Yes · No · Laugh · Thunder |
| `blender/build_sky_flyers.py [--preview]` | Models/FlyWhale.fbx · MiniDuck.fbx | 천상국 정찰대 — **날파리 고래**(파란 작은 고래 + 잠자리 날개 4장 · 더듬이 · 공중 1.3m) · **미니 오리 정찰병**(노란 인형 오리 + 금 투구 · 번개 장식 · 파란 목도리 · 공중 1.2m). 클립 Idle · Walk · Windup · Attack1 · Attack2 · Guard · Dodge · Hit · Death(추락) |
| `blender/build_whale_balloon.py [--preview]` | Resources/World/WhaleBalloon.fbx | 풍선고래 열기구: **하늘색** 풍선 고래(사용자 요청)(점 눈 · 웃는 입 · 볼 · 지느러미 · 꼬리 · 분수) + 노끈 · 버들 바구니 · 모래주머니 · 버너 불꽃. Mark_Basket · Mark_Step |
미리보기: `previews/sky_exterior|island|waypoint|hall|corridor|plaza|lord_room.png` · `sky_flyers.png` · `thunder_duck_*.png` · `whale_balloon.png`

## 적대 관계 (사용자 지정)
천상국은 하프프(하프물범 왕국)와 **적대국**, 바다의 **고래국과 동맹** — 끼룩 전쟁에서 하프프가 고래국 바다를 반파하고 고래들을 붙잡아 간 뒤로 하늘 길에 정찰대를 띄운다(뿌리는 레인보우 딸기 전설). 대장장이는 출발 전 구름 쉼터의 정찰대를 경고하고, 여왕도 천상국과 사이가 나쁘다고 말한다. 대공은 정찰대를 뚫고 온 민미를 "용감한 손님"으로 맞는다.

## 열기구 습격 (전투 웨이브 이벤트)
- 구름 쉼터 `SkyWaypoint`(OW = (-150, 150, 460) · 반지름 17 구름 원판 · Mark_WPDock / WPCenter / WPArrive / WPSpawn_1..8).
- 올라갈 때는 **항상**, 내려올 때는 **50%**: 떠오른 뒤 화면 어둡게 → 열기구가 쉼터에 내려앉고 민미가 내림(입력 풀림 · `Busy` 유지라 일반 웨이브는 계속 멈춤).
- 웨이브(날파리 고래, 미니 오리): 올라갈 때 (3,0) → (2,2) → (2,3), 내려올 때 (2,1) → (1,3). 적은 쉼터 둘레 8곳에서 나타나고 레벨은 민미 레벨(마지막 웨이브 +1), 쉼터 중심 기준 leash 22.
- 스킬: FLYWHALE_RAM "윙윙 박치기" · FLYWHALE_SPIT "물방울 침"(침수) · MINIDUCK_PECK "꽥 쪼기"(출혈) · MINIDUCK_FEATHER "번개 깃털"(화살 2발 · 마비).
- 다 물리치면 "구름 쉼터 사수!" → 열기구 앞 F "다시 열기구에 타기" → 다시 떠올라 도착지로 내려앉음. 민미가 쓰러지면 열기구는 출발지로 돌아가고 이벤트 종료.

## 런타임
- `World/SkyKingdom.cs`(GameManager: CastleInterior 다음 · NavMesh 전 Ensure): 충돌 · 빛 재질 · 점광원(샹들리에 · 천창 · 분수 · 벽난로) · 섬과 실내 NavMesh(Extra) · 성 대문 ↔ 메인홀 정문(SeaGate) · 영주 생성 · 열기구 두 대 · 천상국 안 웨이브 멈춤(`Inside`).
- `World/WhaleBalloonRide.cs`: 마을 대장간 마당(Smithy Mark_Yard 바깥 6m) · 섬 착륙장. 바구니 앞에서 F, 또는 **풍선고래 대장장이 대화 "천상국에 데려다줘 (열기구)"** → 화면 어둡게 → 바구니에 탐 → 4.5초 둥실 떠오름(버너 불꽃 · 입력 잠금 · 옆에서 비추는 연출 카메라) → 화면 어둡게 → 도착지 하늘 26m 에서 3.8초 내려앉음 → 내림. 비행 중 웨이브 멈춤(`Busy`).
- `World/ThunderDuckLord.cs` + `Story/ThunderDuckStory.cs`: 영주의 거처 벽난로 앞. 처음 다가가면 "콰르릉!!" 번개(빛 번쩍 · 불꽃 · 흔들림) · F 대화(말끝 "꽥" · 천상국 이야기 · 아래 세상(끼룩 전쟁 · 고순신) 이야기 · 번개 보여 주기). 프리팹 Resources/Npc/ThunderDuck = GameManager.thunderDuckPrefab(MoominSetup).

## 황제오리 콰과광 (상세: EMPEROR_DUCK.md)
- 메인홀 대계단 아래(옥좌는 층계참). 여왕의 친서 → 뇌황의 시련(감전 보스전) → 답신으로 하프프와 화해. 화해 뒤 열기구 습격은 20%로 1웨이브.

## 다음에 할 수 있는 것
- 영주 퀘스트 · 오리 기사 석상 보스(성문 수호자) · 천상국 상점/보상 · 월드맵 핀.

## 메인홀 벽화 4점 · 레인보우 딸기 전설
- 그림: 사용자 그림 4장 → `Resources/World/Murals/mural_1..4.jpg`(원본 `docs/refs/sky_mural_*.jpg`). 1 세 친구가 손을 모음 · 2 전설의 무지개 딸기 · 3 전쟁 · 4 하늘/땅/바다로 떠남.
- 자리(사용자 선택): 정문과 대계단 사이 양쪽 벽에 둘씩 — 메인홀 좌표 벽 x ±15, y 4·16, 높이 3.3(아래층 금 몰딩 판 위). `World/SkyMural.cs` 가 `Mark_InExit`·`Mark_HallCenter` 로 좌표를 맞춰 런타임에 세움(모델 재내보내기 불필요).
- 순서: 정문 쪽 왼 → 오른 → 계단 쪽 왼 → 오른 = 딸기(2권) · 전쟁(3권) · 떠남(4권) · 다시 하나로(5권). F = 전설 두루마리 `LegendScroll.PlayMural`(벽화 이름 · 설명 + 그 장).
- 2층 회랑 받침 기둥은 y 1 · 10 · 22 · 34(벽화 y 4 · 16 바로 앞을 가리지 않게 옮김). 벽에 걸린 모습 확인 `blender/render_sky_murals.py` → previews/sky_murals/(정면 4 · 옆 · 홀 전경 · sheet.jpg)
- 전설 글: `Story/RainbowLegend.cs`(순수 C#, 사용자 원문 5장 + 맺음말). 연출 `UI/LegendScroll.cs`(두루마리 1860×1064 · 2단: 왼쪽 큰 그림 칸 940×700 — 가로 그림 940×529 · 세로 그림 497×700, 오른쪽 글 칸 560 폭): 낡은 양피지 위 금빛 글자가 한 줄씩, 줄마다 벽화 · 바다/대지/하늘 그림(mural_4 잘라 만든 `Resources/UI/Legend/sea|land|sky.jpg`), 마지막 질문 뒤 암전 → 맺음말. 그림 `tools/legend_art.py`, 미리보기 `tools/legend_mock.py`(배치 숫자 같이).
- 전문이 나오는 때(사용자 선택): 새 게임 프롤로그(`GameManager.Prologue`, 기록 prologue_legend) · 왕궁 도서관 책 5권을 모두 돌려줬을 때.
