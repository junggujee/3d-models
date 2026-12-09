using System;
using System.Collections.Generic;
using System.Linq;
using MoominAction;

/// <summary>
/// 서릿발의 반란 난전 시뮬레이션 — Unity 없이 2D 평면에서 0.05초 단위로 두 진영을 싸움 붙여 승패·남은 고래·시간을 셈.
/// 그대로 쓰는 실제 코드: RebellionFlow/RebellionMath(막 흐름 · 증원 · 장군 · 승패 · 재도전 · 아군 수치 · 상대 점수), LevelMath.CoinBonus/EnemyHealthScale/EnemyAttackBonus,
///   EquipmentMath.Damage/FinalPower(피해 공식).
/// 게임 값을 옮겨 적은 것(바꾸면 여기도): 반란 병사(MoominSetup BuildMonster 150hp · 경직 70 · 속도 3.6 · 무적 0.1초, SkillLibrary REBEL_THRUST/SWEEP),
///   서릿발 장군(1300hp · 경직 420 · FROST_THRUST/SWEEP/SLAM, 2단계 BLIZZARD, 얼음 갑옷 평균 2겹), EnemyCombatController(맞으면 0.25초 움찔 · 공격 중 슈퍼아머),
///   SkirmishAlly(돌고래 속도 2.4 · 사거리 1.25 · 0.33초 뒤 타격 · 맞으면 취소 · 0.75m 밀어내기), 민미(체력 100+12/Lv · 공격력 10+0.5/Lv · 연속 베기 등).
/// 단순화: 길막힘·지형 없음, 반란군 방어/회피 없음(실제보다 반란군이 조금 약함), 민미 회피·방어는 받는 피해 비율로 대신함.
/// </summary>
static class Sim
{
    const float Dt = 0.05f;
    enum Side { Ally, Rebel }
    class Skill { public int b, c, n; public float mult, cd, windup, hit, interval, recovery, range; public bool area; public float radius; public Skill(int b, int c, int n, float mult, float cd, float windup, float hit, float interval, float recovery, float range, bool area = false, float radius = 0) { this.b = b; this.c = c; this.n = n; this.mult = mult; this.cd = cd; this.windup = windup; this.hit = hit; this.interval = interval; this.recovery = recovery; this.range = range; this.area = area; this.radius = radius; } }
    class Unit
    {
        public Side side; public string kind; public float x, z, hp, maxHp, speed, attack = 10f, defense = 1f, reach; public int level = 1;
        public float busyUntil, stunUntil, lastHit = -9f, invul = 0.1f, staggerMax = 70f, stagger, lastStaggerHit = -9f, vuln = 1f;
        public bool Alive => hp > 0f; public bool isPlayer, isGeneral;
        // 공격 실행(적·민미)
        public Skill exec; public Unit execTarget; public float execStart; public int coinsDone; public Dictionary<Skill, float> ready = new();
        // 아군 박치기
        public float nextAttack, strikeAt = -1f; public Unit foe; public float nextLook;
        public float nextDecision, homeX, homeZ;
    }

    static readonly Skill Thrust = new(7, 3, 2, 0.9f, 4f, 0.4f, 0.37f, 0.5f, 0.5f, 2.8f);
    static readonly Skill Sweep = new(8, 3, 1, 0.95f, 7f, 0.5f, 0.37f, 0.5f, 0.6f, 3.0f);
    static readonly Skill GThrust = new(12, 5, 2, 1.0f, 5f, 0.45f, 0.37f, 0.55f, 0.5f, 4.0f);
    static readonly Skill GSweep = new(14, 6, 2, 1.05f, 8f, 0.55f, 0.37f, 0.6f, 0.6f, 4.2f);
    static readonly Skill GSlam = new(22, 8, 1, 1.25f, 12f, 0.85f, 0.43f, 0.8f, 1.0f, 4.2f, true, 4.2f);
    static readonly Skill GBlizzard = new(8, 3, 4, 0.8f, 13f, 0.6f, 0.37f, 0.3f, 0.8f, 5f, true, 5f);
    // 민미(스파크 검): 연속 베기 3타 · 불꽃 찌르기 · 별빛 난무
    static readonly Skill PCombo = new(10, 3, 3, 1.0f, 0f, 0.05f, 0.35f, 0.5f, 0.35f, 2.1f);
    static readonly Skill PThrust = new(14, 6, 2, 1.2f, 8f, 0.1f, 0.4f, 0.55f, 0.4f, 2.8f);
    static readonly Skill PStar = new(14, 5, 5, 1.3f, 20f, 0.1f, 0.33f, 0.42f, 0.5f, 3.2f, true, 3.2f);

