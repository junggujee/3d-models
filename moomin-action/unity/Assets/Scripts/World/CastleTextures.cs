using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 성 안 질감(docs/TEXTURES.md): 알현실 = 대리석 + 금박 카펫 · 도서관 = 짙은 나무 + 양피지 · 지하감옥 = 젖은 돌 + 녹슨 쇠.
    /// 그림 = tools/castle_texture_art.py → Resources/World/Castle/&lt;이름&gt;.png, UV = Blender 의 box_uv_mats(타일 길이 미터, 두 곳이 같아야 함).
    /// 재질 이름으로 찾아 복사본에 그림을 붙임(FBX 원본 재질은 그대로). keep = 그림에 색이 들어 있어 재질 색을 흰색으로.
    /// </summary>
    public static class CastleTextures
    {
        public struct Rule { public string tex; public bool keep; public float gloss; public Rule(string t, bool k, float g) { tex = t; keep = k; gloss = g; } }

        public static readonly Dictionary<string, Rule> Hall = new Dictionary<string, Rule>
        {
            { "Hall_Marble", new Rule("Marble", false, 0.75f) }, { "Hall_Stone", new Rule("Marble", false, 0.55f) },
            { "Hall_Hex", new Rule("Marble", false, 0.7f) }, { "Hall_Vault", new Rule("Marble", false, 0.35f) },
            { "Hall_Carpet", new Rule("GoldCarpet", true, 0.12f) }, { "Hall_Wood", new Rule("DarkWood", false, 0.3f) },
        };
        public static readonly Dictionary<string, Rule> Library = new Dictionary<string, Rule>
        {
            { "Lib_Wood", new Rule("DarkWood", false, 0.35f) }, { "Lib_WoodDark", new Rule("DarkWood", false, 0.35f) }, { "Lib_WoodLight", new Rule("DarkWood", false, 0.35f) },
            { "Lib_Paper", new Rule("Parchment", false, 0.05f) }, { "Lib_Cream", new Rule("Parchment", false, 0.08f) }, { "Lib_CreamShade", new Rule("Parchment", false, 0.08f) },
        };
        public static readonly Dictionary<string, Rule> Dungeon = new Dictionary<string, Rule>
        {
            { "Dun_Stone", new Rule("WetStone", false, 0.6f) }, { "Dun_StoneDark", new Rule("WetStone", false, 0.6f) }, { "Dun_Rock", new Rule("WetStone", false, 0.5f) },
            { "Dun_Iron", new Rule("RustIron", true, 0.35f) }, { "Dun_Wood", new Rule("DarkWood", false, 0.25f) }, { "Dun_WoodDark", new Rule("DarkWood", false, 0.25f) },
        };

        // 바다 · 선착장 · 용궁(tools/sea_texture_art.py → Resources/World/Sea). 모래 바닥·바다 밑은 맑은 수채화 모래, 선착장 나무는 따뜻한 나뭇결, 용궁은 진주빛.
        public static readonly Dictionary<string, Rule> Seaside = new Dictionary<string, Rule>
        {
            { "Sea_Sand", new Rule("SandWash", false, 0.05f) }, { "Sea_WetSand", new Rule("SandWash", false, 0.3f) }, { "Sea_Bed", new Rule("SandWash", false, 0.1f) },
            { "Pier_Wood", new Rule("PierWood", false, 0.15f) }, { "Pier_WoodLight", new Rule("PierWood", false, 0.15f) }, { "Pier_DarkWood", new Rule("PierWood", false, 0.15f) },
            { "Harbor_Red", new Rule("Wash", false, 0.05f) }, { "Harbor_White", new Rule("Wash", false, 0.05f) }, { "Harbor_Blue", new Rule("Wash", false, 0.05f) },
            { "Harbor_Roof", new Rule("Wash", false, 0.05f) }, { "Sea_Rock", new Rule("Wash", false, 0.1f) },
        };
        public static readonly Dictionary<string, Rule> Palace = new Dictionary<string, Rule>
        {
            { "Palace_StoneA", new Rule("Pearl", false, 0.65f) }, { "Palace_StoneB", new Rule("Pearl", false, 0.65f) }, { "Palace_StoneDark", new Rule("Pearl", false, 0.6f) },
            { "Palace_Statue", new Rule("Pearl", false, 0.7f) }, { "Palace_White", new Rule("Pearl", false, 0.7f) }, { "Palace_Roof", new Rule("Pearl", false, 0.7f) },
            { "Palace_Shell", new Rule("Pearl", false, 0.8f) },
        };

        // 천상국(tools/sky_texture_art.py → Resources/World/Sky): 솜구름 · 금빛 번개 장식 · 구름결 대리석(금 번개 상감)
        public static readonly Dictionary<string, Rule> Sky = new Dictionary<string, Rule>
        {
            { "Sky_Cloud", new Rule("Cotton", false, 0.0f) },
            { "Sky_Gold", new Rule("GoldBolt", false, 0.7f) }, { "Sky_GoldDeep", new Rule("GoldBolt", false, 0.6f) },
            { "Sky_Marble", new Rule("CloudMarble", false, 0.6f) }, { "Sky_White", new Rule("CloudMarble", false, 0.55f) }, { "Sky_Statue", new Rule("CloudMarble", false, 0.4f) },
        };

        /// <summary>root 아래 모든 렌더러에서 규칙 표에 있는 재질을 그림 붙은 복사본으로 바꿈(재질 이름 앞부분 일치 — "Hall_Marble (Instance)" 도 잡음).</summary>
        public static void Apply(GameObject root, Dictionary<string, Rule> rules, string folder = "World/Castle/")
        {
            var made = new Dictionary<string, Material>(); var texs = new Dictionary<string, Texture2D>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = r.sharedMaterials; bool any = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    string key = ms[i].name; int sp = key.IndexOf(' '); if (sp > 0) key = key.Substring(0, sp);
                    if (!rules.TryGetValue(key, out var rule)) continue;
                    if (!made.TryGetValue(key, out var m))
                    {
                        if (!texs.TryGetValue(rule.tex, out var tex)) { tex = Resources.Load<Texture2D>(folder + rule.tex); texs[rule.tex] = tex; }
                        if (tex == null) { made[key] = null; continue; }                                   // 그림이 없으면 원래 재질 그대로
                        tex.wrapMode = TextureWrapMode.Repeat; tex.anisoLevel = 4;
                        m = new Material(ms[i]) { name = key + "_Tex", mainTexture = tex };
                        if (rule.keep) { m.color = Color.white; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white); }
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", rule.gloss);
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", rule.gloss);
                        made[key] = m;
                    }
                    if (m == null) continue;
                    ms[i] = m; any = true;
                }
                if (any) r.sharedMaterials = ms;
            }
        }
    }
}
