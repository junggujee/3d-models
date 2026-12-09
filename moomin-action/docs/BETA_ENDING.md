# 베타 테스트 완결 엔딩 · 민미 날개 (2026-12-09)

사용자 요청:
- 반란을 진압한 뒤 베타 테스트 완결 엔딩을 멋있게 보여 준다.
- 세 나라의 정세와 밝은 미래를 그리고, 그 뒤에 흑막을 보여 준다.
- 크레딧: 게임 디렉터 이선우, 그 밖의 모든 부분은 클로드.
- 영감을 준 게임: 림버스 컴퍼니 · 라이브러리 오브 루이나 · 환장 RPG · 준우정우.
- 엔딩 뒤에도 계속 플레이할 수 있고, 베타 클리어 보상으로 민미 날개(장착하면 하늘을 날 수 있음)를 준다.

## 언제 나오나
- 「서릿발의 반란」 승리 → 여왕에게 열쇠를 바침 → 선착장 고래 방류(`World/WhaleSeaRelease`) → 배웅 대화가 닫히면 `UI/BetaEnding.PlayIfFirst`.
- 한 번만 나온다. 기록은 `Quests.Log` 의 `beta_clear`(= `BetaEndingText.ClearId`)이고, 저장 파일에 들어간다.
- 엔딩 전에 저장한 파일(고래는 이미 풀려났는데 `beta_clear` 가 없음)은 불러오면 엔딩이 나온다(`GameManager.Start`).
- 대화나 메뉴가 열려 있으면 닫힌 뒤에 시작한다(`waiting`). 열린 동안에는 `UIState.Paused` 이고 실제 시간으로 움직인다. `UIRoot` 는 메뉴 입력을 막는다.

## 흐름 (`UI/BetaEnding.cs`, 글은 `Story/BetaEndingText.cs` — 순수 C#, status_tests)
1. **장면 5개**. 화면 가득한 그림이 천천히 다가가며 옆으로 흐르고, 장면 사이는 교차로 넘어간다. 아래 어두운 띠(640) 위에 금빛 머리글(54)이 뜨고, 글 줄(나눔명조 31)이 하나씩 나타난다.
   - 그 후의 이야기(dawn)
   - 하프프(harpp): 꽃이 피는 노역장 · 꽃밭을 가꾸는 서릿발 · 도서관
   - 천상국(sky): 구름길 개방 · 열기구 · 콰르릉 대공의 축포
   - 고래바다왕국(sea): 산호 도시 재건 · 등대가 된 거북선 · 임금님 생일 파티
   - 세 나라의 약속(mural_1 벽화): 「세 나라 바다 축제」 · 그 한가운데의 민미
2. **제목 카드**: "민미의 모험" / "— 베타 테스트 완결 —".
3. **흑막(shadow)**: 쿵 소리 · 떨어지는 검은 깃털 · 붉은 대사.
   - 대사 내용: 끼룩 전쟁, 서릿발의 반란, 임금님의 사라진 딸기가 모두 자기가 뿌린 씨앗이었다. 레인보우 딸기의 첫 번째 조각을 이미 가지고 있다.
   - 마지막에 "??? — 정체를 알 수 없는 그림자" → "To be continued…" / "다음 이야기 — 세 친구가 처음 만난 바다".
   - **흑막의 정체는 정하지 않았다**(이름 · 모습은 다음 이야기에서 사용자와 정할 것).
4. **크레딧**: 벽화를 흐리게 깔고 아래에서 위로 흐른다(클릭하면 빨리 감기).
   - 게임 디렉터 이선우
   - 기획·시나리오 · 프로그래밍 · 3D 모델링·애니메이션 · UI·그래픽·일러스트 · 사운드 · 레벨 디자인·전투 밸런스 · 테스트·디버깅 = 클로드 (Claude)
   - 영감을 준 게임 4
   - 사용한 글꼴(빛의 계승자체 · 나눔명조)
   - 고마운 분 → THANK YOU FOR PLAYING
