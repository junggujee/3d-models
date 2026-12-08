using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 천상국 메인홀 벽화 4점(사용자 그림 Resources/World/Murals/mural_N — 레인보우 딸기 전설). 정문과 대계단 사이 양쪽 벽에 둘씩(사용자 지정).
    /// SkyKingdom.Start 가 Build — 메인홀 좌표(blender/build_sky_kingdom.py: 벽 x ±15, 정문 y 0, 대계단 y 20, 아래층 금 몰딩 판 y 4·16 z 3)를
    /// 표시 Mark_InExit(y 1.2)·Mark_HallCenter(y 20)로 Unity 좌표에 맞춰 세움 → 모델을 다시 내보내지 않아도 됨.
    /// 액자 = 금 테(성의 Sky_Gold 재질) + 그림 판(Sprites/Default — 실내 조명과 무관하게 선명). F = 전설 두루마리(UI/LegendScroll.PlayMural: 벽화 이름 · 설명 + 그 장).
    /// </summary>
    public class SkyMural : MonoBehaviour
    {
        // 메인홀 좌표(미터) — build_sky_kingdom.py 와 같게
        public const float WallX = 14.52f, Width = 4.4f, Height = 2.475f, CenterZ = 3.3f, MarkZ = 0.06f, ExitY = 1.2f, CenterY = 20f, Reach = 3.6f;
        static readonly (int side, float y)[] Spots = { (-1, 4f), (1, 4f), (-1, 16f), (1, 16f) };

        public int index; Transform player;

        public static void Build(SkyKingdom k)
        {
            Vector3 exit = k.Mark("Mark_InExit", Vector3.zero), center = k.Mark("Mark_HallCenter", Vector3.zero);
            Vector3 yDir = center - exit; yDir.y = 0; float len = yDir.magnitude;
            if (len < 1f) { Debug.Log("[천상국] 메인홀 표시가 없어 벽화를 세우지 않음"); return; }
            float scale = len / (CenterY - ExitY); yDir /= len;
            Vector3 xDir = Vector3.Cross(Vector3.up, yDir), origin = exit - yDir * ExitY * scale;
            var gold = FindMaterial(k.gameObject, "Sky_Gold");
            var root = new GameObject("SkyMurals").transform; root.SetParent(k.transform, true);
            for (int i = 0; i < RainbowLegend.Murals.Length && i < Spots.Length; i++)
            {
                var (side, y) = Spots[i];
                Vector3 at = origin + xDir * (side * WallX * scale) + yDir * (y * scale) + Vector3.up * ((CenterZ - MarkZ) * scale);
                var go = new GameObject("Mural_" + (i + 1)); go.transform.SetParent(root, true);
                go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(xDir * side, Vector3.up));   // +Z = 벽 쪽(쿼드 앞면은 -Z = 홀 쪽)
                go.transform.localScale = Vector3.one * scale;
                Make(go.transform, RainbowLegend.Murals[i].id, gold);
                go.AddComponent<SkyMural>().index = i;
            }
        }

        static void Make(Transform t, string id, Material gold)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); quad.name = "Painting"; Object.Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(t, false); quad.transform.localScale = new Vector3(Width, Height, 1f);
            var mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = Resources.Load<Texture2D>("World/Murals/" + id), color = new Color(.93f, .91f, .86f) };
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;
            float b = 0.16f, d = 0.14f;
            void Bar(Vector3 pos, Vector3 size)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.name = "Frame"; Object.Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(t, false); c.transform.localPosition = pos; c.transform.localScale = size;
                var r = c.GetComponent<MeshRenderer>(); if (gold != null) r.sharedMaterial = gold; else r.material.color = new Color(.85f, .66f, .3f);
            }
            Bar(new Vector3(0, Height / 2 + b / 2, 0.02f), new Vector3(Width + b * 2, b, d));
            Bar(new Vector3(0, -Height / 2 - b / 2, 0.02f), new Vector3(Width + b * 2, b, d));
            Bar(new Vector3(Width / 2 + b / 2, 0, 0.02f), new Vector3(b, Height, d));
            Bar(new Vector3(-Width / 2 - b / 2, 0, 0.02f), new Vector3(b, Height, d));
            Bar(new Vector3(0, -Height / 2 - b - 0.2f, 0.02f), new Vector3(1.3f, 0.26f, 0.08f));   // 아래 이름판
        }

        static Material FindMaterial(GameObject root, string name)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials) if (m != null && m.name.StartsWith(name) && !m.name.StartsWith(name + "Deep")) return m;
            return null;
        }

        void Update()
        {
            if (UIState.Paused || UI.LegendScroll.Showing) return;
            if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; player = p.transform; }
            Vector3 to = player.position - transform.position; float dy = to.y; to.y = 0;
            float d = to.magnitude;
            if (d < Reach && dy > -4.5f && dy < 0.5f && Vector3.Dot(to, -transform.forward) > 0f)
                Interaction.Offer(this, d, $"F   벽화 보기 — 「{RainbowLegend.Murals[index].title}」", () => UI.LegendScroll.PlayMural(index));
        }
    }
}
