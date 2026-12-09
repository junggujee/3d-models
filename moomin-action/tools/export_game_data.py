"""게임 데이터 백업(데이터형) + 참조 무결성 점검 — 코드에서 직접 읽어 만듦(손으로 옮겨 적지 않음 → 코드와 어긋나지 않음).
읽는 곳(원문 = C#):
  아이템   Inventory/ItemDef.cs        Add(new ItemDef { ... })
  스킬     Combat/SkillLibrary.cs      Add(S(...)) + Look/St/Energy/Area + if (map.TryGetValue("ID", out var x)) { x.필드 = 값; }
  퀘스트   Story/Quests.cs             Add(new QuestDef { ... }) (+ public const string 아이디)
  토벌     Story/HuntLog.cs            Add(new HuntDef { ... })
  제작법   Crafting/ForgeMath.cs       new Recipe { ... }
  몬스터   Editor/MoominSetup.cs       BuildMonster(...) + 적 프리팹 목록
  수치     순수 규칙 파일(Crafting/*Math.cs · Core/*Math.cs · Story/BetaEndingText …)의 public const / static readonly 배열
  조작     UI/UIRoot.cs 조작법 페이지
  저장     Core/SaveSystem.cs SaveData 필드
  스크립트 지도 Scripts/**/*.cs (폴더 · 클래스 · 첫 줄 설명)
출력: backup/data/game_data.json(전부) · backup/data/*.csv(표) · backup/data/integrity_report.md(참조 점검)
실행: python3 tools/export_game_data.py      (코드를 바꾼 뒤 다시 돌리면 백업이 갱신됨)"""
import os, re, json, csv, glob, datetime

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
S = os.path.join(ROOT, "unity", "Assets", "Scripts"); RES = os.path.join(ROOT, "unity", "Assets", "Resources")
OUT = os.path.join(ROOT, "backup", "data"); os.makedirs(OUT, exist_ok=True)
def read(p): return open(os.path.join(S, p) if not os.path.isabs(p) else p, encoding="utf-8").read()


# ── 작은 C# 식 읽개 ─────────────────────────────────────────────
def strip_comments(src):
    out, i, n = [], 0, len(src)
    while i < n:
        c = src[i]
        if c == '"' or (c == '$' and i + 1 < n and src[i + 1] == '"'):
            j = i + (2 if c == '$' else 1)
            while j < n and src[j] != '"':
                j += 2 if src[j] == '\\' else 1
            out.append(src[i:j + 1]); i = j + 1
        elif src.startswith("//", i):
            j = src.find("\n", i); i = n if j < 0 else j
        elif src.startswith("/*", i):
            j = src.find("*/", i); i = n if j < 0 else j + 2
        else:
            out.append(c); i += 1
    return "".join(out)


def match_close(s, i):
    """s[i] 가 여는 괄호일 때 짝 닫는 위치."""
    pairs = {"(": ")", "{": "}", "[": "]"}; stack = []; j = i
    while j < len(s):
        c = s[j]
        if c == '"':
            j += 1
            while j < len(s) and s[j] != '"': j += 2 if s[j] == '\\' else 1
        elif c == "'":
            j += 1
            while j < len(s) and s[j] != "'": j += 2 if s[j] == '\\' else 1
        elif c in pairs: stack.append(pairs[c])
        elif c in ")}]":
            stack.pop()
            if not stack: return j
        j += 1
    return -1


def split_top(s, sep=","):
    parts, depth, cur, j = [], 0, [], 0
    while j < len(s):
        c = s[j]
        if c == '"':
            k = j + 1
            while k < len(s) and s[k] != '"': k += 2 if s[k] == '\\' else 1
            cur.append(s[j:k + 1]); j = k + 1; continue
        if c in "({[": depth += 1
        elif c in ")}]": depth -= 1
        if c == sep and depth == 0: parts.append("".join(cur)); cur = []
        else: cur.append(c)
        j += 1
    if "".join(cur).strip(): parts.append("".join(cur))
    return [p.strip() for p in parts if p.strip()]


