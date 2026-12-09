using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static MoominAction.UI.UIFactory;

namespace MoominAction.UI
{
    /// <summary>
    /// HUD 장식 그림 v2(귀족풍 금박 — tools/hud_art.py → Resources/UI/Hud/*.png, 2배 해상도 · pixelsPerUnit 200).
    /// 9분할 테두리(그림 px)는 hud_art.py 의 BORDER 와 같아야 함. 그림이 없으면 UITheme 기본 스프라이트로 대체.
    /// </summary>
    public static class HudArt
    {
        static readonly Dictionary<string, Sprite> cache = new();
        static readonly Dictionary<string, Vector4> BORDER = new()
        {
            { "Panel", new Vector4(96, 96, 96, 96) }, { "BarFrame", new Vector4(44, 0, 44, 0) }, { "BarFrameThin", new Vector4(30, 0, 30, 0) },
            { "ItemSlot", new Vector4(40, 40, 40, 40) }, { "Back", new Vector4(4, 4, 4, 4) },
        };
        static Sprite Load(string name, Sprite fallback)
        {
            if (cache.TryGetValue(name, out var s)) return s != null ? s : fallback;
            var tex = Resources.Load<Texture2D>("UI/Hud/" + name);
            if (tex != null)
            {
                tex.wrapMode = name == "Damask" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear;
                BORDER.TryGetValue(name, out var b);
                s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 200f, 0, SpriteMeshType.FullRect, b); s.name = name;
            }
            cache[name] = s; return s != null ? s : fallback;
        }
        public static Sprite Panel => Load("Panel", UITheme.Frame);
        public static Sprite Divider => Load("Divider", null);
        public static Sprite BarFrame => Load("BarFrame", UITheme.Bar);
        public static Sprite BarFrameThin => Load("BarFrameThin", UITheme.Bar);
        public static Sprite Fill => Load("Fill", UITheme.White);
        public static Sprite Back => Load("Back", UITheme.White);
        public static Sprite Medal => Load("Medal", UITheme.Slot);
        public static Sprite ItemSlot => Load("ItemSlot", UITheme.Slot);
        public static Sprite KeyBadge => Load("KeyBadge", UITheme.Slot);
        public static Texture2D Damask { get { Load("Damask", null); return Resources.Load<Texture2D>("UI/Hud/Damask"); } }
        public enum Tier { Bronze, Silver, Gold, Diamond, Rainbow }
        public static Sprite SkillFrame(Tier t) => Load("Skill_" + t, UITheme.Slot);

