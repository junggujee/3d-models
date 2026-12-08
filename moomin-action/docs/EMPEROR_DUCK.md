# 천상국 황제오리 콰과광 (뇌황 雷皇)

콰르릉 대공의 형. 천상국을 다스리는 황제. 노란 오리 인형 몸(대공과 같은 계열)에 왕관과 망토를 둘렀고, 삼지창을 든다. 모든 기술에 **감전**이 붙는다.

## 모델 · 모션 · 초상화 — `blender/build_emperor_duck.py`
- 배율 S = 1.24, 키 약 2.6m. 모습: 노란 오리 인형, 흰 눈썹 깃, 높은 금관(아치 4개, 보석, 꼭대기 구슬과 번개), 짙은 남색 망토(어민 털 단, 금 번개 자수), 흰 주름 깃, 하늘색 띠와 금 훈장, 금 견장, 오른손 삼지창.
- 뼈: root · body · head · tail · robe · wing.L/R · leg.L/R.
- 클립(30fps): Idle 61 · Walk 31 · Talk 31 · Yes 30 · No 36 · Laugh 40 · Thunder 40 · Bow 40 · Windup 24 · Attack1 24(타격 11) · Attack2 24(11) · Attack3 30(15) · Smite 40(22) · Storm 36(제자리 회전) · Guard 12 · Dodge 14 · Hit 18 · Death 50.
- 출력:
  - `Models/EmperorDuck.fbx`
  - `--preview` → `previews/emperor_duck_*.png`
  - `--portrait` → `Resources/UI/Portraits/emperor_{normal,angry,happy}.png`
- 보스바 문장: `BossEmblem_EmperorDuck`(`tools/boss_bar_art.py emperor()`).
- 프리팹: `MoominSetup.BuildMonster("EmperorDuck", …)`, Yellow, 체력 1700, 경직 480. minWave 999라 일반 웨이브에는 나오지 않음. `enemyPrefabs`에 등록.

## 자리
천상국 메인홀. 옥좌는 대계단 층계참에 있다(`build_sky_kingdom.py`). 황제는 계단 아래 `Mark_Emperor`에 서서 정문 쪽(`Mark_EmperorLook`)을 본다. 시련 전투는 메인홀 바닥(`Mark_EmperorArena`)에서 한다.
`SkyKingdom.SpawnEmperor()`가 세우고, 시련에서 지면 `RespawnEmperor(5초)`로 다시 세운다. 쓰러진 적은 파괴되기 때문이다.

## 이야기 — 하프여왕 연계 (`Story/EmperorDuckStory.cs`, `Story/QueenStory.cs`)
설정(사용자 지정): **하프프(하프국) ↔ 천상국 적대 · 고래국 ↔ 천상국 동맹**. 끼룩 전쟁에서 하프프가 고래국 바다를 반파하고 고래들을 지하 광산에 가두었다. 뿌리는 「레인보우 딸기의 전설」(`Story/RainbowLegend.cs`).
말투: 짐 · ~느니라 + 말끝 **"오리"**(사용자 지정 "놀리다오리", "증명하오리"), 크게 화나면 "콰과광!".
1. 여왕 하프리나: 「여왕의 등불」을 끝낸 뒤 "천상국과는 정말 화해할 수 없나요?" → 고래국 동맹 때문에 원수라는 이야기 → 퀘스트 **「구름 위로 보내는 친서」**(`Quests.QueenLetter`, 동맹 제안). 친서 `queen_letter`(잃어버리면 다시).
2. 황제 알현(F): 첫 만남(하프국 냄새에 화냄 · 고래국은 오랜 벗) → 메뉴(친서 · 시련 · 원수인 까닭 · 벽화 이야기 · 번개 · 재대결 · 물러나기).
   - "메인홀 벽화에는 무슨 이야기가 있나요?" = 전설 앞부분 요약(세 친구 → 레인보우 딸기 → 다툼 → 바다·땅·하늘로 떠남)까지만.
