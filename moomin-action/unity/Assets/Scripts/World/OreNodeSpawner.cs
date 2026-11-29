using System.Collections.Generic;
using UnityEngine;

namespace MoominAction
{
    /// <summary>
    /// 산·숲의 광석 바위(Resources/World/OreRock.fbx — 곰곰이 동굴과 같은 모양, MineRock 노역장 아님 · 맨손 4번 · 광석 1개 · 캐면 사라짐).
    /// 드물게: 시작할 때 자리(SpawnPoints peaks + nature, 4~10m 흩뜨림)마다 18% · 동시에 최대 MaxAlive 개.
    /// 줄면 RetrySeconds 마다 35% 확률로 플레이어에게서 30m 넘게 떨어진 빈 자리에 하나씩. GameManager 가 NavMesh 구운 뒤 붙임.
    /// </summary>
    public class OreNodeSpawner : MonoBehaviour
    {
        public const int MaxAlive = 6; public const float StartChance = 0.18f, RetrySeconds = 150f, RetryChance = 0.35f;
        readonly List<Vector3> spots = new(); readonly List<MineRock> alive = new(); GameObject prefab; float nextTry;

        public static void Ensure(GameManager gm)
        {
            if (gm == null || gm.GetComponent<OreNodeSpawner>() != null) return;
            var pf = Resources.Load<GameObject>("World/OreRock"); if (pf == null) { Debug.Log("[광석 바위] Resources/World/OreRock.fbx 없음 — blender/build_bear_cave.py"); return; }
            gm.gameObject.AddComponent<OreNodeSpawner>().prefab = pf;
        }
        void Start()
        {
            var peaks = new List<Vector3>(); var nature = new List<Vector3>(); NatureSpawner.ReadPoints(peaks, nature);
            spots.AddRange(peaks); spots.AddRange(nature);
            foreach (var s in spots) if (alive.Count < MaxAlive && Random.value < StartChance) Spawn(s);
            nextTry = Time.time + RetrySeconds;
        }
        void Update()
        {
            if (UIState.Paused || Time.time < nextTry || spots.Count == 0) return;
            nextTry = Time.time + RetrySeconds; alive.RemoveAll(r => r == null);
            if (alive.Count >= MaxAlive || Random.value > RetryChance) return;
            var p = GameObject.FindGameObjectWithTag("Player");
            for (int k = 0; k < 6; k++)
            {
                var s = spots[Random.Range(0, spots.Count)];
                if (p != null && Vector3.Distance(p.transform.position, s) < 30f) continue;
                bool taken = false; foreach (var r in alive) if (r != null && Vector3.Distance(r.transform.position, s) < 15f) { taken = true; break; }
                if (!taken) { Spawn(s); return; }
            }
        }
        void Spawn(Vector3 s)
        {
            float a = Random.value * Mathf.PI * 2f, r = Random.Range(4f, 10f);
            if (!NatureSpawner.Walkable(s + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r, out var at)) return;
            if (BearCave.Inside(at) || CastleInterior.Inside(at)) return;
            var m = BearCave.MakeOreRock(prefab, at - Vector3.up * 0.1f, transform); m.hitsNeeded = 4; m.oneShot = true;
            m.OnBroken += x => alive.Remove(x); alive.Add(m);
        }
    }
}