5. **보상 카드**: 민미 날개 아이콘이 둥실 떠 있고 쓰는 법이 나온다. 클릭하면 `beta_clear` 를 기록하고 `minmi_wings` 를 준다(이미 있으면 다시 주지 않음). 그 뒤 게임이 계속된다.
- 조작: 클릭 · Space · E · F = 다음, Esc = 보상 카드로 건너뛰기.

## 그림
- `tools/ending_art.py` → `Resources/UI/Ending/{dawn,harpp,sky,sea,shadow}.jpg`(1920×1080 실루엣 풍경). 모음은 `previews/beta_ending_art.jpg`.
- **사용자가 그린 그림을 같은 이름으로 넣으면 그 그림이 나온다.** "세 나라의 약속"과 크레딧 배경은 천상국 벽화 `World/Murals/mural_1`.
- 화면 미리보기는 `tools/beta_ending_mock.py` → `previews/beta_ending_mock.jpg`. **BetaEnding 배치 숫자를 바꾸면 mock 도 같이 고칠 것.**

## 민미 날개 (`minmi_wings` — 장신구 Artifact, S, 이동 +5% · 회피 위력 +1)
- 모델 `blender/build_minmi_wings.py` → `Resources/Equipment/MinmiWings.fbx`(`@hips`), 아이콘 `ItemIcons/minmi_wings.png`, 미리보기 `previews/minmi_wings_back/front.png`.
  - 하얀 깃털 날개: 앞날개 뼈대 + 비행깃 16(바깥은 하늘빛) + 덮깃 12(크림) + 작은 덮깃 9 + 깃 끝 금빛 알갱이(재질 이름 Glow).
  - 물체 Wing_L / Wing_R 의 **원점 = 경첩**(WeaponSpin 의 Rotor 와 같은 방식).
- 비행 `Player/WingFlight.cs`(GameManager · MoominSetup 이 플레이어에 붙임). 규칙은 `Crafting/FlightMath.cs`(status_tests).
  - **V** = 날아오르기 / 내려앉기. WASD 날기 · Space 위로 · 왼쪽 Ctrl 아래로 · Shift 빨리(기력 초당 6).
  - 속도: 보통 7 m/s · 빨리 12 m/s · 오르내리기 5 m/s.
  - 높이 제한: 발밑 땅이나 바다에서 +60m 까지(하늘 위 실내 · 천상국 섬에는 못 감). 바다 위에서는 수면 +0.8m 보다 낮게 못 내려간다. 바다 위에서 내려앉으면 물에 빠져 헤엄으로 바뀐다.
  - 나는 동안 PlayerController · CombatManager · PlayerSwim 이 멈춘다(`WingFlight.Active`). 공격과 구르기는 없다.
  - 물속 · 배 · 낚시 · 열기구 · 거북선 · 방류 연출 중에는 날아오를 수 없다. 날개를 빼거나 입력이 잠기면 그 자리에서 내려앉는다.
  - 몸은 Swim(앞으로 날기) · SwimIdle(떠 있기) 클립에 앞으로 기울임을 더한다. 날개는 `FlightMath.FlapAngle` 로 캐릭터 앞 방향 축을 따라 퍼덕인다(날 때 10°±32°, 땅에서는 -10°±4°로 숨쉬듯).
- 입력: `InputAdapter.FlyTogglePressed`(V / 게임패드 십자키 왼쪽). 조작법 페이지에 한 줄 추가.

## Unity 에서 확인할 것 (이 컨테이너에서는 미검증)
- 날개 퍼덕임 방향이 반대로 보이면 `WingFlight.LateUpdate` 의 `a * side` 부호를 바꾼다.
- 날개 자리가 등에서 떠 보이면 `build_minmi_wings.py` 의 bone[0] 위치를 조정한다.