3. 친서 → 황제가 읽고: **"우리 친구 고래국을 반파시킨 하프국이... 감히 입을 놀리다오리...... 그러면 번개로 증명하오리!ㅣㅣㅣㅣㅣㅣㅣㅣ"**(사용자 지정 대사) → 선택지 없이 곧바로 시련.
4. 시련에서 이기면(쓰러졌다가 5초 뒤 다시 서서 대화, `JustLost`) **동맹 보류 + 조건**(사용자 선택): 정찰대 철수 · 『동맹은 하프국이 붙잡은 고래들을 바다로 돌려보낸 뒤에 논하겠오리』 → 답신 `emperor_reply` + 「뇌황의 흰 깃」 `thunder_plume`.
5. 여왕에게 답신 → 완료(경험치 2600 · 금화 1200 · 물약 · 별조각 5). 여왕은 고래 포로 조건에 곤란해함 — **뒷이야기(포로 석방) 고리**.
6. 그 뒤: 열기구 습격 20% · 1웨이브("소식을 못 들은 정찰대"). 재대결 승리 보상은 그대로. 별칭 "천상국의 뇌황 · 고래국의 벗".

## 새 기술 2종(사용자 지정)
- **「"오"번"리"개"오"공"리"격」 EMP_ORIBEON** — 합 불가 광역(1단계부터). 시전 때 자리·방향을 고정하고 메인홀 위에 먹구름(`Effects/StormCloudFx`) → 코인 3개마다 **십자가 → 대각선 → 별(오각별 다섯 변)** 모양으로 하늘에서 번개(`LightningFx.Bolt`). 예고 = 노란 선(`TelegraphIndicator.ShowLine`), 모양 안에 있으면 피격(감전 2/1 · 강함). 황제는 Smite → Attack2 → Storm(삼지창 내리치고 휘두르기). 모양 수식 `EmperorDuckMath.Pattern/InPattern`(status_tests).
- **「끼룩으로 얼룩진 주둥이, 응당 마땅한 천벌을 내리노니라!」 EMP_KIRUK — 특수 필살기**(사용자 명세 v2): 파란 코인 1개 · 위력 매우 높음(18 + 9) · 방어 불가 · 회피 불가 · **반드시 합** · 감전. 30초마다(첫 14초) 7m 안이면 씀. 파란 원 예고.
  - 합: 코인이 빛나는 1.8초 안에 합을 치면 그대로 합. 안 치면 창이 닫히기 0.6초 전 **강제 합**(민미가 저절로 기본 공격 → `ClashManager.Resolve`). 1.4초 안에 코인이 안 나오면(경직·감전 실패) 합 기권 = 패배. 비기면 끼룩 천벌 위력 +1 → 강제 승리(`ClashOutcome.mustClashBump`).
  - **민미가 이기면 천벌 전체 취소**(연출도 피해도 없음). 연출은 합 판정이 끝난 뒤에만 시작(`EmperorDuck.OnClashEnded`).
  - 패배 컷신 `World/EmperorJudgment.cs` — 타임라인 `EmperorDuckMath.KJ*`(status_tests):

| 시간 | 연출 |
|---|---|
| 0.0~0.8 | 천벌의 전조: 민미 위 먹구름, 화면 어두워짐(사선 레터박스), 구름 속 불규칙 점멸 · 우르릉 |
| 0.8~1.5 | 거대 오리 부리가 천천히 나오다 1.3초에 쾅 — 민미 꾹 눌림(움직일 수 없음 · 맞는 동작) |
| 1.5~5.5 | 연속 낙뢰 7줄기: 박자 불규칙(`KirukBoltTimes`, 간격 ≥ 0.28초) · 낙하 지점 다름(`KirukBoltOffset`, 첫·마지막은 정통) · 노란 큰 불티 · 화면 번쩍 · 벼락 소리. 줄기마다 따로 한 번씩만 피해 |
| 5.5~6.5 | 먹구름이 걷히고 햇빛 기둥 + 하늘의 금빛 후광 고리와 햇살(사용자 참고 영상) · 화면 금빛 |
| 6.5~8.0 | 황제오리 강림: 하늘에서 내려와 빛 한가운데 거대하게(×2.4) 빛나는 모습 + 빛나는 번개 삼지창, 후광에서 민미로 모이는 빛줄기 |
| 8.0~9.0 | 천벌의 종결: 내리꽂으며 8.35초에 꿰뚫음 → 후광에서 금빛 기둥 · 화면 하얗게 · 큰 흔들림 · 진동 5/2 + 진동 폭발 + **감전 3/2(최종 1번)** |
| 9.0~ | 카메라·조작 복구 + 민미 경직 1초 |

  - 민미 체력은 반드시 1 남음(`KirukBoltDamage` · `KirukFinalDamage`, LoseHealth). 카메라는 4컷(아래서 구름 → 옆 → 민미 뒤에서 하늘 → 옆 가까이), 황제는 늘 민미의 같은 쪽(위치 관계 유지). 중간에 끊겨도 `Restore` 가 입력·카메라·크기·NavMesh 를 되돌림.
  - 효과음 `Effects/SynthSfx.cs`(소리 파일 없이 합성: 벼락 · 우르릉 · 쾅 · 햇빛 · 꿰뚫기).
  - 일러스트(사용자 구상안 그림 2): 먹구름 속 후광 고리 · 쏟아지는 햇살 · 번개 기둥 — 빛나는 거대 황제(`EmpPose.radiant`, 크기 1.4)가 삼지창을 겨눈 순간, 오른쪽 아래 작은 민미.
