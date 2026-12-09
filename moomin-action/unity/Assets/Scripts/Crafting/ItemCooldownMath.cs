using System.Collections.Generic;

namespace MoominAction
{
    /// <summary>
    /// 소모품 재사용 대기시간(2026-12, 사용자 선택 "보통": 작은 회복 3~5초 · 큰 회복 10~15초 · 특수 30초). 순수 C# — status_tests.
    /// 같은 묶음(group)은 쿨타임을 함께 씀(예: 생선·빵 = "식사" — 연달아 먹기 방지). 묶음이 없으면 아이템 아이디 따로.
    /// 시간은 호출하는 쪽(Inventory = Time.time)이 넘김 → 일시정지 중엔 흐르지 않음.
    /// </summary>
    public static class ItemCooldownMath
    {
        /// <summary>아이템별 (초, 묶음). 표에 없는 소모품 = Default.</summary>
        public static readonly Dictionary<string, (float sec, string group)> Table = new Dictionary<string, (float, string)>
        {
            { "potion_red",    (8f,  "heal_potion") },    // 체력 50
            { "potion_blue",   (5f,  "stamina_potion") }, // 스태미나 100
            { "bread",         (3f,  "meal") },           // 체력 20
            { "fish_mackerel", (4f,  "meal") },           // 체력 35
            { "fish_snapper",  (10f, "meal") },           // 체력 70
            { "bear_honey",    (12f, "meal") },           // 체력 80
            { "fish_salmon",   (15f, "meal") },           // 체력 120
        };
        public const float Default = 5f;

        public static float Seconds(string id) => id != null && Table.TryGetValue(id, out var v) ? v.sec : Default;
        public static string Key(string id) => id != null && Table.TryGetValue(id, out var v) && !string.IsNullOrEmpty(v.group) ? v.group : id ?? "";
    }

    /// <summary>쿨타임 기록(묶음 → 다시 쓸 수 있는 시각). 저장하지 않음(불러오면 바로 사용 가능).</summary>
    public class ItemCooldowns
    {
        readonly Dictionary<string, (float until, float total)> map = new Dictionary<string, (float, float)>();
        public bool Ready(string id, float now) => Left(id, now) <= 0f;
        public float Left(string id, float now) => map.TryGetValue(ItemCooldownMath.Key(id), out var v) ? System.Math.Max(0f, v.until - now) : 0f;
        /// <summary>0(다 참) ~ 1(방금 씀).</summary>
        public float Ratio(string id, float now) => map.TryGetValue(ItemCooldownMath.Key(id), out var v) && v.total > 0f ? System.Math.Max(0f, v.until - now) / v.total : 0f;
        public void Start(string id, float now) { float s = ItemCooldownMath.Seconds(id); if (s > 0f) map[ItemCooldownMath.Key(id)] = (now + s, s); }
        public void Clear() => map.Clear();
    }
}