    public class Profile { public string name; public int level; public bool fights; public float weaponMult, damageTaken, bossDodge = 1f; public int potions; }
    static Profile cur;
    public class Result { public bool won, playerDied; public int whalesAfterAct0 = -1, whalesEnd, tries0, tries1; public float time; }

    public static bool Trace;
    static Random rng;
    static List<Unit> units;
    static float now;

    public static Result Run(Profile pf, int seed, int maxTries = 3)
    {
        rng = new Random(seed); cur = pf; var res = new Result(); var flow = new RebellionFlow();
        int whales = RebellionMath.WhaleTotal; int act = 0; int tries = 0; float total = 0f;
        var player = new Unit { side = Side.Ally, kind = "민미", isPlayer = true, level = pf.level, speed = 5f, reach = 1.6f, invul = 0.05f };
        player.maxHp = 100f + 12f * (pf.level - 1); player.attack = 10f + 0.5f * (pf.level - 1); player.defense = pf.damageTaken;
        int potions = pf.potions;
        while (true)
        {
            tries++; if (act == 0) res.tries0 = tries; else res.tries1 = tries;
            player.hp = player.maxHp; player.stunUntil = player.busyUntil = 0; player.exec = null; player.x = 0; player.z = -1.5f;
            var outcome = RunAct(flow, act, whales, pf, player, ref potions, out float t, out int whalesLeft);
            total += t;
            if (outcome == RebelEvent.ActWon)
            {
                if (act == 0) { res.whalesAfterAct0 = whalesLeft; whales = whalesLeft; act = 1; tries = 0; continue; }
                res.won = true; res.whalesEnd = whalesLeft; break;
            }
            if (!player.Alive) { res.playerDied = true; res.whalesEnd = whalesLeft; break; }
            if (tries >= maxTries) { res.whalesEnd = whalesLeft; break; }
            whales = flow.RetryWhales;                                       // 재도전(실제 RetryWhales)
        }
        res.time = total; return res;
    }

    static RebelEvent RunAct(RebellionFlow flow, int act, int whales, Profile pf, Unit player, ref int potions, out float time, out int whalesLeft)
    {
        units = new List<Unit>(); now = 0f; flow.StartAct(act, whales);
        player.ready.Clear(); units.Add(player);
        int lv = pf.level; int rebelLv = RebellionMath.RebelLevel(lv);
        void Ally(RebellionMath.Ally k, float x, float z)
        {
            var u = new Unit { side = Side.Ally, kind = k.ToString(), x = x, z = z, level = lv, hp = RebellionMath.AllyHealth(k, lv), invul = 0.2f, speed = k == RebellionMath.Ally.Dolphin ? 2.4f * 1.04f : 2.8f, reach = k == RebellionMath.Ally.Dolphin ? 1.25f : 1.35f };
            u.maxHp = u.hp; u.homeX = x; u.homeZ = z; u.nextAttack = (float)(0.3 + rng.NextDouble() * 1.2); units.Add(u);
        }
        for (int i = 0; i < whales; i++) { float a = i * 2.39996f, r = 1.6f + 0.55f * MathF.Sqrt(i); Ally(RebellionMath.Ally.Dolphin, MathF.Cos(a) * r, MathF.Sin(a) * r); }
        Ally(RebellionMath.Ally.Jailer, 2f, 0f);
        if (act == 1) for (int i = 0; i < RebellionMath.GuardCount; i++) Ally(RebellionMath.Ally.Guard, (i - 1) * 2.4f, 2.5f);
        float gateZ = act == 0 ? -14f : -18f;
        var queue = new List<(float at, bool general)>();
        void Wave(int n, float delay) { for (int i = 0; i < n; i++) queue.Add((now + delay + 0.35f * i, false)); }
        Wave(RebellionMath.FirstWave[act], act == 0 ? 2.5f : 3f);
        int spawnedIdx = 0;
        while (true)
        {
            now += Dt;
            // 등장
            for (int q = 0; q < queue.Count; q++)
            {
                if (queue[q].at > now || queue[q].at < 0) continue; bool gen = queue[q].general; queue[q] = (-1, gen);
                if (gen) SpawnGeneral(lv, gateZ); else { SpawnRebel(rebelLv, gateZ, spawnedIdx++); flow.Spawned(); }
            }
            int wAlive = units.Count(u => u.Alive && u.kind == "Dolphin"), rAlive = units.Count(u => u.Alive && u.side == Side.Rebel && !u.isGeneral);
            var ev = flow.Step(wAlive, rAlive);
            if (Trace && ev != RebelEvent.None) Console.WriteLine($"  [{now,6:0.0}s] 막{act} {ev} 고래{wAlive} 반란{rAlive} 대기{flow.Pending}");
            if (Trace && ((int)(now / Dt)) % 200 == 0) { var gg = units.FirstOrDefault(u => u.isGeneral); Console.WriteLine($"  [{now,6:0.0}s] 고래{wAlive} 반란{rAlive} 대기{flow.Pending} 민미{player.hp:0}/{player.maxHp:0} 장군{(gg == null ? "-" : gg.hp.ToString("0"))}"); }
            if (ev == RebelEvent.Reinforce) Wave(RebellionMath.Reinforce[act], 1.2f);
            else if (ev == RebelEvent.GeneralArrives) queue.Add((now + 2f, true));
            else if (ev == RebelEvent.ActWon || ev == RebelEvent.Lost) { time = now; whalesLeft = wAlive; return ev; }
            if (!player.Alive) { time = now; whalesLeft = wAlive; return RebelEvent.Lost; }
            if (now > 600f) { time = now; whalesLeft = wAlive; return RebelEvent.Lost; }
            // 민미 물약
            if (player.Alive && player.hp < player.maxHp * 0.35f && potions > 0) { potions--; player.hp = Math.Min(player.maxHp, player.hp + player.maxHp * 0.4f); }
            foreach (var u in units.ToList()) { if (!u.Alive) continue; if (u.side == Side.Rebel || (u.isPlayer && pf.fights)) Fighter(u, pf); else if (!u.isPlayer) AllyTick(u); }
            Separate();
            foreach (var u in units) if (u.Alive && u.staggerMax > 0 && now - u.lastStaggerHit > 4f) u.stagger = Math.Max(0, u.stagger - 10f * Dt);
            var g = units.FirstOrDefault(u => u.isGeneral && !u.Alive && u.hp <= 0 && u.maxHp > 0 && !u.kind.EndsWith("!"));
            if (g != null) { g.kind += "!"; flow.GeneralDefeated(); }
        }
    }