CONSTS = {}
def value(v):
    v = v.strip()
    if not v: return None
    if v.startswith('$"') or v.startswith('"'):
        body = v[2:-1] if v.startswith('$') else v[1:-1]
        return bytes(body, "utf-8").decode("unicode_escape").encode("latin-1", "ignore").decode("utf-8", "ignore") if "\\" in body else body
    if v in ("true", "false"): return v == "true"
    if v == "null": return None
    m = re.fullmatch(r"-?\d+(\.\d+)?f?", v)
    if m: return float(v.rstrip("f")) if ("." in v or v.endswith("f")) else int(v)
    m = re.fullmatch(r"new\s+Color\((.*)\)", v, re.S)
    if m: return [round(float(x.strip().rstrip("f")), 3) for x in split_top(m.group(1)) if re.fullmatch(r"-?[\d.]+f?", x.strip())]
    m = re.fullmatch(r"new(?:\s+[\w.<>,\s]+)?\s*\[\s*\]\s*\{(.*)\}", v, re.S) or re.fullmatch(r"new\s*\[\]\s*\{(.*)\}", v, re.S)
    if m: return [value(x) for x in split_top(m.group(1))]
    m = re.fullmatch(r"new\s+[\w.]+\s*(?:\(\s*\))?\s*\{(.*)\}", v, re.S)
    if m: return init(m.group(1))
    if v.startswith("(") and v.endswith(")") and match_close(v, 0) == len(v) - 1:
        inner = split_top(v[1:-1])
        return [value(x) for x in inner] if len(inner) > 1 else value(inner[0])
    m = re.fullmatch(r"[A-Z]\w*\.(\w+)", v)          # 열거형 · 상수 접근
    if m: return CONSTS.get(v, m.group(1))
    if re.fullmatch(r"\w+", v): return CONSTS.get(v, v)
    return v                                         # 식은 원문 그대로


def init(body):
    d = {}
    for p in split_top(body):
        m = re.match(r"(\w+)\s*=\s*(.*)$", p, re.S)
        if m: d[m.group(1)] = value(m.group(2))
    return d


def calls(src, head):
    """head 다음에 오는 괄호 묶음 본문들(head 는 '(' 나 '{' 로 끝남)."""
    out, i = [], 0
    while True:
        i = src.find(head, i)
        if i < 0: return out
        o = i + max(head.rfind("("), head.rfind("{")); c = match_close(src, o)
        if c < 0: return out
        out.append(src[o + 1:c]); i = c + 1


def class_consts(src):
    """public const / static readonly 값(같은 파일 안)."""
    d = {}
    for m in re.finditer(r"public\s+const\s+(\w+)\s+([^;]+);", src):
        for p in split_top(m.group(2)):
            mm = re.match(r"(\w+)\s*=\s*(.+)$", p, re.S)
            if mm:
                try: d[mm.group(1)] = value(mm.group(2))
                except Exception: d[mm.group(1)] = mm.group(2).strip()
    for m in re.finditer(r"public\s+static\s+readonly\s+([\w\[\]<>,\s()]+?)\s+(\w+)\s*=\s*", src):
        st = m.end();
        if st < len(src) and src[st] in "{":
            c = match_close(src, st); d[m.group(2)] = [value(x) for x in split_top(src[st + 1:c])] if c > 0 else None
        elif src.startswith("new", st):
            o = src.find("{", st); semi = src.find(";", st)
            if 0 <= o < semi or (o >= 0 and semi > match_close(src, o)):
                c = match_close(src, o); d[m.group(2)] = [value(x) for x in split_top(src[o + 1:c])] if c > 0 else None
    return d


# ── 아이템
items_src = strip_comments(read("Inventory/ItemDef.cs"))
items = [init(b) for b in calls(items_src, "Add(new ItemDef {")]

# ── 스킬
sk_src = strip_comments(read("Combat/SkillLibrary.cs"))
S_ARGS = ["id", "name", "basePower", "coinPower", "coinCount", "damageMultiplier", "cooldown", "sanityCost", "attackInterval", "hitTime", "recovery", "animations",
          "range", "angle", "knockback", "windup", "lunge", "coinEffect", "unblockable", "description"]
arrays = {}
for m in re.finditer(r"string\[\]\s+([^;]+);", sk_src):
    for p in split_top(m.group(1)):
        mm = re.match(r"(\w+)\s*=\s*\{(.*)\}$", p, re.S)
        if mm: arrays[mm.group(1)] = [value(x) for x in split_top(mm.group(2))]
skills = {}
for b in calls(sk_src, "Add(S("):
    args = split_top(b); d = {}
    pos = 0
    for a in args:
        mm = re.match(r"^(\w+)\s*:\s*(.*)$", a, re.S)
        if mm: d[{"fx": "coinEffect", "desc": "description"}.get(mm.group(1), mm.group(1))] = value(mm.group(2))
        else:
            if pos < len(S_ARGS): d[S_ARGS[pos]] = arrays.get(a.strip(), None) if S_ARGS[pos] == "animations" and a.strip() in arrays else value(a)
            pos += 1
    if isinstance(d.get("animations"), str) and d["animations"] in arrays: d["animations"] = arrays[d["animations"]]
    skills[d["id"]] = d
