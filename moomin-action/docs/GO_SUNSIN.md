# 거북선 격투장 보스 — 고래바다왕국 수군 대장 「고순신」

## 디자인
- 처음 요청: 림버스 컴퍼니 「임경업」 재현 → 다른 게임 캐릭터를 그대로 옮기지 않기로 함 → 이순신(실존 장수)을 역사 장비로 새로 디자인 → **사용자 지정으로 이름 「고순신」 · 얼굴 = 파란 고래 인형**(거북선 뱃머리와 같은 사용자 사진).
- 몸·장비(조선 수군 장수 역사 요소): 남색 두정갑(놋쇠 징) · 투구(검은 옻칠 · 금 테 · 차양 · 삼지창 · 붉은 상모 · 드림) · 호심경 · 광다회 · 견갑 · 목화 · 장검(실물 이순신 장검 약 197cm 비례) · 각궁 · 동개.
- 색: 남색 + 놋쇠 + 크림 테 · **무기는 파랑**(칼집 · 손잡이 · 술 · 활 줌통) · 고래 얼굴 파랑/흰 턱/분홍 혀 · 손도 파랑.

## 모델 — `blender/build_go_sunsin.py [--preview] [--portrait]`
- 출력 `exports/GoSunsin.{fbx,glb,blend}` → `unity/Assets/Models/GoSunsin.fbx` · 초상화 `Resources/UI/Portraits/gosunsin_normal.png`
- 미리보기 `previews/go_sunsin_turnaround.png`(앞 · 옆 · 뒤 · 3/4) · `previews/go_sunsin_details.png`(부위 · 동작)
- 키 2.25m · 뼈 22(YiSunsinRig 구조 그대로 이름만 GoSunsinRig) · 물체 7: GoSunsin_Body · _Helmet · _Sword(hand.R) · _Scabbard(chest) · _Quiver(hips) · _BowCase(hips) · _Gakgung(hand.L — 기본 숨김, Shoot 때만)
- 클립(30fps): Idle 61 · Walk 31 · Run 21 · Windup 20 · Attack1 24(대각, 타격 11) · Attack2 24(가로, 11) · Attack3 30(내려찍기, 14) · Guard 12 · Dodge 14 · Hit 18 · Death 40 · Shoot 30(놓기 20)

## 보스전 — `World/GoSunsinBoss.cs` · `Story/GoSunsinStory.cs` (TurtleShipEncounter 가 격투장 도착 때 생성)
- 도착하면 갑판 NavMesh 를 실행 중에 굽고(`NavMeshBaker.BakeArea`, 격투장 동안 배는 멈춤) Mark_BossSpawn 에 고순신이 섬(플레이어 편 · 보스바 끔).
- 13m 안으로 오면 등장 대화(끼룩 전쟁 이야기) → **"나 고순신이 너를 잡겠다!"** → 대화창이 닫히면 전투(보스바 · 문장 `BossEmblem_GoSunsin` · 레벨 = 플레이어 + 3, 최소 10). 다시 왔을 때(이긴 적 있음)는 짧은 대사.
- 프리팹(MoominSetup): 체력 1500 · 경직 460 · 속도 3.6 · 속성 파랑 · minWave 999(웨이브 · 토벌엔 안 나옴) · GameManager.enemyPrefabs 에 GoSunsin.
- 기술(SkillLibrary GOSUN_* — 10개). 코인 하나의 합 위력 = 기본(뒷면) ~ 기본 + 코인 위력(앞면), 여기에 북소리 보너스(+0~2)를 더함:
  | 기술 | 속성 | 기본 | +코인 | 코인 | 코인당 합 위력 | 판정 | 상태(앞 / 뒤) | 쿨 | 언제 |
  |---|---|---|---|---|---|---|---|---|---|
  | 학익 베기 | 파랑 | 12 | +5 | 3 | 12~17 | 근접 · 합 가능 · **합 승리 시 코인 +2** | 출혈 2/1 · 1/1 | 6초 | 1단계~ |
  | 일휘소탕 | 파랑 | 16 | +6 | 2 | 16~22 | 둘레 4.8m 광역 · 합 불가 | 출혈 2/2 · 1/1 | 10초 | 1단계~ |
  | 삼척서천 | 보라 | 26 | +10 | 1 | 26~36 | 앞 내려찍기 · 막기 불가 · 합 불가 | 진동 5/2 · 3/1(폭발) | 14초 | 1단계~ |
  | 돌격 앞으로 | 파랑 | 14 | +5 | 2 | 14~19 | 14m/s 돌진 · 합 가능 | 출혈 1/2 | 8초 | 1단계~ |
  | 편전 세 발 | 초록 | 9 | +4 | 3 | 9~13 | 화살 3갈래 × 3 · 투사체끼리 합 | 출혈 1/2 | 7초 | **9m 밖이면 먼저** |
  | 화살비 | 초록 | 10 | +4 | 2 | 10~14 | 포물선 6발 · 떨어질 자리 예고 · 합 불가 | 출혈 2/1 | 11초 | **9m 밖이면 먼저** |
  | 학익진 | 보라 | 8 | +3 | 3 | 8~11 | 화살 16발 고리 × 3(엇갈림) · 합 불가 | 위력 감소 1/1 | 12초 | 2단계 |
  | 울돌목 소용돌이 | 파랑 | 9 | +3 | 4 | 9~12 | 둘레 6m 물기둥 · 합 불가 | 침잠 2/2 · 1/1 | 13초 | 2단계 |
  | 필사즉생 | 보라 | 34 | +12 | 1 | 34~46 **+2×북소리** | 날아들어 둘레 5m · 막기 불가 · 회피 가능 | 진동 8/3 · 5/2(폭발) | 한 번 | 체력 25% |
  | 거북선 반격 | 파랑 | 15 | +6 | 1 | 15~21 | 거북진 완벽 방어 뒤 바로 · 합 가능 | 위력 감소 1/1 | — | 반격 |