    static void SpawnRebel(int lv, float gateZ, int i)
    {
        var u = new Unit { side = Side.Rebel, kind = "Rebel", level = lv, x = ((i % 3) - 1) * 1.8f, z = gateZ + 2.5f + (i / 3 % 3) * 1.6f, speed = 3.6f, reach = 0f };
        u.maxHp = u.hp = 150f * LevelMath.EnemyHealthScale(lv); u.attack = 10f + LevelMath.EnemyAttackBonus(lv); u.staggerMax = 70f; u.nextDecision = now + (float)rng.NextDouble() * 0.6f;
        units.Add(u);
    }
    static void SpawnGeneral(int playerLv, float gateZ)
    {
        int lv = Math.Max(12, playerLv + 3);
        var u = new Unit { side = Side.Rebel, kind = "General", isGeneral = true, level = lv, x = 0, z = gateZ + 3f, speed = 3.5f };
        u.maxHp = u.hp = 1300f * LevelMath.EnemyHealthScale(lv); u.attack = 10f + LevelMath.EnemyAttackBonus(lv); u.staggerMax = 420f; u.defense = 0.7f;   // 얼음 갑옷 평균 2겹(-30%)
        units.Add(u);
    }

    static float Dist(Unit a, Unit b) { float dx = a.x - b.x, dz = a.z - b.z; return MathF.Sqrt(dx * dx + dz * dz); }
    static void Toward(Unit u, float tx, float tz, float spd)
    {
        float dx = tx - u.x, dz = tz - u.z, m = MathF.Sqrt(dx * dx + dz * dz); if (m < 0.001f) return;
        float s = Math.Min(m, spd * Dt); u.x += dx / m * s; u.z += dz / m * s;
    }