for fn, keys in (("Look", ["attribute", "motif"]), ("Energy", ["energyCost", "energyGain", "tremorBurst"]), ("Area", ["areaRadius"])):
    for b in calls(sk_src, fn + '("'):
        a = split_top(b); sid = value(a[0])
        if sid in skills:
            for k, v in zip(keys, a[1:]): skills[sid][k] = value(v)
            if fn == "Area": skills[sid]["isAreaAttack"] = True
for b in calls(sk_src, 'St("'):
    a = split_top(b); sid = value(a[0])
    if sid in skills:
        vals = [value(x) for x in a[2:]] + [0, 0, 0, 0]
        skills[sid].setdefault("status", []).append({"type": value(a[1]), "heads": [vals[0], vals[1]], "tails": [vals[2], vals[3]]})
for m in re.finditer(r'if\s*\(\s*map\.TryGetValue\("(\w+)",\s*out\s+var\s+(\w+)\)\)\s*', sk_src):
    sid, var = m.group(1), m.group(2); st = m.end()
    body = sk_src[st + 1:match_close(sk_src, st)] if sk_src[st] == "{" else sk_src[st:sk_src.find(";", st) + 1]
    for mm in re.finditer(r"\b" + var + r"\.(\w+)\s*=\s*([^;]+);", body):
        if sid in skills: skills[sid][mm.group(1)] = value(mm.group(2))

# ── 퀘스트 · 토벌 · 제작법
q_src = strip_comments(read("Story/Quests.cs")); CONSTS.update({k: v for k, v in class_consts(q_src).items() if isinstance(v, str)})
quests = [init(b) for b in calls(q_src, "Add(new QuestDef")] if False else []
for m in re.finditer(r"Add\(new QuestDef\s*\{", q_src):
    o = q_src.find("{", m.start()); quests.append(init(q_src[o + 1:match_close(q_src, o)]))
quest_ids = {k: v for k, v in class_consts(q_src).items() if isinstance(v, str)}
h_src = strip_comments(read("Story/HuntLog.cs")); CONSTS.update({k: v for k, v in class_consts(h_src).items() if isinstance(v, str)})
hunts = []
for m in re.finditer(r"Add\(new HuntDef\s*\{", h_src):
    o = h_src.find("{", m.start()); hunts.append(init(h_src[o + 1:match_close(h_src, o)]))
f_src = strip_comments(read("Crafting/ForgeMath.cs"))
recipes = [init(b) for b in calls(f_src, "new Recipe {")]

# ── 몬스터
ms_src = strip_comments(read(os.path.join(ROOT, "unity", "Assets", "Editor", "MoominSetup.cs")))
M_ARGS = ["model", "displayName", "attribute", "health", "stagger", "speed", "radius", "height", "exp", "score", "minWave", "maxPerWave", "playerMask", "skills"]
monsters = []
for b in calls(ms_src, 'BuildMonster("'):
    a = split_top(b); d = {k: value(v) for k, v in zip(M_ARGS, a)}; d.pop("playerMask", None); monsters.append(d)
pf = re.search(r'foreach \(var n in new\[\] \{([^}]*)\}\)\s*\{\s*var e = AssetDatabase', ms_src)
enemy_prefabs = [value(x) for x in split_top(pf.group(1))] if pf else []

# ── 수치(순수 규칙 파일)
RULE_FILES = sorted(glob.glob(os.path.join(S, "Crafting", "*.cs"))) + [os.path.join(S, p) for p in
              ("Core/LevelMath.cs", "Core/EquipmentMath.cs", "Core/VitalsMath.cs", "Core/SaveFormat.cs", "Defense/DefenseRules.cs", "World/OceanMath.cs", "Combat/ProjectilePattern.cs", "Story/BetaEndingText.cs")]
constants = {}
for p in RULE_FILES:
    if os.path.exists(p):
        c = class_consts(strip_comments(read(p)))
        if c: constants[os.path.relpath(p, S)] = c

# ── 조작 · 저장 · 스크립트 지도
ui_src = read("UI/UIRoot.cs"); controls = []
m = re.search(r'new InfoPage\("조작법",\s*new\[\]\s*\{(.*?)\},\s*new\[\]\s*\{(.*?)\}\);', ui_src, re.S)
if m: controls = [{"key": k, "action": a} for k, a in zip([value(x) for x in split_top(m.group(1))], [value(x) for x in split_top(m.group(2))])]
sv = strip_comments(read("Core/SaveSystem.cs")); save_fields = []
o = sv.find("{", sv.find("public class SaveData")); body = sv[o + 1:match_close(sv, o)]
for mm in re.finditer(r"public\s+([\w.\[\]<>]+)\s+([^;(]+);", body):
    for nm in split_top(mm.group(2)): save_fields.append({"type": mm.group(1), "field": nm.split("=")[0].strip(), "default": nm.split("=")[1].strip() if "=" in nm else ""})