        /// <summary>장식 판(9분할) + 판 안의 아주 옅은 다마스크 무늬. 반환 = 판 RectTransform.</summary>
        public static RectTransform MakePanel(Transform parent, string name, float damaskAlpha = 0.07f)
        {
            var img = Img(parent, name, Panel, Color.white, true); img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f;
            var tex = Damask;
            if (tex != null && damaskAlpha > 0f)
            {
                var go = new GameObject("Damask", typeof(RectTransform), typeof(RawImage)); go.transform.SetParent(img.transform, false);
                var raw = go.GetComponent<RawImage>(); raw.texture = tex; raw.color = new Color(1, 1, 1, damaskAlpha); raw.raycastTarget = false;
                var rt = (RectTransform)go.transform; Stretch(rt, 14); go.AddComponent<DamaskTiler>();
            }
            return img.rectTransform;
        }
        /// <summary>다마스크 무늬를 판 크기에 맞춰 반복(128px 마다 한 번).</summary>
        class DamaskTiler : MonoBehaviour
        {
            RawImage raw; Vector2 last;
            void Awake() => raw = GetComponent<RawImage>();
            void LateUpdate() { var s = ((RectTransform)transform).rect.size; if (s == last) return; last = s; raw.uvRect = new Rect(0, 0, s.x / 128f, s.y / 128f); }
        }
    }

    /// <summary>
    /// 쿨타임 표시(사용자 지정 · 스킬 칸 · 아이템 칸 공용): 사용하면 칸이 어두워지고 가운데에 남은 시간(39 · 1:09 · 3분),
    /// 지난 시간만큼 12시부터 <b>시계 방향으로 밝게</b> 다시 채워짐(어두운 막이 반대로 줄어듦) + 경계에 가는 빛 바늘. 끝나면 칸이 한 번 반짝.
    /// </summary>
    public class CooldownView
    {
        readonly Image shade, needle, flash; readonly Text label; float lastLeft; float flashT;
        public CooldownView(RectTransform window, int fontSize)
        {
            shade = Img(window, "CdShade", UITheme.White, new Color(0, 0, 0, .66f), false); Stretch(shade.rectTransform);
            shade.type = Image.Type.Filled; shade.fillMethod = Image.FillMethod.Radial360; shade.fillOrigin = (int)Image.Origin360.Top; shade.fillClockwise = false; shade.fillAmount = 0;
            needle = Img(window, "CdNeedle", UITheme.White, new Color(1f, .93f, .7f, .85f), false);
            UIFactory.Set(needle.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, 0), Vector2.zero, new Vector2(2, 0));
            flash = Img(window, "CdFlash", UITheme.SoftCircle, new Color(1f, .95f, .75f, 0), false); Stretch(flash.rectTransform, -10);
            label = Txt(window, "", fontSize, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); Stretch(label.rectTransform);
            var o = label.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, .95f); o.effectDistance = new Vector2(2, -2);
        }
        /// <summary>left = 남은 초, total = 전체 초, blocked = 쿨타임은 아닌데 지금 못 씀(자원 부족 등 — 전체 어둡게, 숫자 없음).</summary>
        public void Set(float left, float total, bool blocked, float dt)
        {
            float k = total > 0f ? Mathf.Clamp01(left / total) : 0f;
            shade.fillAmount = left > 0f ? k : blocked ? 1f : 0f; shade.color = new Color(0, 0, 0, left > 0f ? .66f : blocked ? .32f : 0f);
            label.text = left > 0f ? NumberFormat.Cooldown(left) : "";
            bool sweep = left > 0f && k < 0.999f; needle.enabled = sweep;
            if (sweep)
            {
                var r = (RectTransform)needle.transform.parent; float h = Mathf.Min(r.rect.width, r.rect.height) * .5f;
                needle.rectTransform.sizeDelta = new Vector2(2, h); needle.rectTransform.localRotation = Quaternion.Euler(0, 0, 360f * k);   // 12시에서 시계 방향으로 (1-k) 만큼 지난 자리
            }
            if (lastLeft > 0f && left <= 0f) flashT = .45f;   // 다 참 → 반짝
            lastLeft = left;
            if (flashT > 0f) flashT -= dt; flash.color = new Color(1f, .95f, .75f, Mathf.Clamp01(flashT / .45f) * .8f);
        }
    }

    /// <summary>
    /// 스킬 아이콘(사용자 지정): 기존 흑백 먹선 일러스트에서 <b>시전 이펙트가 있는 가운데</b>를 정사각형으로 잘라, 속성색으로 물들임
    /// (어두운 바탕 = 속성색의 짙은 톤, 빛 획 = 밝은 톤. 검정 = 묵빛, 하양 = 바닐라). 픽셀을 읽지 않고 RawImage uvRect + 곱하기 색으로.
    /// </summary>
    public static class SkillIcon
    {
        static readonly Dictionary<string, Texture2D> icons = new();
        /// <summary>일러스트 가운데(이펙트 자리) 정사각형 → 96px 두 톤: 밝기를 늘려(어두운 종이 0.1 → 짙은 속성색, 빛 획 → 밝은 속성색 → 흰빛). 읽을 수 없으면 null.</summary>
        static Texture2D Duotone(Sprite sp, Color dark, Color light)
        {
            var src = sp.texture; if (src == null || !src.isReadable) return null;
            var tr = sp.textureRect; int side = (int)Mathf.Min(tr.width, tr.height); int x0 = (int)Mathf.Clamp(tr.x + tr.width * .55f - side * .5f, tr.x, tr.xMax - side), y0 = (int)tr.y;
            const int N = 96; var px = src.GetPixels(x0, y0, side, side); var outp = new Color[N * N];
            float lo = 1f, hi = 0f; for (int k = 0; k < px.Length; k += 7) { float l = px[k].grayscale; lo = Mathf.Min(lo, l); hi = Mathf.Max(hi, l); }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                var c = px[(y * side / N) * side + x * side / N]; float v = Mathf.Clamp01((c.grayscale - lo) / Mathf.Max(.05f, hi - lo)); v = Mathf.Pow(v, .75f);
                var col = v < .7f ? Color.Lerp(dark, light, v / .7f) : Color.Lerp(light, Color.white, (v - .7f) / .3f * .8f);
                float dx = (x - N * .5f) / (N * .5f), dy = (y - N * .5f) / (N * .5f); col *= 1f - .25f * Mathf.Clamp01(dx * dx + dy * dy - .3f);   // 가장자리 살짝 어둡게
                col.a = 1f; outp[y * N + x] = col;
            }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; t.SetPixels(outp); t.Apply(false, true); return t;
        }
        /// <summary>빛 획 색(곱하기): 속성색을 밝게 · 검정 = 은빛 회색 · 하양 = 바닐라.</summary>
        public static Color LightOf(SkillAttribute a) => a == SkillAttribute.Black ? new Color(.78f, .78f, .8f) : a == SkillAttribute.White ? new Color(1f, .96f, .86f) : Color.Lerp(SkillAttributes.ColorOf(a), Color.white, .35f);
        public static void Apply(RawImage art, Image tint, Image glow, SkillDefinition s)
        {
            if (s == null) { art.enabled = false; tint.color = new Color(.08f, .07f, .06f, 1f); glow.enabled = false; return; }
            var sp = SkillIllustration.Get(s); var c = SkillAttributes.ColorOf(s.attribute);
            Color light = LightOf(s.attribute);
            Color dark = s.attribute == SkillAttribute.Black ? new Color(.07f, .07f, .08f) : s.attribute == SkillAttribute.White ? new Color(.45f, .41f, .32f) : Color.Lerp(c, Color.black, .62f);
            tint.color = dark; glow.enabled = true; glow.color = new Color(light.r, light.g, light.b, .35f);
            art.enabled = sp != null; if (sp == null) return;
            var key = s.skillId + "_" + s.attribute;
            if (!icons.TryGetValue(key, out var tex)) { tex = Duotone(sp, dark, light); icons[key] = tex; }
            if (tex != null) { art.texture = tex; art.uvRect = new Rect(0, 0, 1, 1); art.color = Color.white; tint.color = Color.clear; return; }
            // 그림을 읽을 수 없으면(가져온 그림): 잘라서 곱하기 색만
            art.texture = sp.texture; var tr = sp.textureRect; float tw = sp.texture.width, th = sp.texture.height;
            float side = Mathf.Min(tr.width, tr.height), cx = tr.x + tr.width * .55f, x0 = Mathf.Clamp(cx - side * .5f, tr.x, tr.xMax - side);
            art.uvRect = new Rect(x0 / tw, tr.y / th, side / tw, side / th); art.color = light;
        }
    }
}