- **수군 북소리(기세)** — `Crafting/GoSunsinMath.cs`(순수 C#, status_tests):
  - 0~5. 합 승리 +1 · 기술이 민미에게 처음 적중 +1 · 거북선 반격 성공 +2 · 합 패배 -1 · **경직이 깨지면 0**(공략 포인트).
  - 북소리 2개마다 모든 코인 최종 위력 +1(0·0·+1·+1·+2·+2) — 합 위력에도 들어감(`CharacterStats.equipFinalPower`). 보스바 별칭에 ●●●○○ 표시.
  - 5개 = **총공격**: 다음 기술 코인 +1, 북소리는 2로.
  - 2단계(체력 50%↓)부터 북소리가 2 아래로 안 내려감(경직 깨짐은 예외).
  - 필사즉생은 북소리를 모두 써서 최종 위력 +2×북소리(최대 +10).
- **운용**: 9m 넘게 떨어지면 각궁(편전 → 화살비)을 3초마다 우선 · 4m 안에서 민미가 휘두르면 8초마다 **거북진**(1초 막기) → 완벽 방어(방어 위력 ≥ 공격 위력)면 거북선 반격 + 북소리 +2.
- **공략 요령**: 북소리가 쌓이기 전에 경직을 깨서 0으로 · 거북진이 보이면 잠깐 멈췄다가 때리기 · 학익 베기는 합에서 지면 5연타가 되니 위력이 낮을 땐 피하기 · 화살비/학익진은 원 밖·고리 틈으로 · 필사즉생 전에 북소리를 깎아 두기.
- 일러스트: `IllustrationSubject.General`(고래 머리 · 투구 금살 · 상모 · 장검/각궁 실루엣) + 기술마다 정해진 장면 `SkillIllustration.GeneralScene` ↔ Python `illustration_preview.gen_scene`(같이 고칠 것). 미리보기 `previews/gosunsin_skill_illustrations.png` · 패널 `previews/gosunsin_skill_panels.png`(`tools/skill_panel_mock.py` 의 gosunsin_panels — 수치를 SkillLibrary 와 같게).
- 체력 50% → 2단계 "필사즉생 필생즉사!"(기술 2개 추가 · 이동 +15%). 각궁 기술 동안 장검 대신 왼손 각궁이 보임.
- 화살 투사체 `ProjectileKind.Arrow`(Combat/Projectile.cs — 화살대 · 촉 · 깃 3장, 포물선에서도 머리가 진행 방향).
- 패배: 보상 떨어짐 → 1.6초 뒤 대화 **"…내 죽음을 알리지 마라 끼룩,,"** · 돌아가는 문이 열림(싸우는 동안엔 막힘).

## 보상 — `blender/build_go_rewards.py`(민미 모델 공간, Resources/Equipment) · ItemDef
| 아이템 | 종류 | 능력치 | 모양 |
|---|---|---|---|
| 이순신의 갑옷 `yi_armor` | 가슴 방어구 S | 체력 +60 · 피해 감소 15% · 가드 +0.1 | 남색 두정갑 조끼(징 · 크림 테 · 노란 광다회 · 호심경) + 견갑 2(YiArmor_Body@hips · PadL@arm.L · PadR@arm.R) |
| 고순신 뱃지 `go_badge` | 아티팩트 A | 코인 위력 +1 · 공격력 +2 | 옷 왼쪽 가슴에 붙는 금테 고래 얼굴 뱃지(GoBadge@hips) |
| 고래 마패 `whale_mapae` | 아티팩트 S | 회피 위력 +2 · 이동 +10% · 체력 +20 | 오른쪽 허리에 붉은 끈으로 매단 놋쇠 마패, 고래 돋을새김(WhaleMapae@hips) |
- 처음 이기면 셋 다(Quests.Log "gosunsin_defeated" 기록) · 그 뒤엔 셋 중 하나 30% · 언제나 연어 2.
- 착용 미리보기 `previews/go_rewards_front.png` · `go_rewards_side.png`
