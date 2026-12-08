using System.Collections.Generic;
using UnityEngine;

namespace MoominAction.UI
{
    /// <summary>
    /// 스킬 일러스트 v3(흑백 먹선풍): 인물 실루엣 + 마른 붓결 빛 획 + 연기·먹 얼룩 바탕 + 흰 먹 튀김 + 하프톤 + 비네트, 속성색은 아주 조금.
    /// SkillDefinition.illustration 에 그림을 넣으면 그 그림을 쓰고, 비어 있으면 motif 로 코드 생성(스킬 id 로 모양이 고정).
    ///   베기 = 큰 빛의 호 · 찌르기 = 광선과 수렴선 · 내려찍기 = 아래서 터지는 가시 폭발 · 돌진 = 가로 속도선 · 연타 = 엇갈린 궤적
    /// 획마다 영향 범위(bbox)만 계산해서 스킬당 수십 ms 안에 그려지고, 한 번 그리면 캐시.
    /// (같은 알고리즘의 Python 시제품: tools/illustration_preview.py)
    /// </summary>
    public static class SkillIllustration
    {
        const int W = 384, H = 200; const float ASP = (float)W / H;
        static readonly Dictionary<string, Sprite> cache = new();
        static float[] lum, glow, acc, neon; static System.Random rng;
        /// <summary>레이저 블레이더 스킬: 칼날 둘레 네온 번짐(neon) + 동작 획을 시안 광선색으로.</summary>
        static readonly Color NeonCyan = new Color(0.25f, 0.78f, 1f);
        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static int StableHash(string s) { unchecked { int h = (int)2166136261; foreach (char c in s) h = (h ^ c) * 16777619; return h; } }

