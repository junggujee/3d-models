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
1. 여왕 하프리나: 「여왕의 등불」을 끝낸 뒤 "천상국과는 정말 화해할 수 없나요?"를 고르면 구름 도둑 전쟁 이야기를 듣고 퀘스트 **「구름 위로 보내는 친서」**(`Quests.QueenLetter`)를 받는다. 친서 `queen_letter`도 받으며, 잃어버리면 다시 받을 수 있다.
2. 황제 알현(F): 첫 만남 → 메뉴(친서 전하기 · 시련 · 전쟁 이야기 · 번개 구경 · 재대결 · 물러나기).
3. 친서를 전하면 황제가 소리 내어 읽고 "말보다 번개로 증명하라"며 **뇌황의 시련**(전투)을 연다.
4. 시련에서 이기면 황제가 털썩 쓰러지고, 5초 뒤 다시 서서 승리 대화가 자동으로 열린다(`JustLost`).
   - **비밀**: 100년 전 사라진 구름 「백운」은 하프프가 훔친 것이 아니다. 어린 황제가 번개 연습을 하다 실수로 태워 버렸다. 동생 콰르릉에게는 비밀이다.
   - 답신 `emperor_reply`와 「뇌황의 깃털」 `thunder_plume`(S 유물: 최종 위력 +1 · 공격 +3 · 이동 +5%)을 받는다.
5. 여왕에게 답신을 전하면 퀘스트가 끝난다(경험치 2600 · 금화 1200 · 물약 · 별조각 5). 이때 황제의 비밀을 "말한다" 또는 "지켜 드린다"를 고를 수 있고, 어느 쪽이든 화해로 이어진다.
6. 화해 뒤: 열기구 습격은 20%로 줄어 "소식을 못 들은 정찰대" 한 웨이브만 나온다. 콰르릉 대공은 형 이야기를 한다. 재대결에서 이기면 25% 확률로 깃털, 아니면 파란 물약을 받는다.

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

- 낙뢰 연출: `Effects/LightningFx.Strike(지면, 높이, 굵기)`(지그재그 LineRenderer 2개 · 섬광 · 불꽃 · 흔들림).
- 기술 일러스트: `IllustrationSubject.Emperor` → `SkillIllustration.EmperorScene/EmperorFigure` ↔ Python `illustration_preview.emp_scene/emperor`(두 곳을 같이 고칠 것). 미리보기는 `previews/emperor_skill_illustrations.png`.
