# backup — 전체 테스트 전 백업

| 파일 | 형태 | 내용 |
|---|---|---|
| `TEST_GUIDE.md` | 가이드 | 효율적·안전한 테스트 순서(L0~L5), 위험도, 체크리스트, 버그 양식 |
| `GAME_SYSTEMS.md` | 텍스트 원본 | 모든 시스템·지역·이야기·보스를 사람이 읽는 글로 설명 |
| `data/game_data.json` | 데이터본(전체) | 아래 CSV 전부 + 수치 상수 + 생성 시각 |
| `data/items.csv` · `skills.csv` · `quests.csv` · `hunts.csv` · `recipes.csv` · `monsters.csv` | 데이터본 | 엑셀로 열 수 있음(UTF-8 BOM) |
| `data/constants.csv` | 데이터본 | `Crafting/*Math.cs` 등 규칙 파일의 상수 |
| `data/controls.csv` · `save_fields.csv` · `scripts.csv` | 데이터본 | 조작키 · 저장 항목 · 스크립트 176개 지도 |
| `data/integrity_report.md` | 점검 결과 | 아이디 상호 참조 점검(현재 문제 0) |

## 다시 만들기
```bash
python3 tools/export_game_data.py
```
데이터본은 **C# 코드에서 자동으로 뽑습니다**. 손으로 고치지 말고 코드를 고친 뒤 다시 실행하세요. 텍스트 원본(GAME_SYSTEMS.md)은 사람이 쓴 글이라, 큰 시스템이 바뀌면 같이 고칩니다.

## 되돌리기
- 코드 스냅샷: 커밋 `2d3bbd3`(`git checkout 2d3bbd3`)
- 저장 파일: 테스트 전에 `persistentDataPath/saves/` 를 직접 복사(TEST_GUIDE §0)

알려진 한계: `static readonly int[] X = {..}` 같은 배열 상수 일부는 constants 에 빠질 수 있습니다(값은 코드가 기준).