scripts = []
for p in sorted(glob.glob(os.path.join(S, "**", "*.cs"), recursive=True)):
    src = open(p, encoding="utf-8").read()
    summ = re.search(r"<summary>\s*(?:///\s*)?(.*?)(?:</summary>|\n)", src, re.S)
    classes = re.findall(r"(?:public|internal|static|sealed|\s)+(?:class|struct|enum|interface)\s+(\w+)", src)
    scripts.append({"file": os.path.relpath(p, S), "folder": os.path.dirname(os.path.relpath(p, S)), "lines": src.count("\n") + 1,
                    "types": " ".join(dict.fromkeys(classes)), "summary": re.sub(r"\s+", " ", summ.group(1)).strip()[:200] if summ else ""})

# ── 참조 무결성 점검
item_ids = {i.get("id") for i in items}; problems = []; notes = []
def chk(ok, msg): (None if ok else problems.append(msg))
for i in items:
    mdl = i.get("model")
    if isinstance(mdl, str) and mdl:
        for part in mdl.split("|"):
            path = part.split("@")[0].strip()
            chk(any(os.path.exists(os.path.join(RES, path + ext)) for ext in (".fbx", ".prefab", ".obj", ".glb")), f"아이템 {i['id']}: 모델 Resources/{path} 없음")
    icon_png = os.path.join(RES, "ItemIcons", f"{i.get('id')}.png")
    if not os.path.exists(icon_png): notes.append(f"아이템 {i.get('id')}: 아이콘 그림 없음(코드 그림으로 대체 — 문제 아님)")
for q in quests:
    if q.get("itemId"): chk(q["itemId"] in item_ids, f"퀘스트 {q.get('id')}: 필요 아이템 {q['itemId']} 이 ItemDef 에 없음")
    for r in q.get("rewardItems") or []:
        rid = r[0] if isinstance(r, list) else r; chk(rid in item_ids, f"퀘스트 {q.get('id')}: 보상 아이템 {rid} 없음")
for r in recipes:
    chk(r.get("result") in item_ids, f"제작법 {r.get('id')}: 결과 {r.get('result')} 없음")
    for kv in (r.get("keys") or "").split():
        if "=" in kv: chk(kv.split("=")[1] in item_ids, f"제작법 {r.get('id')}: 재료 {kv.split('=')[1]} 없음")
mon_models = {m_["model"] for m_ in monsters} | set(enemy_prefabs)
for h in hunts: chk(h.get("monsterKind") in mon_models, f"토벌 {h.get('id')}: 몬스터 {h.get('monsterKind')} 프리팹 목록에 없음")
for m_ in monsters:
    for sid in m_.get("skills") or []: chk(sid in skills, f"몬스터 {m_['model']}: 스킬 {sid} 이 SkillLibrary 에 없음")
all_src = "\n".join(open(p, encoding="utf-8").read() for p in glob.glob(os.path.join(S, "**", "*.cs"), recursive=True))
used_skill_ids = set(re.findall(r'SkillLibrary\.Get\("(\w+)"\)', all_src))
for sid in sorted(used_skill_ids): chk(sid in skills, f"코드가 부르는 스킬 {sid} 이 SkillLibrary 에 없음")
given = set(re.findall(r'(?:Give|HasItem|Owns|Take|ItemPickup\.Spawn)\("(\w+)"', all_src))
for iid in sorted(given - {"gold"}): chk(iid in item_ids, f"코드가 주고받는 아이템 {iid} 이 ItemDef 에 없음")
# 테스트 도구 이야기 단계(Crafting/DebugStageMath): 아이템 · 기록 아이디가 실제 코드에 있는지
dbg = read(os.path.join("Crafting", "DebugStageMath.cs"))
for iid in re.findall(r'\("(\w+)",\s*\d+\)', dbg): chk(iid in item_ids, f"테스트 단계: 아이템 {iid} 이 ItemDef 에 없음")
other_src = all_src.replace(dbg, "")
for blk in re.findall(r'(?:done|active)\s*=\s*new\[\]\s*\{([^}]*)\}', dbg):
    for fid in re.findall(r'"(\w+)"', blk): chk(f'"{fid}"' in other_src, f"테스트 단계: 기록 {fid} 를 쓰는 코드가 없음(아이디 오타?)")