    // 반란군 · 장군 · (싸우는) 민미: 상대 고르기 → 다가감 → 기술(선딜 → 코인마다 타격 → 후딜)
    static void Fighter(Unit u, Profile pf)
    {
        if (u.exec != null) { ExecTick(u); return; }
        if (now < u.stunUntil || now < u.busyUntil) return;
        if (now < u.nextDecision && u.execTarget != null && u.execTarget.Alive) { /* 계속 쫓음 */ }
        else
        {
            u.nextDecision = now + 0.4f;
            u.execTarget = u.isPlayer ? Nearest(u, Side.Rebel) : PickForRebel(u);
        }
        var t = u.execTarget; if (t == null || !t.Alive) return;
        var skills = Skills(u); var best = skills.FirstOrDefault(s => (!u.ready.TryGetValue(s, out var r) || now >= r));
        float d = Dist(u, t), want = (best != null ? best.range : skills[0].range) - 0.4f;
        if (d > want) { Toward(u, t.x, t.z, u.speed); return; }
        if (best == null) return;
        u.exec = best; u.execStart = now; u.coinsDone = 0; u.ready[best] = now + Math.Max(best.cd, 0.01f);
    }
    static List<Skill> Skills(Unit u)
    {
        if (u.isPlayer) return new List<Skill> { PStar, PThrust, PCombo };
        if (u.isGeneral) { var l = new List<Skill> { GSlam, GSweep, GThrust }; if (u.hp <= u.maxHp * 0.5f) l.Insert(0, GBlizzard); return l; }
        return new List<Skill> { Sweep, Thrust };
    }
    static void ExecTick(Unit u)
    {
        var s = u.exec; float t = now - u.execStart - s.windup;
        if (now < u.stunUntil) { u.exec = null; return; }                    // 경직 = 기술 끊김
        while (u.coinsDone < s.n && t >= s.hit + s.interval * u.coinsDone) { Coin(u, s); u.coinsDone++; }
        if (t >= s.hit + s.interval * (s.n - 1) + s.recovery) u.exec = null;
    }
    static void Coin(Unit u, Skill s)
    {
        IEnumerable<Unit> targets;
        Side foe = u.side == Side.Ally ? Side.Rebel : Side.Ally;
        if (s.area) targets = units.Where(o => o.Alive && o.side == foe && Dist(u, o) <= s.radius + 0.6f).ToList();
        else { var t = u.execTarget; targets = t != null && t.Alive && Dist(u, t) <= s.range + 0.6f ? new[] { t } : Array.Empty<Unit>(); }
        bool heads = rng.NextDouble() < 0.5;
        foreach (var t in targets)
        {
            int bonus = LevelMath.CoinBonus(u.level, t.level);
            int power = EquipmentMath.FinalPower(s.b, LevelMath.CoinPower(s.c, bonus), heads, 0);
            float mult = s.mult * (u.isPlayer ? Profiles.WeaponMult : 1f);
            float area = s.area && t.side == Side.Ally && !t.isPlayer ? RebellionMath.AllyAreaTaken : 1f;   // 실제: CombatResolver.ApplyHit
            float dodge = u.isGeneral && t.isPlayer ? cur.bossDodge : 1f;                                   // 장군 기술은 예고가 있어 피함(가정)
            int dmg = EquipmentMath.Damage(power, u.attack, mult, t.defense * t.vuln * area * dodge);
            Hurt(t, dmg, u.isPlayer ? dmg * 0.8f : dmg * 0.5f);
        }
    }
    static void Hurt(Unit t, float dmg, float stagger, bool flinch = true)
    {
        if (!t.Alive || now - t.lastHit < t.invul) return; t.lastHit = now;
        t.hp = Math.Max(0, t.hp - dmg);
        if (t.side == Side.Rebel)
        {
            if (flinch && t.exec == null && now >= t.stunUntil) t.busyUntil = Math.Max(t.busyUntil, now + 0.25f);   // 움찔(공격 중 슈퍼아머)
            if (now >= t.stunUntil) { t.stagger += stagger; t.lastStaggerHit = now; if (t.stagger >= t.staggerMax) { t.stagger = 0; t.stunUntil = now + 3f; t.exec = null; t.vuln = 1.5f; } }
            if (now >= t.stunUntil) t.vuln = 1f;
        }
        else if (!t.isPlayer) t.strikeAt = -1f;                                          // 아군: 맞으면 박치기 취소
    }
    static Unit PickForRebel(Unit u)
    {
        Unit best = null; float bs = float.MaxValue;
        foreach (var o in units) { if (!o.Alive || o.side != Side.Ally) continue; float s = RebellionMath.TargetScore(Dist(u, o), o.isPlayer, u.isGeneral); if (s < bs) { bs = s; best = o; } }
        return best;
    }
    static Unit NearestFoeForAlly(Unit a)
    {
        Unit best = null; float bd = float.MaxValue;
        foreach (var o in units) { if (!o.Alive || o.side != Side.Rebel || !RebellionMath.AllyTargets(o.isGeneral)) continue; float d = Dist(a, o); if (d < bd) { bd = d; best = o; } }
        return best;
    }
    static Unit Nearest(Unit u, Side side)
    {
        Unit best = null; float bd = float.MaxValue;
        foreach (var o in units) { if (!o.Alive || o.side != side) continue; float d = Dist(u, o); if (d < bd) { bd = d; best = o; } }
        return best;
    }