- 공용 장치: `SkillDefinition.scriptedHits`(피해를 주인 스크립트가 `ApplyHit` 으로) · `mustClash`(파란 코인 — 패널 `SkillPanelArt.Coin` 4/5 · `CoinDisplay.Look.MustClash`, Python `skill_panel_mock.coin` 같이) · `EnemyCombatController.customTelegraph`.

## 전투 — 감전 + 뇌운 (`World/EmperorDuck.cs`, 규칙 `Crafting/EmperorDuckMath.cs`)
- **감전**(모든 황제 기술, 상세 STATUS_ENERGY.md): 감전된 쪽이 스킬을 쓸 때마다 확률(강도 × 10%, 최대 60%)로 1.2초 경직되고 스킬이 실패한다(쿨타임 절반은 적용).
- **뇌운 0~6**:
  - 오르는 경우: 민미가 감전으로 실패하면 +2, 기술 첫 적중 +1, 합 승리 +1.
  - 내려가는 경우: 합 패배 −1, 황제가 경직되면 0(2단계에서는 1 아래로 내려가지 않음).
  - 효과: 뇌운 2개마다 최종 위력 +1. 4 이상이면 감전 강도 +1. 6이면 과충전 — 다음 기술 코인 +1, 뇌운은 2로 돌아간다.
- **2단계 「폭풍의 황제」(체력 50%)**: 7초마다 낙뢰 3개를 떨어뜨린다. 하나는 민미 위, 둘은 둘레 3.2m에 떨어지며, 예고 1.1초 · 반경 2.2m · 감전 1/1. 기술에 번개 회오리와 뇌정 강림이 추가된다.
- **필살기 「천벌 — 뇌황의 심판」(체력 25%, 한 번)**: 최종 위력 + 민미의 감전 강도(최대 3) + 뇌운/2. 보라색이라 방어할 수 없다.
- **황제의 일갈**: 4m 안에서 민미가 휘두르면 혼자 막는다(9초마다). 완벽 방어에 성공하면 반격(EMP_SCEPTER).
- 10m 밖에 있으면 번개 깃 화살부터 쏜다.

| ID | 이름 | 내용 |
|---|---|---|
| EMP_THRUST | 뇌정 찌르기 | 3연 찌르기 |
| EMP_SWEEP | 천둥 후려치기 | 휘두르기 |
| EMP_HAMMER | 벼락 내려찍기 | 광역 4.2m · 합 불가 · 낙뢰 |
| EMP_BOLT | 번개 깃 화살 | 번개 투사체 3발(`ProjectileKind.Bolt`) |
| EMP_STORM | 번개 회오리 | 광역 5.2m 회전(2단계) |
| EMP_SMITE | 뇌정 강림 | 번개 5발 포물선 · 낙뢰(2단계) |
| EMP_SCEPTER | 황제의 일갈 | 반격 |
| EMP_JUDGMENT | 천벌 — 뇌황의 심판 | 광역 7m · 방어 불가 · 낙뢰 9줄기 |
| EMP_ORIBEON | "오"번"리"개"오"공"리"격 | 합 불가 광역 · 십자→대각→별 번개 |
| EMP_KIRUK | 끼룩으로 얼룩진 주둥이… | 특수 필살기 · 반드시 합(파란 코인 1, 강제 합) · 지면 9초 천벌 컷신 · 체력 1 남김 |

- 낙뢰 연출: `Effects/LightningFx.Strike(지면, 높이, 굵기)`(지그재그 LineRenderer 2개 · 섬광 · 불꽃 · 흔들림).
- 기술 일러스트: `IllustrationSubject.Emperor` → `SkillIllustration.EmperorScene/EmperorFigure` ↔ Python `illustration_preview.emp_scene/emperor`(두 곳을 같이 고칠 것). 미리보기는 `previews/emperor_skill_illustrations.png`.
