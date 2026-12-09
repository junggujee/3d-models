using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 들판 꾸미기(그래픽 개선 Phase 2, 사용자 선택 "적당히"): 맵 구조는 그대로 두고 잔디 바닥 위에만 얹음.
    /// ① 잔디 바닥(재질 Mountain_Grass*) 에 큰 얼룩 색 변화(Standard Detail ×2, GroundMacro.png — 평균 1 이라 전체 밝기는 그대로)
    /// ② 잔디 다발 · 들꽃 · 작은 바위: 잔디 면(완만한 곳)에서만 면적 비례로 뽑아 32m 칸마다 한 메시로 합침 → 가까운 칸만 켬(충돌 없음 → 이동 · 전투 · NavMesh 에 영향 없음)
    /// ③ 떠다니는 꽃가루: 카메라 주변 파티클 하나(바깥 들판 높이에서만)
    /// ④ 접지 그림자: 캐릭터 발밑 부드러운 원(BlobShadow) — 해 그림자와 함께 땅에 붙어 보이게
    /// 그림: tools/field_art.py → Resources/World/Field/*, 셰이더 Resources/Shaders/MoominGrass.shader. GameManager.Start 가 한 번 부름.
    /// </summary>
    public class FieldDressing : MonoBehaviour
    {
        public static bool Enabled = true;   // 설정(저사양)에서 끌 수 있게
        const float Cell = 32f, GrassDist = 115f, FlowerDist = 135f, RockDist = 230f, MaxHeight = 150f;
        const int GrassClusters = 3600, FlowerGroups = 700, Rocks = 420;   // 약 1.3km² 잔디 면 기준(무리당 3~7 다발)
        readonly List<(GameObject go, Vector3 c, float dist)> cells = new();
        Transform cam; float nextCheck; ParticleSystem pollen; float nextBlobScan;
        static Material grassMat, flowerMat, rockMat, blobMat; static Mesh blobMesh;

        public static void Ensure()
        {
            if (!Enabled || FindFirstObjectByType<FieldDressing>() != null) return;
            new GameObject("FieldDressing").AddComponent<FieldDressing>();
        }

        /// <summary>잔디 바닥 재질(맵 원본 이름): Map_8 = 넓은 바닥 · 마을 잔디, Mountain_Grass = 산기슭 풀.</summary>
        static readonly string[] GrassMats = { "Map_8", "Mountain_Grass" };
        static bool IsGrass(Material m) { if (m == null) return false; foreach (var g in GrassMats) if (m.name == g || m.name.StartsWith(g + " ")) return true; return false; }
        public struct Anchor { public Vector3 p, n; public byte kind; }   // kind 0 잔디 무리 · 1 꽃 무리 · 2 바위
        const string ScatterRes = "World/Field/Scatter";                 // 설정(MoominSetup.BuildScene)이 구워 둔 자리 — 실행 중엔 맵 메시가 정적 배칭돼 읽을 수 없음

        void Start()
        {
            var macro = Resources.Load<Texture2D>("World/Field/GroundMacro");
            var baked = Resources.Load<TextAsset>(ScatterRes);
            var tiling = new Dictionary<string, float>(); List<Anchor> anchors = null;
            if (baked != null) anchors = Read(baked.bytes, tiling);
            var swapped = new Dictionary<Material, Material>(); var tris = new List<(Vector3 a, Vector3 b, Vector3 c, float area)>();
            foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var mats = mr.sharedMaterials; bool changed = false; var mf = mr.GetComponent<MeshFilter>();
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i]; if (!IsGrass(m)) continue;
                    if (macro != null)
                    {
                        if (!swapped.TryGetValue(m, out var copy))
                        {
                            copy = new Material(m) { name = m.name + " (Field)" }; float tl = tiling.TryGetValue(BaseName(m.name), out var tv) ? tv : 0.11f;
                            copy.SetTexture("_DetailAlbedoMap", macro); copy.SetTextureScale("_DetailAlbedoMap", new Vector2(tl, tl)); copy.EnableKeyword("_DETAIL_MULX2");
                            swapped[m] = copy;
                        }
                        mats[i] = copy; changed = true;
                    }
                    if (anchors == null && mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable && Lod0(mr.name) && i < mf.sharedMesh.subMeshCount) CollectTris(mf.sharedMesh, i, mr.transform, tris);
                }
                if (changed) mr.sharedMaterials = mats;
            }
            if (anchors == null && tris.Count > 0) anchors = Sample(tris, false);   // 구운 자리가 없고 메시를 읽을 수 있을 때(배칭 끔)
            if (anchors != null) Build(anchors);
            MakePollen();
            Debug.Log($"[들판] 자리 {(baked != null ? "구운 파일" : "실시간")} {anchors?.Count ?? 0}개 · 칸 {cells.Count}개 · 바닥 얼룩 재질 {swapped.Count}개");
        }

        static string BaseName(string n) { int k = n.IndexOf(' '); return k < 0 ? n : n.Substring(0, k); }
        static bool Lod0(string n) => !n.Contains("_LOD1") && !n.Contains("_LOD2");

        /// <summary>에디터(설정 단계)에서 지금 장면의 잔디 면으로 자리를 뽑아 바이트로. 지붕·건물 아래(위에서 쏜 광선이 더 높은 곳에 맞음)는 뺌.</summary>
        public static byte[] BakeScatter()
        {
            var tris = new List<(Vector3, Vector3, Vector3, float)>(); var tiling = new Dictionary<string, float>();
            foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || !Lod0(mr.name)) continue;
                var mats = mr.sharedMaterials;
                for (int i = 0; i < mats.Length && i < mf.sharedMesh.subMeshCount; i++)
                {
                    if (!IsGrass(mats[i])) continue;
                    CollectTris(mf.sharedMesh, i, mr.transform, tris);
                    if (!tiling.ContainsKey(BaseName(mats[i].name))) tiling[BaseName(mats[i].name)] = MacroTiling(mf.sharedMesh, i, mr.transform);
                }
            }
            Physics.SyncTransforms();
            var anchors = Sample(tris, true);
            using var ms = new System.IO.MemoryStream(); using var w = new System.IO.BinaryWriter(ms);
            w.Write(1); w.Write(tiling.Count); foreach (var kv in tiling) { w.Write(kv.Key); w.Write(kv.Value); }
            w.Write(anchors.Count); foreach (var a in anchors) { w.Write(a.kind); w.Write(a.p.x); w.Write(a.p.y); w.Write(a.p.z); w.Write(a.n.x); w.Write(a.n.y); w.Write(a.n.z); }
            Debug.Log($"[들판] 자리 굽기: 잔디 면 {tris.Count}개 → 자리 {anchors.Count}개 · 얼룩 타일 " + string.Join(", ", System.Linq.Enumerable.Select(tiling, kv => kv.Key + "=" + kv.Value.ToString("0.###"))));
            return ms.ToArray();
        }

        static List<Anchor> Read(byte[] data, Dictionary<string, float> tiling)
        {
            using var r = new System.IO.BinaryReader(new System.IO.MemoryStream(data)); int ver = r.ReadInt32(); if (ver != 1) return null;
            int nt = r.ReadInt32(); for (int i = 0; i < nt; i++) tiling[r.ReadString()] = r.ReadSingle();
            int n = r.ReadInt32(); var list = new List<Anchor>(n);
            for (int i = 0; i < n; i++) list.Add(new Anchor { kind = r.ReadByte(), p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), n = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) });
            return list;
        }

        /// <summary>얼룩 텍스처 한 장이 약 70m 를 덮게: (UV 1 당 미터)/70.</summary>
        static float MacroTiling(Mesh mesh, int sub, Transform t)
        {
            var v = mesh.vertices; var uv = mesh.uv; var idx = mesh.GetTriangles(sub); if (uv.Length == 0) return 0.11f;
            float meters = 0, uvs = 0; var m = t.localToWorldMatrix;
            for (int k = 0; k + 1 < idx.Length && k < 3000; k += 3) { meters += (m.MultiplyPoint3x4(v[idx[k]]) - m.MultiplyPoint3x4(v[idx[k + 1]])).magnitude; uvs += (uv[idx[k]] - uv[idx[k + 1]]).magnitude; }
            return uvs > 1e-4f ? Mathf.Clamp(meters / uvs / 70f, 0.002f, 2f) : 0.11f;
        }

        static void CollectTris(Mesh mesh, int sub, Transform t, List<(Vector3, Vector3, Vector3, float)> outTris)
        {
            var v = mesh.vertices; var idx = mesh.GetTriangles(sub); var m = t.localToWorldMatrix;
            for (int k = 0; k + 2 < idx.Length; k += 3)
            {
                Vector3 a = m.MultiplyPoint3x4(v[idx[k]]), b = m.MultiplyPoint3x4(v[idx[k + 1]]), c = m.MultiplyPoint3x4(v[idx[k + 2]]);
                var n = Vector3.Cross(b - a, c - a); float area = n.magnitude * 0.5f; if (area < 0.05f) continue;
                if (Mathf.Abs(n.normalized.y) < 0.86f || a.y > MaxHeight) continue;   // 완만한 바깥 들판만(하늘 위 실내 · 천상국은 제외)
                outTris.Add((a, b, c, area));
            }
        }

        // ── 흩뿌리기 ───────────────────────────────────────────────────────
        class Builder { public readonly List<Vector3> v = new(), n = new(); public readonly List<Vector2> uv = new(); public readonly List<Color> col = new(); public readonly List<int> t = new(); }
        readonly Dictionary<(int, int, int), Builder> build = new();   // (종류, 칸 x, 칸 z)

        /// <summary>면적 비례로 무리 중심을 뽑음. cover=true 면 위에서 광선을 쏴 지붕·다리 아래 자리는 버림(에디터 굽기).</summary>
        static List<Anchor> Sample(List<(Vector3 a, Vector3 b, Vector3 c, float area)> tris, bool cover)
        {
            var list = new List<Anchor>(); if (tris.Count == 0) return list;
            var cum = new float[tris.Count]; float sum = 0; for (int i = 0; i < tris.Count; i++) { sum += tris[i].area; cum[i] = sum; }
            var rng = new System.Random(20261209);
            void Add(byte kind, int want)
            {
                int tries = 0;
                for (int got = 0; got < want && tries < want * 4; tries++)
                {
                    float r = (float)rng.NextDouble() * sum; int lo = 0, hi = cum.Length - 1; while (lo < hi) { int mid = (lo + hi) / 2; if (cum[mid] < r) lo = mid + 1; else hi = mid; }
                    var tr = tris[lo]; float u = (float)rng.NextDouble(), w = (float)rng.NextDouble(); if (u + w > 1) { u = 1 - u; w = 1 - w; }
                    var n = Vector3.Cross(tr.b - tr.a, tr.c - tr.a).normalized; if (n.y < 0) n = -n;
                    var p = tr.a + (tr.b - tr.a) * u + (tr.c - tr.a) * w;
                    if (cover && Physics.Raycast(p + Vector3.up * 60f, Vector3.down, out var hit, 61f, ~0, QueryTriggerInteraction.Ignore) && hit.point.y > p.y + 0.6f) continue;   // 건물·다리 아래
                    list.Add(new Anchor { p = p, n = n, kind = kind }); got++;
                }
            }
            Add(0, GrassClusters); Add(1, FlowerGroups); Add(2, Rocks);
            return list;
        }

        void Build(List<Anchor> anchors)
        {
            var rng = new System.Random(77);
            float Rnd(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            Vector3 OnPlane(Vector3 p, Vector3 n, float dx, float dz) { var q = p + new Vector3(dx, 0, dz); q.y = p.y - (n.x * dx + n.z * dz) / Mathf.Max(0.3f, n.y); return q; }
            foreach (var an in anchors)
            {
                var p = an.p; var n = an.n;
                if (an.kind == 0)
                {
                    int count = rng.Next(3, 8);
                    for (int k = 0; k < count; k++)
                    {
                        float a = Rnd(0, Mathf.PI * 2), r = Rnd(0, 1.6f); var q = OnPlane(p, n, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                        float tone = Rnd(0.8f, 1.05f); var tint = new Color(tone * Rnd(0.92f, 1.05f), tone, tone * Rnd(0.85f, 1f));
                        Quad(Get(0, q), q, Rnd(0, 180), Rnd(0.8f, 1.35f), Rnd(0.45f, 0.85f), 3, tint, new Rect(0, 0, 1, 1));
                    }
                }
                else if (an.kind == 1)
                {
                    int kind = rng.Next(0, 4), count = rng.Next(2, 6); var uvr = new Rect((kind % 2) * 0.5f, (kind / 2) * 0.5f, 0.5f, 0.5f);
                    for (int k = 0; k < count; k++)
                    {
                        float a = Rnd(0, Mathf.PI * 2), r = Rnd(0, 1.2f); var q = OnPlane(p, n, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                        Quad(Get(1, q), q, Rnd(0, 180), Rnd(0.35f, 0.55f), Rnd(0.3f, 0.48f), 2, Color.white, uvr);
                    }
                }
                else
                {
                    float sc = Rnd(0.18f, 0.75f) * (rng.NextDouble() < 0.12 ? 2f : 1f); float g = Rnd(0.48f, 0.68f);
                    Rock(Get(2, p), p - n * sc * 0.3f, sc, new Color(g, g * Rnd(0.97f, 1.02f), g * Rnd(0.92f, 0.98f), 0), rng);
                }
            }
            // 칸마다 메시 하나
            var root = transform;
            foreach (var kv in build)
            {
                var (kind, cx, cz) = kv.Key; var b = kv.Value; if (b.t.Count == 0) continue;
                var mesh = new Mesh { indexFormat = b.v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(b.v); mesh.SetNormals(b.n); mesh.SetUVs(0, b.uv); mesh.SetColors(b.col); mesh.SetTriangles(b.t, 0); mesh.RecalculateBounds();
                var go = new GameObject((kind == 0 ? "Grass_" : kind == 1 ? "Flowers_" : "Rocks_") + cx + "_" + cz); go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Mat(kind);
                mr.shadowCastingMode = kind == 2 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;   // 풀 그림자는 끔(성능 · 얼룩 방지)
                cells.Add((go, mesh.bounds.center, kind == 0 ? GrassDist : kind == 1 ? FlowerDist : RockDist));
            }
            build.Clear();
        }

        Builder Get(int kind, Vector3 p)
        {
            var key = (kind, Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
            if (!build.TryGetValue(key, out var b)) { b = new Builder(); build[key] = b; }
            return b;
        }

        /// <summary>십자로 엇갈린 세로 판 planes 장(풀 · 꽃). 정점 색 a = 흔들림(아래 0 · 위 1).</summary>
        static void Quad(Builder b, Vector3 p, float yaw, float w, float h, int planes, Color tint, Rect uv)
        {
            for (int k = 0; k < planes; k++)
            {
                var dir = Quaternion.Euler(0, yaw + k * 180f / planes, 0) * Vector3.right * (w * 0.5f); int s = b.v.Count;
                b.v.Add(p - dir); b.v.Add(p + dir); b.v.Add(p + dir + Vector3.up * h); b.v.Add(p - dir + Vector3.up * h);
                for (int j = 0; j < 4; j++) b.n.Add(Vector3.up);
                b.uv.Add(new Vector2(uv.xMin, uv.yMin)); b.uv.Add(new Vector2(uv.xMax, uv.yMin)); b.uv.Add(new Vector2(uv.xMax, uv.yMax)); b.uv.Add(new Vector2(uv.xMin, uv.yMax));
                var c0 = tint; c0.a = 0f; var c1 = tint; c1.a = 1f; b.col.Add(c0); b.col.Add(c0); b.col.Add(c1); b.col.Add(c1);
                b.t.Add(s); b.t.Add(s + 2); b.t.Add(s + 1); b.t.Add(s); b.t.Add(s + 3); b.t.Add(s + 2);
            }
        }

        /// <summary>찌그러뜨린 팔면체(작은 바위, 땅에 30% 묻힘). 면마다 따로 정점 → 각진 음영.</summary>
        static void Rock(Builder b, Vector3 p, float s, Color col, System.Random rng)
        {
            Vector3[] d = { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            var pts = new Vector3[6]; float yaw = (float)rng.NextDouble() * 360f;
            for (int i = 0; i < 6; i++) { var q = d[i]; q.x *= 1f + 0.35f * (float)rng.NextDouble(); q.z *= 1f + 0.35f * (float)rng.NextDouble(); q.y *= 0.55f + 0.3f * (float)rng.NextDouble(); pts[i] = p + Quaternion.Euler(0, yaw, 0) * q * s; }
            int[,] f = { { 0, 2, 4 }, { 0, 4, 3 }, { 0, 3, 5 }, { 0, 5, 2 }, { 1, 4, 2 }, { 1, 3, 4 }, { 1, 5, 3 }, { 1, 2, 5 } };
            for (int i = 0; i < 8; i++)
            {
                Vector3 a = pts[f[i, 0]], c = pts[f[i, 1]], e = pts[f[i, 2]]; var n = Vector3.Cross(e - a, c - a).normalized; int st = b.v.Count;   // 삼각형 (a, e, c) 의 앞면(바깥) 노멀
                b.v.Add(a); b.v.Add(c); b.v.Add(e); for (int j = 0; j < 3; j++) { b.n.Add(n); b.uv.Add(Vector2.zero); b.col.Add(col); }
                b.t.Add(st); b.t.Add(st + 2); b.t.Add(st + 1);
            }
        }

        static Material Mat(int kind)
        {
            var sh = Shader.Find("MoominAction/Grass");
            if (kind == 0) { if (grassMat == null) { grassMat = new Material(sh) { mainTexture = Resources.Load<Texture2D>("World/Field/GrassClump") }; grassMat.SetFloat("_Cutoff", 0.45f); } return grassMat; }
            if (kind == 1) { if (flowerMat == null) { flowerMat = new Material(sh) { mainTexture = Resources.Load<Texture2D>("World/Field/Flowers") }; flowerMat.SetFloat("_Cutoff", 0.5f); flowerMat.SetFloat("_Wind", 0.06f); } return flowerMat; }
            if (rockMat == null) { var std = Shader.Find("Standard"); rockMat = new Material(std) { color = new Color(0.6f, 0.6f, 0.58f) }; rockMat.SetFloat("_Glossiness", 0.12f); rockMat.enableInstancing = true; }
            return rockMat;
        }

        // ── 꽃가루 ────────────────────────────────────────────────────────
        void MakePollen()
        {
            var go = new GameObject("Pollen"); go.transform.SetParent(transform, false);
            pollen = go.AddComponent<ParticleSystem>(); pollen.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = pollen.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f); main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.97f, 0.82f, 0.6f), new Color(1f, 1f, 0.95f, 0.35f));
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 90; main.gravityModifier = -0.005f;
            var em = pollen.emission; em.rateOverTime = 9f;
            var sh = pollen.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(36f, 7f, 36f);
            var noise = pollen.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.25f; noise.scrollSpeed = 0.2f;
            var col = pollen.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.75f), new GradientAlphaKey(0, 1) }); col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Particles/Standard Unlit"); if (shader == null) shader = Shader.Find("Sprites/Default");
            var m = new Material(shader) { mainTexture = SoftDot() }; r.sharedMaterial = m;
            if (m.shader.name == "Particles/Standard Unlit") { m.SetFloat("_Mode", 2); m.SetOverrideTag("RenderType", "Transparent"); m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0); m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue = 3000; }
            pollen.Play();
        }

        static Texture2D softDot;
        static Texture2D SoftDot()
        {
            if (softDot != null) return softDot;
            softDot = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 16f; float a = Mathf.Clamp01(1f - d); softDot.SetPixel(x, y, new Color(1, 1, 1, a * a)); }
            softDot.Apply(); return softDot;
        }

        // ── 매 프레임(가벼움): 칸 켜고 끄기 0.3초마다 · 꽃가루 따라가기 · 발밑 그림자 붙이기 1초마다 ──
        void Update()
        {
            if (cam == null) { var c = Camera.main; if (c == null) return; cam = c.transform; }
            Vector3 cp = cam.position;
            if (pollen != null)
            {
                bool outdoor = cp.y < MaxHeight; pollen.transform.position = cp + cam.forward * 8f;
                var em = pollen.emission; em.enabled = outdoor && !UIState.Paused;
            }
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 0.3f;
                foreach (var (go, c, dist) in cells) { var d = c - cp; d.y = 0; bool on = d.sqrMagnitude < (dist + Cell) * (dist + Cell) && cp.y < MaxHeight + 60f; if (go.activeSelf != on) go.SetActive(on); }
            }
            if (Time.unscaledTime >= nextBlobScan)
            {
                nextBlobScan = Time.unscaledTime + 2f;
                foreach (var s in FindObjectsByType<CharacterStats>(FindObjectsSortMode.None)) if (s != null && !s.TryGetComponent<BlobShadow>(out _)) s.gameObject.AddComponent<BlobShadow>();
            }
        }

        public static Material BlobMat()
        {
            if (blobMat != null) return blobMat;
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32f; float a = Mathf.Clamp01(1f - d); tex.SetPixel(x, y, new Color(0, 0, 0, 0.42f * a * a * (3 - 2 * a))); }
            tex.Apply();
            var sh = Shader.Find("Sprites/Default"); blobMat = new Material(sh) { mainTexture = tex, renderQueue = 2450 }; return blobMat;
        }
        public static Mesh BlobMesh()
        {
            if (blobMesh != null) return blobMesh;
            blobMesh = new Mesh { vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, 0, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
            blobMesh.RecalculateNormals(); return blobMesh;
        }
    }

    /// <summary>캐릭터 발밑 접지 그림자(부드러운 원). 아래로 광선 한 번 → 땅 기울기에 맞춰 1cm 띄움. 캐릭터 크기(콜라이더)에 맞춘 지름.</summary>
    public class BlobShadow : MonoBehaviour
    {
        Transform quad; float size = 1f; int mask;
        void Start()
        {
            var col = GetComponent<Collider>(); var cc = GetComponent<CharacterController>();
            float r = cc != null ? cc.radius * transform.lossyScale.x : col != null ? Mathf.Max(col.bounds.extents.x, col.bounds.extents.z) : 0.5f;
            size = Mathf.Clamp(r * 3.0f, 0.6f, 9f);
            var go = new GameObject("BlobShadow"); go.layer = gameObject.layer; quad = go.transform;
            go.AddComponent<MeshFilter>().sharedMesh = FieldDressing.BlobMesh(); var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = FieldDressing.BlobMat();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            mask = ~0; foreach (var n in new[] { "Player", "Enemy", "Pet", "Ignore Raycast" }) { int l = LayerMask.NameToLayer(n); if (l >= 0) mask &= ~(1 << l); }
        }
        void LateUpdate()
        {
            if (quad == null) return;
            var o = transform.position + Vector3.up * 0.6f;
            if (Physics.Raycast(o, Vector3.down, out var hit, 6f, mask, QueryTriggerInteraction.Ignore))
            {
                float h = hit.distance - 0.6f; float k = Mathf.Clamp01(1f - h / 4f);   // 높이 뜰수록 흐리고 작게
                quad.gameObject.SetActive(k > 0.02f);
                quad.SetPositionAndRotation(hit.point + hit.normal * 0.015f, Quaternion.FromToRotation(Vector3.up, hit.normal));
                quad.localScale = Vector3.one * size * (0.6f + 0.4f * k);
            }
            else quad.gameObject.SetActive(false);
        }
        void OnDestroy() { if (quad != null) Destroy(quad.gameObject); }
        void OnDisable() { if (quad != null) quad.gameObject.SetActive(false); }
    }
}