    // 아군(SkirmishAlly)
    static void AllyTick(Unit a)
    {
        if (a.strikeAt > 0 && now >= a.strikeAt)
        {
            a.strikeAt = -1f; var f = a.foe;
            if (f != null && f.Alive && Dist(a, f) <= a.reach + 1.2f) { var k = (RebellionMath.Ally)Enum.Parse(typeof(RebellionMath.Ally), a.kind); float d = RebellionMath.AllyDamage(k, a.level) * f.vuln; Hurt(f, d * f.defense, RebellionMath.AllyDamage(k, a.level) * RebellionMath.AllyStaggerRatio, flinch: false); }
        }
        if (now >= a.nextLook || a.foe == null || !a.foe.Alive) { a.nextLook = now + 0.5f; a.foe = NearestFoeForAlly(a); }
        var foe = a.foe; if (foe == null) { Toward(a, a.homeX, a.homeZ, a.speed); return; }   // 장군만 남음 → 제자리로 물러나 응원
        float want = a.reach + 0.35f;
        if (Dist(a, foe) > want) { Toward(a, foe.x, foe.z, a.speed); return; }
        if (now >= a.nextAttack && a.strikeAt < 0)
        {
            var k = (RebellionMath.Ally)Enum.Parse(typeof(RebellionMath.Ally), a.kind);
            a.nextAttack = now + RebellionMath.AllyInterval(k) * (float)(0.85 + rng.NextDouble() * 0.35); a.strikeAt = now + 0.33f;
        }
    }
    static void Separate()
    {
        var al = units.Where(u => u.Alive).ToList();
        for (int i = 0; i < al.Count; i++)
            for (int j = i + 1; j < al.Count; j++)
            {
                var a = al[i]; var b = al[j]; float min = (a.isGeneral || b.isGeneral) ? 1.1f : 0.7f;
                float dx = a.x - b.x, dz = a.z - b.z, m = MathF.Sqrt(dx * dx + dz * dz); if (m >= min || m < 0.0001f) continue;
                float push = (min - m) * 0.5f; a.x += dx / m * push; a.z += dz / m * push; b.x -= dx / m * push; b.z -= dz / m * push;
            }
    }
}

static class Profiles
{
    public static float WeaponMult = 1.2f;
    static void Main(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 200;
        if (args.Length > 1 && args[1] == "trace") { Sim.Trace = true; var r = Sim.Run(new Sim.Profile { name = "보통", level = 15, fights = true, weaponMult = 1.2f, damageTaken = 0.7f, potions = 3 }, 1000, 1); Console.WriteLine($"won={r.won} died={r.playerDied} whales={r.whalesEnd}"); return; }
        var list = new List<Sim.Profile>();
        foreach (int lv in new[] { 8, 15, 25 })
        {
            list.Add(new Sim.Profile { name = "구경만 함", level = lv, fights = false, weaponMult = 1.2f, damageTaken = 1f, potions = 0 });
            list.Add(new Sim.Profile { name = "보통", level = lv, fights = true, weaponMult = 1.2f, damageTaken = 0.7f, bossDodge = 0.4f, potions = 3 });
            list.Add(new Sim.Profile { name = "잘함", level = lv, fights = true, weaponMult = 1.45f, damageTaken = 0.5f, bossDodge = 0.3f, potions = 3 });
        }
        Console.WriteLine($"서릿발의 반란 시뮬레이션 — 프로필마다 {n}번 (재도전은 막마다 최대 3번)");
        Console.WriteLine("Lv  민미        첫판승리  최종승리  민미사망  1막뒤고래  끝고래(승리시)  평균시간");
        foreach (var pf in list)
        {
            WeaponMult = pf.weaponMult;
            var rs = Enumerable.Range(0, n).Select(i => Sim.Run(pf, 1000 + i)).ToList();
            double first = rs.Count(r => r.won && r.tries0 == 1 && r.tries1 == 1) * 100.0 / n, win = rs.Count(r => r.won) * 100.0 / n, died = rs.Count(r => r.playerDied) * 100.0 / n;
            var a0 = rs.Where(r => r.whalesAfterAct0 >= 0).Select(r => (double)r.whalesAfterAct0).DefaultIfEmpty(-1).Average();
            var we = rs.Where(r => r.won).Select(r => (double)r.whalesEnd).DefaultIfEmpty(-1).Average();
            Console.WriteLine($"{pf.level,2}  {pf.name,-8}  {first,7:0}%  {win,7:0}%  {died,7:0}%  {a0,9:0.0}  {we,13:0.0}  {rs.Average(r => r.time),7:0}초");
        }
    }
}
