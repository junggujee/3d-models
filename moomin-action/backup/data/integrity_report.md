# 데이터 참조 점검 (2026-12-09 15:49)

`python3 tools/export_game_data.py` 가 만든 보고서. 코드끼리 서로 가리키는 아이디가 실제로 있는지 봄(Unity 없이 할 수 있는 안전한 점검).

| 항목 | 개수 |
|---|---|
| items | 64 |
| skills | 92 |
| quests | 9 |
| hunts | 4 |
| recipes | 10 |
| monsters_built | 9 |
| enemy_prefabs | 12 |
| scripts | 184 |

## 문제 0건
- ✔ 없음

## 참고 2건(대체 동작이 있어 문제는 아님)
- △ 아이템 legend_book: 아이콘 그림 없음(코드 그림으로 대체 — 문제 아님)
- △ 아이템 rainbow_clue: 아이콘 그림 없음(코드 그림으로 대체 — 문제 아님)