        public static Sprite Get(SkillDefinition s)
        {
            if (s == null) return null; if (s.illustration != null) return s.illustration;
            string key = s.skillId + "_" + s.motif + "_" + s.attribute + "_" + s.subject; if (cache.TryGetValue(key, out var sp)) return sp;
            rng = new System.Random(StableHash(s.skillId)); lum = new float[W * H]; glow = new float[W * H]; acc = new float[W * H];
            int seed = StableHash(s.skillId) & 0xff;
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++)
            {
                float x = (i + .5f) / W * ASP, y = (j + .5f) / H;   // 어두운 종이 + 먹 얼룩 + 거친 입자
                lum[j * W + i] = 0.13f + 0.08f * y + (float)rng.NextDouble() * 0.05f + (SkillPanelArt.Noise(x * 4 + seed, y * 4) - .5f) * 0.2f + (SkillPanelArt.Noise(x * 13, y * 13 + seed) - .5f) * 0.06f;
            }
            float fx = R(0.45f, 0.7f); float[] pose;
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++)   // 연기 같은 밝은 배경(실루엣이 보이게)
            {
                float x = (i + .5f) / W * ASP, y = (j + .5f) / H, dx = x - fx - .35f, dy = y - .5f;
                lum[j * W + i] += 0.22f * Mathf.Exp(-(dx * dx / .25f + dy * dy / .35f)) * (0.6f + 0.8f * SkillPanelArt.Noise(x * 6, y * 6 + 3));
            }
            WhalePose? wp = null; CubePose? cp = null; EmpPose? ep = null; int genProp = -1;
            if (s.subject == IllustrationSubject.Emperor) { ep = EmperorScene(s.skillId, fx); pose = null; }
            else if (s.subject == IllustrationSubject.General) pose = GeneralScene(s.skillId, fx, out genProp);
            else if (s.subject == IllustrationSubject.Whale) { wp = WhaleScene(s.motif, fx); pose = null; }
            else if (s.subject == IllustrationSubject.Slime || s.subject == IllustrationSubject.Block || s.subject == IllustrationSubject.Seal) { var cc = CubeScene(s.motif, fx, s.subject == IllustrationSubject.Block); cc.seal = s.subject == IllustrationSubject.Seal; cp = cc; pose = null; }
            else switch (s.motif)
            {
                case SkillMotif.Slash:
                    pose = new[] { 15f, 70f, 200f, -60f, -120f, 30f }; Arc(fx + 0.5f, 0.2f, 1.0f, 0.75f, 180f, 75f, 0.05f, 1f, 0.3f, 24);
                    for (int k = 0; k < 8; k++) Arc(fx + 0.5f + R(-.1f, .1f), 0.2f + R(-.1f, .1f), R(.85f, 1.1f), R(.6f, .85f), R(170f, 190f), R(70f, 90f), R(.002f, .01f), R(.5f, .9f), R(0, 1) > .6f ? 1 : 0, 24);
                    break;
                case SkillMotif.Thrust:
                    pose = new[] { 35f, 5f, 190f, -30f, -150f, 2f }; Stroke(fx + .2f, .47f, ASP, .5f, .05f, 1f, .2f, true);
                    for (int k = 0; k < 18; k++) { float y = R(.1f, .9f); Stroke(R(fx + .3f, ASP), y, ASP + .2f, .5f + (y - .5f) * .3f, R(.002f, .008f), R(.4f, .9f), R(0, 1) > .7f ? 1 : 0, true); }
                    break;
                case SkillMotif.Smash:
                    pose = new[] { 5f, 100f, 80f, -70f, -110f, 95f }; { float cx = fx + .35f, cy = .05f; for (int k = 0; k < 26; k++) { float a = R(15f, 165f) * Mathf.Deg2Rad, l = R(.3f, 1f); Stroke(cx, cy, cx + Mathf.Cos(a) * l, cy + Mathf.Sin(a) * l, R(.01f, .04f), R(.6f, 1f), R(0, 1) > .6f ? 1 : 0, true); } }
                    break;
                case SkillMotif.Rush:
                    pose = new[] { 45f, -10f, 160f, -20f, -170f, -5f }; for (int k = 0; k < 36; k++) { float y = R(.05f, .95f), x0 = R(0, ASP); Stroke(x0, y, x0 - R(.3f, .9f), y, R(.002f, .012f), R(.3f, .9f), R(0, 1) > .75f ? 1 : 0, true); }
                    break;
                default:
                    pose = new[] { 20f, 40f, 210f, -55f, -125f, 60f }; for (int k = 0; k < 6; k++) Arc(fx + R(-.2f, .6f), R(.2f, .8f), R(.3f, .6f), R(.3f, .5f), R(0, 360), R(0, 360), R(.006f, .025f), R(.6f, 1f), R(0, 1) > .5f ? 1 : 0, 14);
                    break;
            }
            LaserScene(s.skillId, fx);   // 레이저 블레이더: 스킬마다 다른 빛 무늬(네온은 색 입힐 때)
            // 먹 얼룩(방울 + 주변 작은 튀김)
            for (int k = 0; k < 18; k++)
            {
                float cx = R(0, ASP), cy = R(0, 1), r = R(.006f, .03f);
                for (int m = 0; m < 6; m++) { float ox = m == 0 ? cx : cx + R(-.08f, .08f), oy = m == 0 ? cy : cy + R(-.06f, .06f), rr = m == 0 ? r : r * R(.12f, .35f); Blot(ox, oy, rr, false); }
            }
            // 흰 먹 튀김(연출 쪽에 몰림)
            for (int k = 0; k < 70; k++) Blot(fx + R(-.3f, 1f), R(.05f, .95f), R(.0015f, .006f), true);
            // 빛 번짐 합성 + 대비 + 하프톤
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++)
            {
                int idx = j * W + i; float v = Mathf.Clamp01(lum[idx] + glow[idx] * 0.35f); v = v * v * (3 - 2 * v);
                if (v > .15f && v < .6f) { float gx = i % 6 - 3f, gy = j % 6 - 3f; v += Mathf.Sqrt(gx * gx + gy * gy) < v * 6f * 0.75f ? .15f : -.08f; }
                lum[idx] = v;
            }
            bool laser = s.skillId.StartsWith("LASER"); neon = new float[W * H];
            if (ep.HasValue) EmperorFigure(ep.Value);
            else if (wp.HasValue) WhaleFigure(wp.Value); else if (cp.HasValue) CubeFigure(cp.Value);
            else if (genProp >= 0) Figure(pose, fx, genProp, true);
            else Figure(pose, fx, s.skillId.StartsWith("SHIELD") ? 1 : s.skillId.StartsWith("DUAL") ? 2 : laser ? 3 : 0);
            // 색 입히기
            var c = SkillAttributes.ColorOf(s.attribute); var px = new Color[W * H];
            for (int k = 0; k < px.Length; k++)
            {
                float x = (k % W + .5f) / W, y = (k / W + .5f) / H, vd = Mathf.Sqrt((x - .5f) * 1.6f * (x - .5f) * 1.6f + (y - .5f) * 1.6f * (y - .5f) * 1.6f);
                float v = Mathf.Clamp01(lum[k] * Mathf.Clamp(1 - (vd - .5f) * .9f, .5f, 1f));   // 비네트
                float a = Mathf.Clamp01(acc[k]) * (v > .3f ? 1f : 0f) * .45f, m = Mathf.Max(v, .6f);   // 속성색은 아주 조금
                px[k] = new Color(v * (1 - a * .8f) + c.r * a * m, v * (1 - a * .8f) + c.g * a * m, v * (1 - a * .8f) + c.b * a * m, 1f);
                if (laser)   // 빛나는 레이저: 칼날 둘레 네온 + 동작 획(빛 번짐)이 시안으로, 가운데는 흰 심지
                {
                    float n = Mathf.Clamp01(neon[k] + Mathf.Clamp01(glow[k] - 0.1f) * 0.9f), core = n * n * n * n;
                    var neonCol = Color.Lerp(NeonCyan, Color.white, core); px[k] = Color.Lerp(px[k], neonCol, Mathf.Clamp01(n * 1.1f)); px[k].a = 1f;
                }
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; tex.SetPixels(px); tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(.5f, .5f), 100f); cache[key] = sp; lum = glow = acc = neon = null; return sp;
        }

        // ── 고래고래 실루엣(옆모습, 오른쪽을 봄) — tools/illustration_preview.py 의 whale() 과 같은 도형
        struct WhalePose { public float cx, cy, s, tilt, jaw, curl; public WhalePose(float cx, float cy, float s, float tilt, float jaw, float curl) { this.cx = cx; this.cy = cy; this.s = s; this.tilt = tilt * Mathf.Deg2Rad; this.jaw = jaw; this.curl = curl; } }
        static Vector2 WP(WhalePose w, float lx, float ly) { float c = Mathf.Cos(w.tilt), s = Mathf.Sin(w.tilt); return new Vector2(w.cx + (lx * c - ly * s) * w.s, w.cy + (lx * s + ly * c) * w.s); }
        static float Ell(float x, float y, Vector2 c, float rx, float ry, float rot)
        {
            float ca = Mathf.Cos(rot), sa = Mathf.Sin(rot), dx = x - c.x, dy = y - c.y, u = dx * ca + dy * sa, v = -dx * sa + dy * ca;
            return (Mathf.Sqrt(u * u / (rx * rx) + v * v / (ry * ry)) - 1f) * Mathf.Min(rx, ry);
        }
        static float WhaleSdf(float x, float y, WhalePose w)
        {
            float s = w.s, t = w.tilt;
            float d = Ell(x, y, WP(w, 0, 0), .32f * s, .13f * s, t);                                   // 몸
            d = Mathf.Min(d, Ell(x, y, WP(w, .2f, .03f), .14f * s, .12f * s, t));                     // 볼록한 이마
            d = Mathf.Min(d, Ell(x, y, WP(w, .37f, -.005f), .13f * s, .035f * s, t + w.jaw * .5f));   // 위 주둥이
            d = Mathf.Min(d, Ell(x, y, WP(w, .33f, -.05f), .11f * s, .028f * s, t - w.jaw));          // 아래턱
            d = Mathf.Min(d, Ell(x, y, WP(w, .02f, .14f), .05f * s, .07f * s, t - .5f));              // 등지느러미
            d = Mathf.Min(d, Ell(x, y, WP(w, .14f, -.12f), .08f * s, .028f * s, t - .6f));            // 가슴지느러미
            Vector2 prev = WP(w, -.22f, 0f);
            for (int k = 1; k <= 8; k++)                                                                // 가늘어지는 꼬리
            {
                float u = k / 8f; Vector2 p = WP(w, -.22f - .34f * u, w.curl * .18f * u * u);
                d = Mathf.Min(d, Seg(x, y, prev.x, prev.y, p.x, p.y, out _) - (.1f - .075f * (k - 1) / 8f) * s); prev = p;
            }
            float ft = t + Mathf.Atan2(w.curl * .36f, -.34f);
            for (int sg = -1; sg <= 1; sg += 2) d = Mathf.Min(d, Ell(x, y, new Vector2(prev.x - .03f * s, prev.y + sg * .05f * s), .09f * s, .025f * s, ft + sg * 1.0f));   // 갈라진 꼬리 지느러미
            return d;
        }
        /// <summary>고래 기술별 연출(빛 획)을 그리고 고래 자세를 돌려줌. 사람 기술의 switch 와 같은 역할.</summary>
        static WhalePose WhaleScene(SkillMotif m, float fx)
        {
            WhalePose w;
            switch (m)
            {
                case SkillMotif.Beam:   // 주둥이를 들고 앞으로 굵은 빛줄기 + 결 + 고리
                {
                    w = new WhalePose(fx - .25f, .4f, 1f, 14f, .45f, -.4f); var tip = WP(w, .5f, -.02f);
                    Stroke(tip.x, tip.y, ASP + .1f, tip.y + .1f, .075f, 1f, .3f, false); Stroke(tip.x, tip.y, ASP + .1f, tip.y + .1f, .03f, 1f, 0f, false);
                    for (int k = 0; k < 22; k++) { float o = R(-.12f, .12f); Stroke(tip.x + R(0, .3f), tip.y + o, ASP + .1f, tip.y + .1f + o * 1.6f, R(.002f, .008f), R(.5f, .95f), R(0, 1) > .6f ? 1 : 0, true); }
                    for (int k = 0; k < 5; k++) { float cx = tip.x + .15f + k * (ASP - tip.x) / 5f; Arc(cx, tip.y + .1f * (cx - tip.x) / (ASP - tip.x), .025f, .13f, 0, 360, .006f, .8f, .4f, 16); }
                    break;
                }
                case SkillMotif.Leap:   // 하늘에서 내리꽂힘 + 땅에서 솟는 충격 가시 + 낮게 퍼지는 충격파
                {
                    w = new WhalePose(fx + .3f, .6f, .8f, -28f, .1f, .7f); float cx = fx + .45f, cy = .04f;
                    for (int k = 0; k < 24; k++) { float a = R(10f, 170f) * Mathf.Deg2Rad, l = R(.15f, .55f); Stroke(cx, cy, cx + Mathf.Cos(a) * l * 1.6f, cy + Mathf.Sin(a) * l, R(.008f, .03f), R(.6f, 1f), R(0, 1) > .6f ? 1 : 0, true); }
                    for (int k = 0; k < 3; k++) Arc(cx, cy, .3f + k * .18f, .05f + k * .025f, 0, 180, .01f, .8f, .3f, 20);
                    for (int k = 0; k < 14; k++) { float x0 = fx + R(-.1f, .5f); Stroke(x0, R(.75f, 1f), x0 + .1f, R(.45f, .6f), R(.002f, .006f), R(.4f, .8f), 0, true); }
                    break;
                }
                case SkillMotif.Spout:  // 숨구멍에서 하늘로 치솟는 물기둥 + 흩날리는 물방울
                {
                    w = new WhalePose(fx + .15f, .26f, .95f, 4f, .05f, .2f); var hole = WP(w, .16f, .15f);
                    for (int k = 0; k < 10; k++) { float o = R(-.035f, .035f); Stroke(hole.x + o, hole.y, hole.x + o * 2.5f, 1.05f, R(.01f, .03f), R(.7f, 1f), R(0, 1) > .5f ? 1 : 0, false); }
                    for (int k = 0; k < 40; k++) { float a = R(20f, 160f) * Mathf.Deg2Rad, l = R(.15f, .5f); float px = hole.x + Mathf.Cos(a) * l * 1.3f, py = .9f + Mathf.Sin(a) * l * .2f - l * .4f; Stroke(px, py, px + .01f, py - .02f, R(.004f, .012f), R(.6f, 1f), 0, true); }
                    break;
                }
                case SkillMotif.Rush:   // 들이받음: 뒤로 흐르는 속도선 + 주둥이 끝 충격
                {
                    w = new WhalePose(fx + .32f, .45f, .9f, -6f, .1f, .1f); var tip = WP(w, .5f, -.02f);
                    for (int k = 0; k < 34; k++) { float y = R(.1f, .9f), x0 = R(0, fx); Stroke(x0, y, x0 - R(.3f, .8f), y, R(.002f, .012f), R(.3f, .9f), R(0, 1) > .75f ? 1 : 0, true); }
                    for (int k = 0; k < 16; k++) { float a = R(-80f, 80f) * Mathf.Deg2Rad; Stroke(tip.x, tip.y, tip.x + Mathf.Cos(a) * R(.1f, .3f), tip.y + Mathf.Sin(a) * R(.1f, .3f), R(.006f, .02f), R(.7f, 1f), R(0, 1) > .6f ? 1 : 0, true); }
                    break;
                }
                case SkillMotif.Barrage: // 회전 탄막: 고래 둘레로 소용돌이치며 퍼지는 빛 구슬 + 도는 궤적
                {
                    w = new WhalePose(fx + .2f, .45f, .85f, 0f, .25f, .2f); float cx = fx + .2f, cy = .45f;
                    for (int k = 0; k < 26; k++) { float t = k / 26f, a = t * 4.2f * Mathf.PI, r = .25f + t * .55f; Arc(cx + Mathf.Cos(a) * r * 1.2f, cy + Mathf.Sin(a) * r * .8f, .028f, .028f, 0, 360, .009f, R(.75f, 1f), 1, 10); }
                    for (int k = 0; k < 4; k++) Arc(cx, cy, .3f + k * .17f, .2f + k * .12f, R(0f, 90f), R(250f, 360f), .004f, .6f, .3f, 22);
                    break;
                }
                case SkillMotif.Bomb:    // 딸기 폭탄: 숨구멍에서 던진 딸기가 포물선으로 떨어져 퍽 터짐
                {
                    w = new WhalePose(fx + .35f, .3f, .9f, 8f, .2f, .3f); var hole = WP(w, .16f, .15f);
                    for (int k = 0; k < 4; k++)
                    {
                        float tx = hole.x - .2f - k * .28f, ty = R(.05f, .2f), px = hole.x, py = hole.y;
                        for (int j = 1; j <= 10; j++) { float u = j / 10f, nx = Mathf.Lerp(hole.x, tx, u), ny = Mathf.Lerp(hole.y, ty, u) + Mathf.Sin(u * Mathf.PI) * .35f; Stroke(px, py, nx, ny, .003f, .5f, 0, true); px = nx; py = ny; }
                        Arc(tx, ty + .05f, .05f, .06f, 0, 360, .016f, 1f, 1, 14); Stroke(tx - .03f, ty + .11f, tx + .03f, ty + .11f, .012f, .9f, 0, false);
                        for (int j = 0; j < 8; j++) { float a = R(0f, 6.28f); Stroke(tx, ty, tx + Mathf.Cos(a) * .12f, ty + Mathf.Sin(a) * .08f, R(.004f, .01f), R(.6f, 1f), 1, true); }
                    }
                    break;
                }
                case SkillMotif.Bubbles: // 버블 감옥: 입에서 나온 커다란 물방울들(반짝임)
                {
                    w = new WhalePose(fx - .1f, .4f, .9f, 4f, .45f, -.2f); var tip = WP(w, .5f, -.02f);
                    for (int k = 0; k < 6; k++)
                    {
                        float r = R(.06f, .16f), bx = tip.x + .15f + k * .16f + R(-.03f, .03f), by = tip.y + R(-.15f, .2f);
                        Arc(bx, by, r, r, 0, 360, .006f, 1f, .4f, 20); Arc(bx - r * .35f, by + r * .35f, r * .3f, r * .3f, 100, 170, .006f, 1f, 1, 8);
                    }
                    break;
                }
                case SkillMotif.Flurry: // 지느러미 주변에 엇갈린 궤적
                {
                    w = new WhalePose(fx + .3f, .5f, .9f, 6f, .05f, -.3f); var fp = WP(w, .14f, -.12f);
                    for (int k = 0; k < 7; k++) Arc(fp.x + R(-.05f, .25f), fp.y + R(-.1f, .05f), R(.12f, .3f), R(.1f, .22f), R(0, 360), R(0, 360), R(.006f, .022f), R(.6f, 1f), R(0, 1) > .5f ? 1 : 0, 14);
                    break;
                }
                default:                // 꼬리 휘두르기: 꼬리를 휘감는 큰 호
                {
                    w = new WhalePose(fx + .25f, .42f, .9f, 0f, .05f, .9f);
                    Arc(fx + .05f, .35f, .62f, .42f, 200f, 40f, .045f, 1f, .3f, 26);
                    for (int k = 0; k < 7; k++) Arc(fx + .05f + R(-.05f, .05f), .35f + R(-.05f, .05f), R(.5f, .7f), R(.32f, .48f), R(190f, 215f), R(30f, 60f), R(.002f, .009f), R(.5f, .9f), R(0, 1) > .6f ? 1 : 0, 26);
                    break;
                }
            }
            return w;
        }
        /// <summary>고래 실루엣(검정) + 빛 쪽 가장자리 하이라이트 + 눈의 흰 점 + 숨구멍 물방울.</summary>
        static void WhaleFigure(WhalePose w)
        {
            var eye = WP(w, .27f, .02f); var hole = WP(w, .16f, .15f);
            ForBox(0f, 0f, ASP, 1f, (idx, x, y) =>
            {
                float d = WhaleSdf(x, y, w); float rim = Mathf.Clamp01(1 - Mathf.Abs(d) * H * 0.35f) * Mathf.Clamp01(glow[idx]);
                if (d < 0) lum[idx] = 0.02f + 0.15f * rim; lum[idx] = Mathf.Max(lum[idx], rim * 0.8f);
                if ((x - eye.x) * (x - eye.x) + (y - eye.y) * (y - eye.y) < .012f * w.s * .012f * w.s) lum[idx] = 0.95f;
                for (int k = 0; k < 3; k++)
                {
                    float dx = k == 0 ? 0f : k == 1 ? .03f : -.03f, dy = k == 0 ? .05f : k == 1 ? .075f : .07f, rr = (k == 0 ? .018f : .012f) * w.s;
                    float px = hole.x + dx * w.s, py = hole.y + dy * w.s; if ((x - px) * (x - px) + (y - py) * (y - py) < rr * rr) lum[idx] = 0.9f;
                }
            });
        }

        // ── 일반 몬스터 실루엣(핑크큐브말랑이 · 그린볼런) — tools/illustration_preview.py 의 cube()/gear() 와 같은 도형
        struct CubePose
        {
            public float cx, cy, s, sx, sy, tilt; public bool block, seal; public bool gear; public float gx, gy, gr;
            public CubePose(float cx, float cy, float s, float sx, float sy, float tiltDeg, bool block) { this.cx = cx; this.cy = cy; this.s = s; this.sx = sx; this.sy = sy; tilt = tiltDeg * Mathf.Deg2Rad; this.block = block; seal = false; gear = false; gx = gy = gr = 0; }
        }
        static Vector2 CP(CubePose c, float lx, float ly) { float ct = Mathf.Cos(c.tilt), st = Mathf.Sin(c.tilt); return new Vector2(c.cx + (lx * c.sx * ct - ly * c.sy * st) * c.s, c.cy + (lx * c.sx * st + ly * c.sy * ct) * c.s); }
        static float SMin(float a, float b, float k) { float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) * k); return b * (1 - h) + a * h - h * (1 - h) / k; }
        static float BoxD(float u, float v, float hx, float hy) { float qx = Mathf.Abs(u) - hx, qy = Mathf.Abs(v) - hy; return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0); }
        static float CubeSdf(float x, float y, CubePose c)
        {
            float ct = Mathf.Cos(c.tilt), st = Mathf.Sin(c.tilt), dx = x - c.cx, dy = y - c.cy;
            float u = (dx * ct + dy * st) / (c.s * c.sx), v = (-dx * st + dy * ct) / (c.s * c.sy), k = c.s * Mathf.Min(c.sx, c.sy);
            if (c.seal)
            {   // 하프물범 옆모습: 통통한 타원 몸 + 앞·뒤 지느러미(오른쪽을 봄)
                float d0 = (Mathf.Sqrt(u * u / (.3f * .3f) + (v + .02f) * (v + .02f) / (.19f * .19f)) - 1f) * .19f;
                d0 = Mathf.Min(d0, (Mathf.Sqrt((u - .08f) * (u - .08f) / (.09f * .09f) + (v + .2f) * (v + .2f) / (.035f * .035f)) - 1f) * .035f);
                d0 = Mathf.Min(d0, (Mathf.Sqrt((u + .32f) * (u + .32f) / (.08f * .08f) + (v + .08f) * (v + .08f) / (.03f * .03f)) - 1f) * .03f);
                return d0 * k;
            }
            if (!c.block)
            {   // 혹 3×3 이 부드럽게 뭉친 네모
                float d = float.MaxValue;
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { float e = new Vector2(u - i * .13f, v - j * .13f).magnitude - .085f; d = d == float.MaxValue ? e : SMin(d, e, 40f); }
                return d * k;
            }
            float b = BoxD(u, v, .2f, .2f);
            for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j += 2) b = Mathf.Max(b, -BoxD(u - i * .2f, v - j * .2f, .055f, .055f));   // 계단 모서리
            b = Mathf.Max(b, -BoxD(u, v, .07f, .07f)) * k;                                                                                         // 가운데 구멍
            if (!c.gear) { var g = CP(c, .24f, 0f); b = Mathf.Min(b, GearSdf(x, y, g.x, g.y, .085f * c.s)); }                                     // 옆에 붙은 톱니
            return b;
        }
        static float GearSdf(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx, dy = y - cy, rr = Mathf.Sqrt(dx * dx + dy * dy), th = Mathf.Atan2(dy, dx);
            float R = Mathf.Cos(8 * th) > 0.3f ? r : r * .74f; return Mathf.Max(rr - R, -(rr - r * .3f));
        }
        /// <summary>일반 몬스터 기술별 연출(획) + 자세. Rush 말랑 박치기 · Thrust 쭈욱 늘이기 · Flurry 통통 연속 · Smash 블럭 박치기 · Throw 톱니 던지기.</summary>
        static CubePose CubeScene(SkillMotif m, float fx, bool block)
        {
            CubePose c;
            switch (m)
            {
                case SkillMotif.Thrust:
                {
                    c = new CubePose(fx + .28f, .36f, 1f, 2.1f, .68f, 0f, block); float tx = fx + .28f + .21f * 2.1f, ty = .36f;
                    for (int k = 0; k < 18; k++) { float y = R(.15f, .75f); Stroke(R(tx - .1f, ASP), y, ASP + .2f, .36f + (y - .36f) * .3f, R(.002f, .008f), R(.4f, .9f), R(0, 1) > .7f ? 1 : 0, true); }
                    for (int k = 0; k < 12; k++) { float a = R(-70f, 70f) * Mathf.Deg2Rad; Stroke(tx, ty, tx + Mathf.Cos(a) * R(.08f, .22f), ty + Mathf.Sin(a) * R(.08f, .22f), R(.005f, .015f), R(.7f, 1f), R(0, 1) > .6f ? 1 : 0, true); }
                    break;
                }
                case SkillMotif.Flurry:
                    c = new CubePose(fx + .38f, .5f, .85f, .88f, 1.18f, -6f, block);
                    for (int k = 0; k < 3; k++) Arc(fx - .45f + k * .3f, .22f, .15f, .2f + k * .03f, 180f, 0f, .012f, .9f, .4f, 16);
                    for (int k = 0; k < 3; k++) Arc(fx - .3f + k * .3f, .12f, .07f, .02f, 0f, 360f, .006f, .6f, .2f, 12);
                    break;
                case SkillMotif.Smash:
                {
                    c = new CubePose(fx + .25f, .4f, 1f, 1f, 1f, -22f, block); float ix = fx + .55f, iy = .2f;
                    for (int k = 0; k < 22; k++) { float a = R(-60f, 120f) * Mathf.Deg2Rad, l = R(.15f, .5f); Stroke(ix, iy, ix + Mathf.Cos(a) * l, iy + Mathf.Sin(a) * l, R(.008f, .03f), R(.6f, 1f), R(0, 1) > .6f ? 1 : 0, true); }
                    break;
                }
                case SkillMotif.Throw:
                    c = new CubePose(fx - .1f, .38f, .9f, 1f, 1f, 8f, block) { gear = true, gx = fx + .62f, gy = .55f, gr = .09f };
                    for (int k = 0; k < 16; k++) { float y = R(.42f, .68f), x0 = R(fx + .05f, fx + .5f); Stroke(x0, y, x0 - R(.15f, .45f), y - .04f, R(.002f, .01f), R(.4f, .9f), R(0, 1) > .6f ? 1 : 0, true); }
                    for (int k = 0; k < 3; k++) { float a0 = R(0f, 90f) + 120f * k; Arc(c.gx, c.gy, .13f + k * .03f, .13f + k * .03f, a0, a0 + 70f, .006f, .9f, .5f, 10); }
                    break;
                default:   // Rush: 옆으로 눌리며 들이받음 + 속도선
                    c = new CubePose(fx + .3f, .4f, 1f, 1.25f, .84f, -8f, block);
                    for (int k = 0; k < 34; k++) { float y = R(.1f, .9f), x0 = R(0, fx); Stroke(x0, y, x0 - R(.3f, .8f), y, R(.002f, .012f), R(.3f, .9f), R(0, 1) > .75f ? 1 : 0, true); }
                    break;
            }
            return c;
        }
        /// <summary>실루엣(검정) + 가장자리 빛. 핑크큐브 = 흰 눈알·검은 눈동자·흰 미소, 던진 톱니 = 밝게(구멍은 어둡게).</summary>
        static void CubeFigure(CubePose c)
        {
            ForBox(0f, 0f, ASP, 1f, (idx, x, y) =>
            {
                float d = CubeSdf(x, y, c); float rim = Mathf.Clamp01(1 - Mathf.Abs(d) * H * 0.35f) * Mathf.Clamp01(glow[idx]);
                if (d < 0) lum[idx] = 0.02f + 0.15f * rim; lum[idx] = Mathf.Max(lum[idx], rim * 0.8f);
                if (c.seal)
                {   // 검은 자수 눈 대신 흰 점 눈(실루엣 위) · 회색 퐁퐁 코
                    var e = CP(c, .2f, .03f); if ((x - e.x) * (x - e.x) + (y - e.y) * (y - e.y) < (.022f * c.s) * (.022f * c.s)) lum[idx] = 0.92f;
                    var n = CP(c, .29f, -.04f); if ((x - n.x) * (x - n.x) + (y - n.y) * (y - n.y) < (.03f * c.s) * (.03f * c.s)) lum[idx] = 0.6f;
                }
                else if (!c.block)
                {
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        var e = CP(c, sg * .052f, .06f); float ex = x - e.x, ey = y - e.y;
                        if (ex * ex + ey * ey < (.036f * c.s) * (.036f * c.s)) lum[idx] = 0.92f;
                        if ((ex - .004f) * (ex - .004f) + ey * ey < (.015f * c.s) * (.015f * c.s)) lum[idx] = 0.03f;
                    }
                    for (int k = 0; k < 14; k++)
                    {
                        float t0 = -1 + 2f * k / 14, t1 = -1 + 2f * (k + 1) / 14; var a = CP(c, .11f * t0, -.045f + .035f * t0 * t0); var b = CP(c, .11f * t1, -.045f + .035f * t1 * t1);
                        if (Seg(x, y, a.x, a.y, b.x, b.y, out _) < .012f * c.s) lum[idx] = 0.85f;
                    }
                }
                if (c.gear && c.seal)
                {   // 날아가는 물방울(밝은 원 + 어두운 반짝임 자리)
                    float dd = (x - c.gx) * (x - c.gx) + (y - c.gy) * (y - c.gy); if (dd < c.gr * c.gr) lum[idx] = dd < (c.gr * .55f) * (c.gr * .55f) ? 0.75f : 0.92f;
                }
                else if (c.gear)
                {
                    if (GearSdf(x, y, c.gx, c.gy, c.gr) < 0) lum[idx] = 0.9f;
                    if ((x - c.gx) * (x - c.gx) + (y - c.gy) * (y - c.gy) < (c.gr * .3f) * (c.gr * .3f)) lum[idx] = 0.05f;
                }
            });
        }

        static void Blot(float cx, float cy, float r, bool white) => ForBox(cx - r, cy - r, cx + r, cy + r, (idx, x, y) =>
        {
            if ((x - cx) * (x - cx) + (y - cy) * (y - cy) >= r * r) return;
            if (white) glow[idx] = 2.5f; else lum[idx] = Mathf.Min(lum[idx], 0.03f);
        });

        delegate void PixelFn(int idx, float x, float y);
        static void ForBox(float x0, float y0, float x1, float y1, PixelFn f)
        {
            int i0 = Mathf.Max(0, (int)(x0 / ASP * W)), i1 = Mathf.Min(W - 1, (int)(x1 / ASP * W) + 1), j0 = Mathf.Max(0, (int)(y0 * H)), j1 = Mathf.Min(H - 1, (int)(y1 * H) + 1);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) f(j * W + i, (i + .5f) / W * ASP, (j + .5f) / H);
        }

        static float Seg(float x, float y, float ax, float ay, float bx, float by, out float h)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay; h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(1e-9f, bax * bax + bay * bay));
            float dx = pax - bax * h, dy = pay - bay * h; return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>붓 획: 밝은 심 + 주변 빛 번짐 + (선택) 속성색.</summary>
        static void Stroke(float ax, float ay, float bx, float by, float w, float l, float ac, bool taper)
        {
            const float pad = 0.12f;
            ForBox(Mathf.Min(ax, bx) - w - pad, Mathf.Min(ay, by) - w - pad, Mathf.Max(ax, bx) + w + pad, Mathf.Max(ay, by) + w + pad, (idx, x, y) =>
            {
                float dd = Seg(x, y, ax, ay, bx, by, out float h); float t = taper ? Mathf.Sin(Mathf.PI * Mathf.Clamp(h, .02f, .98f)) : 1f; float d = dd - w * t;
                float L = Mathf.Max(1e-9f, Mathf.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay))), across = ((x - ax) * -(by - ay) + (y - ay) * (bx - ax)) / L;
                float core = Mathf.Clamp01(0.5f - d * H * 0.8f) * Mathf.Clamp01(0.45f + 0.75f * SkillPanelArt.Noise(h * L * 8, across * 260 + 17));   // 마른 붓결
                lum[idx] = Mathf.Max(lum[idx], core * l); glow[idx] += Mathf.Exp(-Mathf.Max(d, 0) * 40f) * w * 6f * l; acc[idx] = Mathf.Max(acc[idx], core * ac);
            });
        }

        static void Arc(float cx, float cy, float rx, float ry, float a0, float a1, float w, float l, float ac, int n)
        {
            for (int k = 0; k < n; k++)
            {
                float t0 = (float)k / n, t1 = (k + 1f) / n, A0 = Mathf.Lerp(a0, a1, t0) * Mathf.Deg2Rad, A1 = Mathf.Lerp(a0, a1, t1) * Mathf.Deg2Rad;
                Stroke(cx + Mathf.Cos(A0) * rx, cy + Mathf.Sin(A0) * ry, cx + Mathf.Cos(A1) * rx, cy + Mathf.Sin(A1) * ry, w * Mathf.Max(.12f, Mathf.Sin(Mathf.PI * (k + .5f) / n)), l, ac, false);
            }
        }

        /// <summary>고정 난수(스킬 id 마다 같은 그림 — tools/illustration_preview.py 의 hr 과 같음).</summary>
        static float Hr(int i) { float v = Mathf.Sin(i * 12.9898f) * 43758.5453f; return v - Mathf.Floor(v); }
        /// <summary>
        /// 고순신(고래 머리 수군 장수) 기술 장면 — 스킬 id 마다 연출 획을 그리고 자세 · 소품(4 장검 · 5 각궁)을 돌려줌. Python 쌍둥이: illustration_preview.gen_scene.
        /// </summary>
        static float[] GeneralScene(string id, float fx, out int prop)
        {
            prop = 4;
            switch (id)
            {
                case "GOSUN_CRANE":   // 학익 베기: 학 날개처럼 펼쳐지는 세 겹 호 + 깃털 같은 짧은 획
                    for (int k = 0; k < 3; k++) Arc(fx + .35f + k * .08f, .45f - k * .04f, .85f - k * .12f, .5f - k * .07f, 205f - k * 12f, 55f + k * 10f, .035f - k * .008f, 1f, k == 0 ? .3f : 0f, 26);
                    for (int k = 0; k < 18; k++) { float a = (60f + 140f * k / 17f) * Mathf.Deg2Rad, r = .82f; float x0 = fx + .35f + Mathf.Cos(a) * r, y0 = .45f + Mathf.Sin(a) * .5f; Stroke(x0, y0, x0 + Mathf.Cos(a) * .09f, y0 + Mathf.Sin(a) * .07f - .02f, .006f, .8f, Hr(k) > .6f ? 1f : 0f, true); }
                    return new[] { 10f, 60f, 200f, -60f, -120f, 40f };
                case "GOSUN_SWEEP":   // 일휘소탕: 몸을 둘러 한 바퀴 도는 큰 가로 고리 + 흙먼지
                    Arc(fx, .42f, .95f, .2f, 0f, 360f, .03f, 1f, .3f, 40); Arc(fx, .4f, .78f, .15f, 20f, 340f, .012f, .85f, 0f, 36);
                    for (int k = 0; k < 24; k++) { float a = k * 15f * Mathf.Deg2Rad; float x0 = fx + Mathf.Cos(a) * .95f, y0 = .42f + Mathf.Sin(a) * .2f; Stroke(x0, y0, x0 - Mathf.Sin(a) * .12f, y0 + Mathf.Cos(a) * .03f, .005f, .75f, 0f, true); }
                    for (int k = 0; k < 16; k++) { float x0 = fx - .8f + 1.6f * Hr(k + 40); Stroke(x0, .04f, x0 + .05f, .04f + .08f * Hr(k + 70), .008f, .6f, 0f, true); }
                    return new[] { 0f, 0f, 180f, -70f, -110f, 0f };
                case "GOSUN_CLEAVE":  // 삼척서천: 하늘에서 땅까지 내리그은 굵은 빛줄기 + 땅이 갈라지는 가시
                    Stroke(fx + .42f, 1.05f, fx + .42f, .03f, .045f, 1f, .3f, false); Stroke(fx + .42f, 1.05f, fx + .42f, .03f, .015f, 1f, 0f, false);
                    for (int k = 0; k < 24; k++) { float a = (15f + 150f * Hr(k + 3)) * Mathf.Deg2Rad, l = .2f + .5f * Hr(k + 9); Stroke(fx + .42f, .04f, fx + .42f + Mathf.Cos(a) * l * 1.4f, .04f + Mathf.Sin(a) * l * .6f, .008f + .02f * Hr(k + 5), .9f, Hr(k) > .6f ? 1f : 0f, true); }
                    for (int k = 0; k < 3; k++) Arc(fx + .42f, .04f, .3f + k * .2f, .04f + k * .02f, 0f, 180f, .009f, .75f, .3f, 22);
                    return new[] { 12f, -40f, -60f, -65f, -115f, -75f };
                case "GOSUN_RUSH":    // 돌격 앞으로: 뒤로 흐르는 속도선 + 앞으로 찌르는 빛
                    for (int k = 0; k < 34; k++) { float y = .06f + .88f * Hr(k + 11), x0 = fx * Hr(k + 50); Stroke(x0, y, x0 - .3f - .5f * Hr(k + 90), y, .002f + .01f * Hr(k + 30), .3f + .6f * Hr(k + 60), Hr(k) > .75f ? 1f : 0f, true); }
                    Stroke(fx + .3f, .5f, ASP + .1f, .53f, .03f, 1f, .2f, true);
                    return new[] { 45f, -5f, 160f, -20f, -170f, 2f };
                case "GOSUN_ARROW":   // 편전 세 발: 활에서 앞으로 뻗는 세 갈래 화살 줄기
                    prop = 5;
                    for (int k = -1; k <= 1; k++)
                    {
                        float y0 = .6f, y1 = .6f + k * .2f; Stroke(fx + .28f, y0, ASP + .05f, y1, .012f, 1f, k == 0 ? .4f : 0f, false);
                        float hx = fx + .28f + (ASP - fx - .23f) * .7f, hy = y0 + (y1 - y0) * .7f; Stroke(hx - .05f, hy + .03f, hx + .02f, hy + (y1 - y0) * .03f, .007f, 1f, 0f, false); Stroke(hx - .05f, hy - .03f, hx + .02f, hy + (y1 - y0) * .03f, .007f, 1f, 0f, false);
                        for (int j = 0; j < 6; j++) { float t = .1f + .12f * j; Stroke(fx + .28f + (ASP - fx - .23f) * t, y0 + (y1 - y0) * t + .02f * (Hr(j + k * 7 + 20) - .5f), fx + .2f + (ASP - fx - .23f) * t, y0 + (y1 - y0) * t, .003f, .6f, 0f, true); }
                    }
                    return new[] { 5f, 0f, 180f, -60f, -120f, 0f };
                case "GOSUN_RAIN":    // 화살비: 하늘로 솟은 화살 궤적 + 오른쪽에 비처럼 쏟아지는 화살 + 땅의 예고 원
                    prop = 5;
                    for (int k = 0; k < 4; k++) { float px = fx + .22f, py = .7f; for (int j = 1; j <= 12; j++) { float u = j / 12f, nx = fx + .22f + (.9f + .1f * k) * u, ny = .7f + Mathf.Sin(u * Mathf.PI) * .28f - .15f * u; Stroke(px, py, nx, ny, .004f, .7f, 0f, false); px = nx; py = ny; } }
                    for (int k = 0; k < 30; k++) { float x0 = fx + .6f + .9f * Hr(k + 100), y0 = .25f + .7f * Hr(k + 140); Stroke(x0, y0, x0 + .05f, y0 - .16f, .006f, .9f, Hr(k) > .7f ? 1f : 0f, true); }
                    Arc(fx + 1.05f, .07f, .42f, .05f, 0f, 360f, .01f, .8f, .4f, 30);
                    return new[] { -5f, 55f, 215f, -60f, -120f, 55f };
                case "GOSUN_WING":    // 학익진: 몸 둘레 사방으로 뻗는 화살 고리 + 양 날개 호
                    prop = 5;
                    for (int k = 0; k < 16; k++) { float a = k * 22.5f * Mathf.Deg2Rad; float x0 = fx + .1f + Mathf.Cos(a) * .3f, y0 = .5f + Mathf.Sin(a) * .22f; Stroke(x0, y0, fx + .1f + Mathf.Cos(a) * .62f, .5f + Mathf.Sin(a) * .45f, .007f, 1f, k % 4 == 0 ? .5f : 0f, false); }
                    Arc(fx + .1f, .5f, .8f, .55f, 100f, 15f, .02f, .8f, .3f, 22); Arc(fx + .1f, .5f, .8f, .55f, 165f, 260f, .02f, .8f, .3f, 22);
                    return new[] { 0f, 40f, 220f, -60f, -120f, 40f };
                case "GOSUN_WHIRL":   // 울돌목 소용돌이: 발밑의 소용돌이 + 둘레에 솟는 물기둥
                    for (int k = 0; k < 6; k++) Arc(fx + .1f, .12f, .25f + k * .14f, .04f + k * .025f, k * 40f, k * 40f + 300f, .012f, .85f, .4f, 26);
                    for (int k = 0; k < 5; k++) { float x0 = fx - .55f + k * .3f + (k >= 2 ? .3f : 0f); for (int j = 0; j < 4; j++) Stroke(x0 + .02f * (j - 1.5f), .1f, x0 + .03f * (j - 1.5f), .55f + .3f * Hr(k * 4 + j), .01f + .01f * Hr(k + j + 200), .85f, j == 1 ? 1f : 0f, false); }
                    return new[] { 0f, 30f, 150f, -70f, -110f, 20f };
                case "GOSUN_COUNTER": // 거북선 반격: 앞을 막은 거북 등딱지(육각 무늬 호) + 그 틈으로 뻗는 찌르기
                    for (int k = 0; k < 3; k++) Arc(fx + .2f, .5f, .32f + k * .05f, .38f + k * .05f, -70f, 70f, .014f - k * .003f, .9f, k == 0 ? .4f : 0f, 20);
                    for (int k = 0; k < 6; k++) { float a = (-55f + 22f * k) * Mathf.Deg2Rad; float x0 = fx + .2f + Mathf.Cos(a) * .32f, y0 = .5f + Mathf.Sin(a) * .38f; Stroke(x0, y0, x0 + .06f, y0 + .02f, .006f, .8f, 0f, true); }
                    Stroke(fx + .3f, .52f, ASP + .1f, .55f, .028f, 1f, .2f, true);
                    for (int k = 0; k < 14; k++) { float a = (-60f + 120f * Hr(k + 500)) * Mathf.Deg2Rad; Stroke(fx + .55f, .53f, fx + .55f + Mathf.Cos(a) * (.1f + .2f * Hr(k + 520)), .53f + Mathf.Sin(a) * (.1f + .2f * Hr(k + 540)), .006f, .85f, Hr(k) > .6f ? 1f : 0f, true); }
                    return new[] { 30f, 5f, 190f, -30f, -150f, 2f };
                default:              // GOSUN_RESOLVE 필사즉생: 하늘에서 몸을 던져 내려찍음 + 큰 폭발 + 겹 충격파
                    for (int k = 0; k < 14; k++) { float x0 = fx - .2f + .7f * Hr(k + 300); Stroke(x0, 1.05f, x0 + .12f, .62f + .1f * Hr(k + 330), .003f + .005f * Hr(k + 360), .7f, 0f, true); }
                    for (int k = 0; k < 28; k++) { float a = (10f + 160f * Hr(k + 400)) * Mathf.Deg2Rad, l = .25f + .6f * Hr(k + 430); Stroke(fx + .45f, .04f, fx + .45f + Mathf.Cos(a) * l * 1.5f, .04f + Mathf.Sin(a) * l * .8f, .01f + .025f * Hr(k + 460), 1f, Hr(k) > .55f ? 1f : 0f, true); }
                    for (int k = 0; k < 4; k++) Arc(fx + .45f, .04f, .35f + k * .2f, .05f + k * .025f, 0f, 180f, .01f, .8f, .4f, 24);
                    return new[] { 40f, 100f, 70f, -30f, -150f, -60f };
            }
        }

        // ── 황제오리(천상국 뇌황) — 둥근 오리 실루엣 + 황제관 + 끌리는 망토 + 뇌정 삼지창. Python 쌍둥이: illustration_preview.emp_scene / emperor
        struct EmpPose
        {
            public float ox, lean, fa, wa, s, oy; public bool radiant;   // s = 크기(1 = 보통), oy = 위로 올림, radiant = 빛나는 모습(밝은 몸 + 검은 윤곽 — 끼룩 천벌 강림)
            public EmpPose(float ox, float lean, float fa, float wa, float s = 1f, float oy = 0f, bool radiant = false) { this.ox = ox; this.lean = lean; this.fa = fa; this.wa = wa; this.s = s; this.oy = oy; this.radiant = radiant; }
        }
        /// <summary>번개 줄기: a → b 를 n 마디로 나누고 마디마다 옆으로 꺾음(Hr 로 고정 — 난수 없음). 굵은 빛 + 가는 흰 심.</summary>
        static void Zig(float x0, float y0, float x1, float y1, int n, float amp, float w, float l, float ac, int seed)
        {
            float dx = x1 - x0, dy = y1 - y0, L = Mathf.Max(1e-5f, Mathf.Sqrt(dx * dx + dy * dy)), nx = -dy / L, ny = dx / L; float px = x0, py = y0;
            for (int k = 1; k <= n; k++)
            {
                float t = (float)k / n, o = k == n ? 0f : (Hr(seed + k * 7) - .5f) * 2f * amp; float qx = x0 + dx * t + nx * o, qy = y0 + dy * t + ny * o;
                Stroke(px, py, qx, qy, w, l, ac, false); Stroke(px, py, qx, qy, w * .35f, 1f, 0f, false); px = qx; py = qy;
            }
        }
        static EmpPose EmperorScene(string id, float fx)
        {
            switch (id)
            {
                case "EMP_THRUST":   // 뇌정 찌르기: 삼지창 끝에서 앞으로 뻗는 번개 + 갈라지는 가지
                    Zig(fx + .45f, .52f, ASP + .05f, .55f, 9, .05f, .028f, 1f, .4f, 11);
                    for (int k = 0; k < 4; k++) Zig(fx + .7f + k * .22f, .54f, fx + .8f + k * .24f, .54f + (k % 2 == 0 ? .22f : -.2f), 4, .03f, .008f, .85f, 0f, 30 + k * 9);
                    for (int k = 0; k < 16; k++) { float y = .2f + .6f * Hr(k + 70), x0 = fx * Hr(k + 90); Stroke(x0, y, x0 - .2f - .3f * Hr(k + 110), y, .003f, .45f, 0f, true); }
                    return new EmpPose(fx, 14f, -2f, 2f);
                case "EMP_SWEEP":    // 천둥 후려치기: 크게 도는 가로 호 + 호를 따라 튀는 번개
                    Arc(fx + .1f, .45f, .95f, .32f, 160f, -30f, .035f, 1f, .3f, 30); Arc(fx + .1f, .43f, .8f, .25f, 150f, -20f, .012f, .85f, 0f, 26);
                    for (int k = 0; k < 7; k++) { float a = (150f - 170f * k / 6f) * Mathf.Deg2Rad; float x0 = fx + .1f + Mathf.Cos(a) * .95f, y0 = .45f + Mathf.Sin(a) * .32f; Zig(x0, y0, x0 + .06f, y0 + .16f * (Hr(k + 3) - .3f), 3, .025f, .006f, .9f, 0f, 50 + k * 5); }
                    return new EmpPose(fx, -4f, 25f, -15f);
                case "EMP_HAMMER":   // 벼락 내려찍기: 앞 땅에 꽂힌 창 + 땅에서 솟는 번개 가시 + 충격 고리
                    { float cx = fx + .5f; for (int k = 0; k < 12; k++) { float a = (20f + 140f * Hr(k + 200)) * Mathf.Deg2Rad, l = .25f + .4f * Hr(k + 220); Zig(cx, .05f, cx + Mathf.Cos(a) * l * 1.4f, .05f + Mathf.Sin(a) * l, 4, .03f, .007f + .01f * Hr(k + 240), .95f, Hr(k) > .6f ? 1f : 0f, 260 + k * 11); }
                      for (int k = 0; k < 3; k++) Arc(cx, .05f, .3f + k * .2f, .05f + k * .025f, 0f, 180f, .01f, .8f, .35f, 22); }
                    return new EmpPose(fx, 12f, -35f, -60f);
                case "EMP_BOLT":     // 번개 깃 화살: 창끝에서 부채꼴로 날아가는 번개 세 줄기
                    for (int k = -1; k <= 1; k++) Zig(fx + .42f, .66f, ASP + .05f, .66f + k * .24f, 8, .04f, .016f, 1f, k == 0 ? .4f : 0f, 300 + k * 17);
                    for (int k = 0; k < 10; k++) { float a = (-40f + 80f * Hr(k + 320)) * Mathf.Deg2Rad; Stroke(fx + .42f, .66f, fx + .42f + Mathf.Cos(a) * .12f, .66f + Mathf.Sin(a) * .1f, .005f, .9f, 0f, true); }
                    return new EmpPose(fx, 4f, 18f, 32f);
                case "EMP_STORM":    // 번개 회오리: 몸을 감는 겹 고리 + 고리 위의 번개 + 바닥 소용돌이
                    for (int k = 0; k < 4; k++) Arc(fx, .4f + k * .06f, .45f + k * .14f, .12f + k * .04f, k * 50f, k * 50f + 320f, .014f, .9f, k == 0 ? .4f : 0f, 32);
                    for (int k = 0; k < 8; k++) { float a = k * 45f * Mathf.Deg2Rad; float x0 = fx + Mathf.Cos(a) * (.5f + .2f * Hr(k + 400)), y0 = .45f + Mathf.Sin(a) * .18f; Zig(x0, y0, x0 + .05f, y0 + .18f, 3, .03f, .006f, .9f, 0f, 410 + k * 3); }
                    for (int k = 0; k < 4; k++) Arc(fx, .05f, .3f + k * .16f, .03f + k * .015f, 0f, 360f, .006f, .6f, 0f, 30);
                    return new EmpPose(fx, 0f, 0f, 0f);
                case "EMP_SMITE":    // 뇌정 강림: 하늘로 치켜든 창 + 하늘에서 창끝과 앞 땅으로 떨어지는 굵은 번개 + 먹구름 띠
                    Zig(fx + .2f, 1.05f, fx + .12f, .86f, 4, .03f, .02f, 1f, .3f, 500);
                    Zig(fx + .75f, 1.05f, fx + .85f, .04f, 10, .07f, .04f, 1f, .5f, 520); Zig(fx + 1.2f, 1.05f, fx + 1.25f, .3f, 7, .05f, .016f, .85f, 0f, 540);
                    for (int k = 0; k < 5; k++) Arc(fx + .3f + k * .3f, 1.0f, .2f, .06f, 180f, 360f, .02f, .5f, 0f, 16);
                    for (int k = 0; k < 3; k++) Arc(fx + .85f, .04f, .2f + k * .14f, .04f + k * .02f, 0f, 180f, .009f, .8f, .4f, 20);
                    return new EmpPose(fx, -6f, 78f, 88f);
                case "EMP_SCEPTER":  // 황제의 일갈(합 반격): 앞을 막은 번개 방패(겹 호) + 그 틈으로 찌르는 번개
                    for (int k = 0; k < 3; k++) Arc(fx + .25f, .5f, .3f + k * .05f, .38f + k * .05f, -70f, 70f, .014f - k * .003f, .9f, k == 0 ? .4f : 0f, 20);
                    Zig(fx + .35f, .52f, ASP + .1f, .55f, 7, .04f, .02f, 1f, .3f, 600);
                    return new EmpPose(fx, 20f, 0f, 2f);
                case "EMP_ORIBEON":  // "오"번"리"개"오"공"리"격: 머리 위 먹구름 띠 + 구름에서 땅으로 쏟아지는 줄기 + 땅의 십자·별(변 5 + 갈래 5) 금
                    for (int k = 0; k < 7; k++) Arc(fx + .05f + k * .26f, .98f + .03f * Hr(k + 900), .2f, .08f, 180f, 360f, .03f, .55f, 0f, 16);
                    for (int k = 0; k < 7; k++) { float x0 = fx + .3f + k * .2f; Zig(x0, .94f, x0 + .06f * (Hr(k + 910) - .5f), .05f, 8, .05f, .01f + .016f * Hr(k + 920), 1f, k % 3 == 0 ? .4f : 0f, 930 + k * 13); }
                    { float cx = fx + .95f; Stroke(cx - .55f, .05f, cx + .55f, .05f, .012f, .9f, .4f, false); Stroke(cx, .01f, cx, .14f, .012f, .9f, .4f, false);
                      for (int k = 0; k < 5; k++) { float a0 = (90f + k * 144f) * Mathf.Deg2Rad, a1 = (90f + (k + 1) * 144f) * Mathf.Deg2Rad; Stroke(cx + Mathf.Cos(a0) * .42f, .07f + Mathf.Sin(a0) * .06f, cx + Mathf.Cos(a1) * .42f, .07f + Mathf.Sin(a1) * .06f, .006f, .8f, 0f, false); Stroke(cx, .07f, cx + Mathf.Cos(a0) * .42f, .07f + Mathf.Sin(a0) * .06f, .004f, .7f, 0f, false); } }
                    return new EmpPose(fx, 10f, -30f, -55f);
                case "EMP_KIRUK":    // 끼룩 천벌(사용자 구상안 그림 2): 먹구름 속 금빛 후광 고리 · 쏟아지는 햇살 · 양옆 번개 기둥 — 빛나는 거대 황제가 삼지창을 겨눈 순간, 오른쪽 아래 작은 털뭉치(민미)
                    { float ox = fx + .2f, cy = .62f;
                      for (int k = 0; k < 8; k++) Arc(fx - .45f + k * .3f, .98f + .04f * Hr(k + 940), .24f, .09f, 180f, 360f, .035f, .5f, 0f, 16);   // 먹구름 띠
                      for (int k = 0; k < 4; k++) { float y = .45f + .12f * k; Arc(fx - .55f + (k % 2) * .1f, y, .16f, .07f, 0f, 360f, .025f, .45f, 0f, 14); Arc(fx + 1.55f - (k % 2) * .1f, y, .16f, .07f, 0f, 360f, .025f, .45f, 0f, 14); }
                      Arc(ox, cy + .18f, .56f, .12f, 0f, 360f, .02f, 1f, .4f, 44); Arc(ox, cy + .18f, .64f, .15f, 0f, 360f, .008f, .8f, 0f, 44);   // 후광 고리(두 겹)
                      for (int k = 0; k < 13; k++) { float x1 = ox - .9f + 1.8f * k / 12f; Stroke(ox + (x1 - ox) * .15f, cy + .15f, x1, .02f, .004f + .01f * Hr(k + 945), .55f, 0f, true); }   // 아래로 퍼지는 햇살
                      for (int k = 0; k < 4; k++) { float x0 = k < 2 ? fx - .45f + k * .22f : fx + 1.25f + (k - 2) * .22f; Zig(x0, 1.0f, x0 + .05f * (Hr(k + 950) - .5f), .02f, 9, .05f, .012f + .01f * Hr(k + 960), 1f, k % 2 == 0 ? .4f : 0f, 970 + k * 11); }   // 번개 기둥
                      float mx = ox + .8f, my = .07f; Arc(mx, my, .05f, .045f, 0f, 360f, .014f, .85f, 0f, 20);   // 작은 털뭉치(민미)
                      for (int k = 0; k < 10; k++) { float a = (k * 36f + 10f) * Mathf.Deg2Rad; Stroke(mx + Mathf.Cos(a) * .07f, my + Mathf.Sin(a) * .06f, mx + Mathf.Cos(a) * .15f, my + Mathf.Sin(a) * .12f, .005f, .9f, 0f, true); }
                      return new EmpPose(ox, 0f, -20f, -35f, 1.4f, -.08f, true); }
                default:             // EMP_JUDGMENT 천벌 — 뇌황의 심판: 등 뒤 후광 고리 + 하늘에서 쏟아지는 번개 여럿 + 갈라진 땅
                    for (int k = 0; k < 3; k++) Arc(fx - .02f, .62f, .22f + k * .1f, .22f + k * .1f, 0f, 360f, .008f, .8f, .4f, 30);
                    for (int k = 0; k < 7; k++) { float x0 = fx + .4f + k * .2f; Zig(x0, 1.05f, x0 + .05f * (Hr(k + 700) - .5f), .04f + .1f * Hr(k + 720), 8, .05f, .012f + .02f * Hr(k + 740), 1f, Hr(k) > .5f ? 1f : 0f, 760 + k * 13); }
                    for (int k = 0; k < 14; k++) { float x0 = fx - .5f + 2f * Hr(k + 800); Stroke(x0, .03f, x0 + .1f * (Hr(k + 820) - .5f), .03f + .06f * Hr(k + 840), .006f, .7f, 0f, true); }
                    return new EmpPose(fx, -10f, 96f, 92f);
            }
        }
        /// <summary>황제오리 실루엣 SDF. bright = 황제관 · 눈 · 망토 털 테두리 · 삼지창(밝게).</summary>
        static void EmperorFigure(EmpPose p)
        {
            float lean = p.lean * Mathf.Deg2Rad, fa = p.fa * Mathf.Deg2Rad, wa = p.wa * Mathf.Deg2Rad, sc = p.s, oy = p.oy;
            var up = new Vector2(Mathf.Sin(lean), Mathf.Cos(lean));
            var body = new Vector2(p.ox, .3f); var head = body + up * .21f + new Vector2(.03f, 0f); var sh = body + up * .07f + new Vector2(.06f, 0f);
            var hand = sh + new Vector2(Mathf.Cos(fa), Mathf.Sin(fa)) * .15f; var dir = new Vector2(Mathf.Cos(wa), Mathf.Sin(wa)); var nrm = new Vector2(-dir.y, dir.x);
            var tip = hand + dir * .36f; var butt = hand - dir * .2f;
            ForBox(p.ox - .65f * sc, Mathf.Max(0f, oy), p.ox + .75f * sc, Mathf.Min(1.05f, oy + 1.05f * sc), (idx, wx, wy) =>
            {
                float x = p.ox + (wx - p.ox) / sc, y = (wy - oy) / sc;   // 크기·높이 → 기본 자세 좌표
                float d = Ell(x, y, body, .17f, .155f, lean);                                                  // 통통한 몸
                d = Mathf.Min(d, Mathf.Sqrt((x - head.x) * (x - head.x) + (y - head.y) * (y - head.y)) - .1f);   // 큰 둥근 머리
                d = Mathf.Min(d, Ell(x, y, head + new Vector2(.11f, -.02f), .06f, .024f, -.1f));                // 넓적 부리
                float robe = Mathf.Min(Seg(x, y, body.x - .06f, body.y + .1f, body.x - .3f, .03f, out _) - .07f, Ell(x, y, new Vector2(body.x - .2f, .06f), .18f, .055f, 0f));   // 끌리는 망토
                d = Mathf.Min(d, robe);
                d = Mathf.Min(d, Seg(x, y, sh.x, sh.y, hand.x, hand.y, out _) - .03f);                           // 앞날개
                d = Mathf.Min(d, Ell(x, y, new Vector2(body.x + .05f, .02f), .07f, .02f, 0f));                   // 물갈퀴
                var cb = head + new Vector2(0f, .085f); float crown = Mathf.Max(Mathf.Abs(x - cb.x) - .065f, Mathf.Abs(y - cb.y - .02f) - .025f);   // 황제관 띠
                for (int k = -1; k <= 1; k++) crown = Mathf.Min(crown, Seg(x, y, cb.x + k * .045f, cb.y + .04f, cb.x + k * .055f, cb.y + .085f - Mathf.Abs(k) * .02f, out _) - .008f);
                crown = Mathf.Min(crown, Mathf.Sqrt((x - cb.x) * (x - cb.x) + (y - cb.y - .1f) * (y - cb.y - .1f)) - .016f);   // 꼭대기 구슬
                d = Mathf.Min(d, crown);
                float eye = Mathf.Sqrt((x - head.x - .045f) * (x - head.x - .045f) + (y - head.y - .02f) * (y - head.y - .02f)) - .011f;
                float fur = Mathf.Abs(robe) < .008f && y < .1f ? -1f : 1f;                                       // 망토 아랫단 흰 털
                float spear = Seg(x, y, butt.x, butt.y, tip.x, tip.y, out _) - .007f;                            // 삼지창 자루 + 세 갈래 번개 날
                for (int k = -1; k <= 1; k++) { var b0 = tip + nrm * (k * .035f); var b1 = b0 + dir * (k == 0 ? .1f : .07f) + nrm * (k * .012f); spear = Mathf.Min(spear, Seg(x, y, b0.x, b0.y, b1.x, b1.y, out _) - .006f); }
                spear = Mathf.Min(spear, Seg(x, y, tip.x - nrm.x * .04f, tip.y - nrm.y * .04f, tip.x + nrm.x * .04f, tip.y + nrm.y * .04f, out _) - .006f);
                d *= sc; spear *= sc;
                float rim = Mathf.Clamp01(1 - Mathf.Abs(d) * H * 0.35f) * Mathf.Clamp01(glow[idx]);
                if (p.radiant)
                {   // 빛나는 강림: 밝은 몸(안쪽일수록 더 밝게) + 검은 윤곽, 눈은 검게
                    lum[idx] = Mathf.Max(lum[idx], rim * 0.8f);
                    if (d < 0) lum[idx] = 0.74f + 0.2f * Mathf.Clamp01(-d * 8f);
                    if (Mathf.Abs(d) < 1.6f / H) lum[idx] = 0.1f;
                    if (crown < 0f) lum[idx] = 0.97f; if (eye < 0f) lum[idx] = 0.08f; if (spear < 0f) lum[idx] = 1f;
                    return;
                }
                if (d < 0) lum[idx] = 0.02f + 0.15f * rim; lum[idx] = Mathf.Max(lum[idx], rim * 0.8f);
                if (crown < 0f || eye < 0f) lum[idx] = 0.85f; if (fur < 0f && d < .004f) lum[idx] = Mathf.Max(lum[idx], .7f);
                if (spear < 0f) lum[idx] = 0.95f;
            });
        }

        /// <summary>레이저 블레이더 스킬 무늬(난수 없음 — tools/illustration_preview.py 의 laser_scene 과 같음).</summary>
        static void LaserScene(string id, float fx)
        {
            switch (id)
            {
                case "LASER_2": Arc(fx + .45f, .45f, .95f, .16f, 200f, -20f, .03f, 1f, 0f, 28); Arc(fx + .4f, .52f, .7f, .1f, 195f, -10f, .015f, .9f, 0f, 24); break;   // 넓게 휩쓰는 가로 광선
                case "LASER_3": Stroke(fx + .5f, .02f, fx + .5f, .98f, .022f, 1f, 0f, true); Stroke(fx - .1f, .5f, fx + 1.1f, .5f, .02f, 1f, 0f, true); break;   // 십자 광선
                case "LASER_Q":   // 날아가는 광륜(고리) + 뒤로 남는 줄
                    Arc(fx + 1.05f, .6f, .17f, .1f, 0f, 360f, .018f, 1f, 0f, 30); Arc(fx + 1.05f, .6f, .1f, .06f, 0f, 360f, .01f, 1f, 0f, 24);
                    for (int k = 0; k < 5; k++) { float y = .52f + k * .04f; Stroke(fx + .35f, y, fx + .88f, .6f + (y - .6f) * .4f, .006f, .8f, 0f, true); }
                    break;
                case "LASER_E": foreach (var (rx, ry) in new[] { (.5f, .18f), (.72f, .26f), (.95f, .34f) }) Arc(fx, .42f, rx, ry, 0f, 360f, .012f, .9f, 0f, 36); break;   // 겹겹 빛 고리
                case "LASER_R":   // 몸을 감싸는 큰 광륜 + 바퀴살
                    Arc(fx + .05f, .5f, .85f, .48f, 0f, 360f, .03f, 1f, 0f, 40);
                    for (int k = 0; k < 16; k++) { float a = k * Mathf.PI * 2f / 16f; Stroke(fx + .05f + Mathf.Cos(a) * .3f, .5f + Mathf.Sin(a) * .17f, fx + .05f + Mathf.Cos(a) * .55f, .5f + Mathf.Sin(a) * .31f, .008f, .85f, 0f, true); }
                    break;
            }
        }

        /// <summary>인물 실루엣(캡슐 SDF): 검은 몸 + 빛 쪽 가장자리 하이라이트 + 밝은 칼날. pose = 몸 기울기, 앞팔, 뒷팔, 앞다리, 뒷다리, 무기 각도(도).</summary>
        /// <summary>무기 모양(밝은 실루엣)까지의 거리: 0 검(앞손에서 무기 각도로 뻗은 날) · 1 베개 방패(앞손의 땅콩 모양) · 2 회전 쌍검(양손 끝 바람개비 두 날).</summary>
        /// <summary>고순신 머리 SDF: 둥근 고래 머리 + 앞으로 튀어나온 주둥이 + 투구(반타원) + 차양 + 상모 다발. bright = 금테 · 눈(밝게).</summary>
        static float GeneralHead(float x, float y, Vector2 c, out bool bright)
        {
            float d = Ell(x, y, c, .085f, .068f, 0f);                                                        // 둥근 고래 머리
            d = Mathf.Min(d, Ell(x, y, c + new Vector2(.075f, -.02f), .052f, .034f, 0f));                   // 툭 튀어나온 주둥이
            float dome = Mathf.Max(Ell(x, y, c + new Vector2(0f, .035f), .09f, .07f, 0f), (c.y + .034f) - y); d = Mathf.Min(d, dome);   // 투구
            d = Mathf.Min(d, Seg(x, y, c.x - .1f, c.y + .034f, c.x + .125f, c.y + .028f, out _) - .006f);   // 차양
            for (int k = -3; k <= 3; k++) d = Mathf.Min(d, Seg(x, y, c.x, c.y + .1f, c.x - .03f + k * .03f, c.y + .16f - Mathf.Abs(k) * .022f, out _) - .009f);   // 상모
            float eye = Mathf.Sqrt((x - c.x - .045f) * (x - c.x - .045f) + (y - c.y - .008f) * (y - c.y - .008f)) - .009f;
            bool rib = dome < -.004f && (Mathf.Abs(x - c.x) < .0045f || Mathf.Abs(x - c.x - .045f) < .004f || Mathf.Abs(x - c.x + .045f) < .004f);   // 투구 금살
            bright = eye < 0f || rib; return d;
        }
        static float PropDist(float x, float y, int prop, Vector2 front, Vector2 back, float wa)
        {
            var dir = new Vector2(Mathf.Cos(wa), Mathf.Sin(wa));
            if (prop == 1)
            {
                var c = front + dir * .05f; var n = new Vector2(-dir.y, dir.x);
                float a = Mathf.Sqrt((x - (c.x + n.x * .055f)) * (x - (c.x + n.x * .055f)) + (y - (c.y + n.y * .055f)) * (y - (c.y + n.y * .055f))) - .07f;
                float b = Mathf.Sqrt((x - (c.x - n.x * .055f)) * (x - (c.x - n.x * .055f)) + (y - (c.y - n.y * .055f)) * (y - (c.y - n.y * .055f))) - .07f;
                return Mathf.Min(a, b);
            }
            if (prop == 2)
            {
                float d = 9f;
                foreach (var (h, sg) in new[] { (front, 1f), (back, -1f) })
                {
                    var c = h + dir * .04f; var n = new Vector2(-dir.y, dir.x);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var m1 = c + n * (.09f * k) + dir * (.03f * sg * k); var t1 = c + n * (.17f * k) + dir * (.09f * sg * k);   // 휘어 감긴 초승달 날
                        d = Mathf.Min(d, Seg(x, y, c.x, c.y, m1.x, m1.y, out _) - .011f); d = Mathf.Min(d, Seg(x, y, m1.x, m1.y, t1.x, t1.y, out _) - .006f);
                    }
                    d = Mathf.Min(d, Mathf.Sqrt((x - c.x) * (x - c.x) + (y - c.y) * (y - c.y)) - .016f);
                }
                return d;
            }
            if (prop == 3)   // 레이저 블레이더: 손의 고리를 가운데로 양쪽으로 뻗은 긴 광선
            {
                var a = front + dir * .5f; var b = front - dir * .38f;
                float d = Seg(x, y, b.x, b.y, a.x, a.y, out _) - .009f; float rr = Mathf.Sqrt((x - front.x) * (x - front.x) + (y - front.y) * (y - front.y));
                return Mathf.Min(d, Mathf.Abs(rr - .03f) - .007f);
            }
            if (prop == 4)   // 고순신 장검: 긴 날 + 코등이 + 손잡이
            {
                var tp = front + dir * .5f; var n = new Vector2(-dir.y, dir.x); var g = front + dir * .03f;
                float d = Seg(x, y, front.x, front.y, tp.x, tp.y, out _) - .009f;
                d = Mathf.Min(d, Seg(x, y, g.x - n.x * .025f, g.y - n.y * .025f, g.x + n.x * .025f, g.y + n.y * .025f, out _) - .006f);
                var pm = front - dir * .07f; return Mathf.Min(d, Seg(x, y, front.x, front.y, pm.x, pm.y, out _) - .007f);
            }
            if (prop == 5)   // 고순신 각궁: 손에서 위아래로 휜 활대(끝이 젖혀짐) + 뒷손까지 당긴 시위 + 메긴 화살
            {
                var n = new Vector2(-dir.y, dir.x); float d = 9f; Vector2 prev = front;
                Vector2 Bow(float k) => front + n * (.19f * k) - dir * (.05f * k * k) + (Mathf.Abs(k) > .85f ? (n * Mathf.Sign(k) * .0f + dir * (.06f * (Mathf.Abs(k) - .85f) / .15f)) : Vector2.zero);
                for (int sg = -1; sg <= 1; sg += 2) { prev = front; for (int j = 1; j <= 8; j++) { var q = Bow(sg * j / 8f); d = Mathf.Min(d, Seg(x, y, prev.x, prev.y, q.x, q.y, out _) - .007f); prev = q; } }
                var t0 = Bow(-1f); var t1 = Bow(1f);
                d = Mathf.Min(d, Seg(x, y, t0.x, t0.y, back.x, back.y, out _) - .0025f); d = Mathf.Min(d, Seg(x, y, back.x, back.y, t1.x, t1.y, out _) - .0025f);
                var ah = front + dir * .12f; return Mathf.Min(d, Seg(x, y, back.x, back.y, ah.x, ah.y, out _) - .0035f);
            }
            var tip = front + dir * .34f; return Seg(x, y, front.x, front.y, tip.x, tip.y, out _) - .008f;
        }

        static void Figure(float[] pose, float ox, int prop = 0, bool general = false)
        {
            float lean = pose[0] * Mathf.Deg2Rad, fa = pose[1] * Mathf.Deg2Rad, ba = pose[2] * Mathf.Deg2Rad, fl = pose[3] * Mathf.Deg2Rad, bl = pose[4] * Mathf.Deg2Rad, wa = pose[5] * Mathf.Deg2Rad;
            var hip = new Vector2(ox, 0.35f); var up = new Vector2(Mathf.Sin(lean), Mathf.Cos(lean)); var chest = hip + up * 0.22f; var head = chest + up * 0.09f;
            Vector2[] Limb(Vector2 o, float ang, float l1, float l2, float bend) { var e = o + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * l1; var w = e + new Vector2(Mathf.Cos(ang + bend), Mathf.Sin(ang + bend)) * l2; return new[] { e, w }; }
            var f = Limb(chest, fa, .12f, .11f, -.3f); var b = Limb(chest, ba, .11f, .1f, .4f); var fk = Limb(hip, fl, .15f, .15f, -.5f); var bk = Limb(hip, bl, .15f, .15f, .6f);
            var cape = chest + new Vector2(-.18f, -.12f); var tip = f[1] + new Vector2(Mathf.Cos(wa), Mathf.Sin(wa)) * .34f;
            var caps = new (Vector2 a, Vector2 b, float r)[] { (hip, chest, .05f), (chest, f[0], .022f), (f[0], f[1], .02f), (chest, b[0], .022f), (b[0], b[1], .02f), (hip, fk[0], .03f), (fk[0], fk[1], .026f), (hip, bk[0], .03f), (bk[0], bk[1], .026f), (chest, cape, .045f) };
            if (general) head = chest + up * .12f;   // 고순신: 크고 둥근 고래 머리
            Vector2 hc = head; bool bright = false;
            ForBox(ox - .6f, 0f, ox + .7f, 1.05f, (idx, x, y) =>
            {
                float d = Mathf.Sqrt((x - head.x) * (x - head.x) + (y - head.y) * (y - head.y)) - .05f;
                if (general) d = GeneralHead(x, y, hc, out bright);
                foreach (var c in caps) d = Mathf.Min(d, Seg(x, y, c.a.x, c.a.y, c.b.x, c.b.y, out _) - c.r);
                float rim = Mathf.Clamp01(1 - Mathf.Abs(d) * H * 0.35f) * Mathf.Clamp01(glow[idx]);
                if (d < 0) lum[idx] = 0.02f + 0.15f * rim; lum[idx] = Mathf.Max(lum[idx], rim * 0.8f);
                if (general && bright) lum[idx] = 0.8f;   // 투구 금테 · 고래 눈
                float pd = PropDist(x, y, prop, f[1], b[1], wa); if (pd < 0) lum[idx] = prop == 1 ? 0.82f : prop == 3 ? 1f : 0.9f;
                if (prop == 3) neon[idx] = Mathf.Max(neon[idx], Mathf.Exp(-Mathf.Max(pd, 0f) * 38f));   // 광선 칼날 번짐
            });
        }
    }
}
