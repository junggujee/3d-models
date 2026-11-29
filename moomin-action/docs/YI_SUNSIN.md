# 거북선 격투장 보스 — 수군 대장 이순신 (3D 모델)

## 디자인 원칙
- 사용자는 처음에 림버스 컴퍼니 「임경업」 그림을 요청서와 함께 줬지만, 다른 게임 캐릭터를 그대로(이름·무기 색만 바꿔) 재현하지는 않기로 함.
- 대신 **실존 조선 수군 장수 이순신**을 역사 장비로 새로 디자인한 오리지널 모델(사용자 지정: 임경업 → 이순신, 무기색 = 파랑).
- 역사 요소: 두정갑(놋쇠 징) · 투구(검은 옻칠 · 금 테 · 차양 · 삼지창 · 붉은 상모 · 목 가리개 드림) · 호심경 · 광다회 띠 · 환도형 장검(실물 이순신 장검 약 197cm 비례) · 각궁 · 동개(왼쪽 궁대 · 오른쪽 시복) · 목화.
- 색: 남색 갑옷 + 놋쇠 + 크림 테 · 안감 철릭은 회청색 · **무기는 파랑**(칼집 · 손잡이 끈 · 술 · 활 줌통).
- 얼굴: 중년 남성, 짙은 눈썹 · 콧수염 · 턱수염, 엄격하고 침착한 표정.

## 파일 — `blender/build_yi_sunsin.py [--preview] [--portrait]`
- 출력: `exports/YiSunsin.{fbx,glb,blend}` → `unity/Assets/Models/YiSunsin.fbx`, 초상화 `Resources/UI/Portraits/yisunsin_normal.png`(실제 모델 + 외곽선)
- 미리보기: `previews/yi_sunsin_turnaround.png`(앞 · 옆 · 뒤 · 3/4) · `previews/yi_sunsin_details.png`(얼굴 · 투구 · 갑옷 · 허리 · 장검 · 시복 · 궁대 · 동작 4)
- 키 2.25m · 7.5등신(머리 0.30m) · 앞 = -Y(Unity +Z) · 왼쪽 = +X

## 구조
뼈(YiSunsinRig 22개): root → hips → spine → chest → neck → head · upper_arm/forearm/hand.L·R · thigh/shin/foot.L·R. 조각마다 뼈 하나에 100% 결합(다른 모델과 같은 방식).
| 물체 | 내용 | 뼈 |
|---|---|---|
| YiSunsin_Body | 얼굴 · 수염 · 망건 · 상투 · 두정갑 · 호심경 · 깃 · 광다회 · 견갑 · 갑옷 자락 4쪽(허벅지 뼈 — 걸을 때 따로 움직임) · 앞 틈 안감 · 토시 · 손 · 바지 · 목화 | 여러 뼈 |
| YiSunsin_Helmet | 투구 전체(빼면 상투 머리) | head |
| YiSunsin_Sword | 장검(오른손, 칼끝이 앞 아래 — 쉬는 자세) · 파란 손잡이 · 놋쇠 코등이 · 파란 술 | hand.R |
| YiSunsin_Scabbard | 등에 비스듬히 멘 파란 칼집 · 놋쇠 띠 · 칼집 끈 · 가슴을 가로지르는 가죽 멜빵 | chest |
| YiSunsin_Quiver | 오른쪽 허리 시복(놋쇠 장식) + 화살 7(깃 · 오늬) | hips |
| YiSunsin_BowCase | 왼쪽 허리 궁대 + 꽂힌 각궁 | hips |
| YiSunsin_Gakgung | 왼손 각궁(쉬는 자세에선 앞뒤로 누워 있다가 팔을 들면 세워짐) — **Unity 에서 기본 숨김, Shoot 때만 보이게** | hand.L |

## 클립(30fps — 곰·인간형 적과 같은 타격 프레임이라 SkillLibrary 의 hitTime 을 그대로 쓸 수 있음)
Idle 61 · Walk 31 · Run 21 · Windup 20 · Attack1 24(대각 베기, 타격 11) · Attack2 24(가로 베기, 11) · Attack3 30(두 손 내려찍기, 14) · Guard 12 · Dodge 14 · Hit 18 · Death 40(무릎 꿇고 앞으로) · Shoot 30(각궁, 놓기 20)

## 다음(보스전)
- MoominSetup: 컨트롤러 · 프리팹(SleepyBear 처럼) → `TurtleShipEncounter.ArenaReady` 에서 Mark_BossSpawn 에 등장 · 보스바 · 기술(장검 · 각궁) · 대사 · 초상화 yisunsin_normal.