for i in items:
    if i.get("type") in ("Armor", "Artifact", "Weapon") and not i.get("description"): problems.append(f"장비 {i.get('id')}: 설명 없음")
dup = [x for x in item_ids if [i.get("id") for i in items].count(x) > 1]; chk(not dup, f"아이템 아이디 중복: {dup}")

# ── 쓰기
stamp = datetime.datetime.now().strftime("%Y-%m-%d %H:%M")
data = {"generated": stamp, "source": "unity/Assets/Scripts (tools/export_game_data.py)", "counts": {"items": len(items), "skills": len(skills), "quests": len(quests), "hunts": len(hunts),
        "recipes": len(recipes), "monsters_built": len(monsters), "enemy_prefabs": len(enemy_prefabs), "scripts": len(scripts)},
        "items": items, "skills": list(skills.values()), "quests": quests, "quest_ids": quest_ids, "hunts": hunts, "recipes": recipes, "monsters": monsters,
        "enemy_prefabs": enemy_prefabs, "constants": constants, "controls": controls, "save_fields": save_fields, "scripts": scripts}
json.dump(data, open(os.path.join(OUT, "game_data.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

def write_csv(name, rows, cols):
    with open(os.path.join(OUT, name), "w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f); w.writerow(cols)
        for r in rows: w.writerow([json.dumps(r.get(c), ensure_ascii=False) if isinstance(r.get(c), (list, dict)) else ("" if r.get(c) is None else r.get(c)) for c in cols])
write_csv("items.csv", items, ["id", "name", "type", "slot", "grade", "damageMultiplier", "kit", "stats", "model", "attachBone", "maxStack", "value", "description"])
write_csv("skills.csv", list(skills.values()), ["id", "name", "basePower", "coinPower", "coinCount", "damageMultiplier", "cooldown", "sanityCost", "range", "angle", "attribute",
                                                "isAreaAttack", "areaRadius", "isProjectile", "canBeClashed", "unblockable", "mustClash", "energyCost", "energyGain", "status", "description"])
write_csv("quests.csv", quests, ["id", "title", "giver", "itemId", "itemName", "itemCount", "rewardExp", "rewardGold", "rewardItems", "summary"])
write_csv("hunts.csv", hunts, ["id", "title", "giver", "zoneName", "monsterKind", "monsterName", "need", "baseExp", "baseGold", "minLevel", "maxAlive"])
write_csv("recipes.csv", recipes, ["id", "result", "pattern", "keys", "shapeless", "showcase", "note"])
write_csv("monsters.csv", monsters, ["model", "displayName", "attribute", "health", "stagger", "speed", "exp", "score", "minWave", "maxPerWave", "skills"])
write_csv("controls.csv", controls, ["key", "action"])
write_csv("save_fields.csv", save_fields, ["field", "type", "default"])
write_csv("scripts.csv", scripts, ["file", "folder", "lines", "types", "summary"])
crows = [{"file": f, "name": k, "value": v} for f, d in constants.items() for k, v in d.items()]
write_csv("constants.csv", crows, ["file", "name", "value"])
with open(os.path.join(OUT, "integrity_report.md"), "w", encoding="utf-8") as f:
    f.write(f"# 데이터 참조 점검 ({stamp})\n\n`python3 tools/export_game_data.py` 가 만든 보고서. 코드끼리 서로 가리키는 아이디가 실제로 있는지 봄(Unity 없이 할 수 있는 안전한 점검).\n\n")
    f.write("| 항목 | 개수 |\n|---|---|\n" + "".join(f"| {k} | {v} |\n" for k, v in data["counts"].items()) + "\n")
    f.write(f"## 문제 {len(problems)}건\n" + ("".join(f"- ✘ {p}\n" for p in problems) if problems else "- ✔ 없음\n"))
    f.write(f"\n## 참고 {len(notes)}건(대체 동작이 있어 문제는 아님)\n" + "".join(f"- △ {n}\n" for n in notes))
print(f"✔ backup/data — 아이템 {len(items)} · 스킬 {len(skills)} · 퀘스트 {len(quests)} · 토벌 {len(hunts)} · 제작법 {len(recipes)} · 몬스터 {len(monsters)}(+프리팹 {len(enemy_prefabs)}) · 수치 파일 {len(constants)} · 스크립트 {len(scripts)}")
print(f"  참조 점검: 문제 {len(problems)} · 참고 {len(notes)}")
for p in problems[:30]: print("  ✘", p)
