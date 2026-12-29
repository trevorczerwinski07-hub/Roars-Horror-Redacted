using System.Collections.Generic;
using UnityEngine;

namespace Roarilla
{
    /// <summary>A map of the floor underground, cut into small squares, with where she can crawl. Made by the mall builder.</summary>
    [System.Serializable]
    public class NavMap
    {
        public Vector3 origin; public float cell = .25f; public int wide, deep;
        /// <summary>0 = blocked, otherwise floor height above origin in steps of Rise.</summary>
        [HideInInspector] public byte[] floor;
        /// <summary>What blocks the view at head height: 1 = something solid between this square and the next along x, 2 = along z.</summary>
        [HideInInspector] public byte[] walls;
        /// <summary>Her beat: points down the middle of the passage behind the screens, in order.</summary>
        public Vector3[] route;
        public const float Rise = .0125f; const int Climb = 37;

        public int At(Vector3 p) { int x = (int)((p.x - origin.x) / cell), z = (int)((p.z - origin.z) / cell); return p.x < origin.x || p.z < origin.z || x >= wide || z >= deep ? -1 : z * wide + x; }
        public Vector3 Point(int i) { return new Vector3(origin.x + (i % wide + .5f) * cell, origin.y + floor[i] * Rise, origin.z + (i / wide + .5f) * cell); }
        public bool Open(int i) { return i >= 0 && floor[i] != 0; }
        /// <summary>Can she step from one square to the one beside it?</summary>
        public bool Joined(int a, int b) { return floor[b] != 0 && Mathf.Abs(floor[a] - floor[b]) <= Climb; }

        /// <summary>Floor height, blended between squares so she doesn't jolt.</summary>
        public float Height(Vector3 p, float other)
        {
            float fx = (p.x - origin.x) / cell - .5f, fz = (p.z - origin.z) / cell - .5f; int x = Mathf.FloorToInt(fx), z = Mathf.FloorToInt(fz); fx -= x; fz -= z; float sum = 0, all = 0;
            for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { int cx = x + i, cz = z + j; if (cx < 0 || cz < 0 || cx >= wide || cz >= deep) continue; int f = floor[cz * wide + cx]; if (f == 0) continue; float w = (i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fz : fz) + 1e-4f; sum += w * (origin.y + f * Rise); all += w; } return all > 0 ? sum / all : other;
        }
        /// <summary>The closest open square, or -1.</summary>
        public int Nearest(Vector3 p, float reach)
        {
            int cx = Mathf.FloorToInt((p.x - origin.x) / cell), cz = Mathf.FloorToInt((p.z - origin.z) / cell), r = Mathf.CeilToInt(reach / cell), best = -1; float bd = reach * reach; for (int ring = 0; ring <= r; ring++) { if (best >= 0 && ring * cell * ring * cell > bd * 2.1f) break; for (int z = cz - ring; z <= cz + ring; z++) for (int x = cx - ring; x <= cx + ring; x++) { if (Mathf.Abs(x - cx) != ring && Mathf.Abs(z - cz) != ring) continue; if (x < 0 || z < 0 || x >= wide || z >= deep || floor[z * wide + x] == 0) continue; Vector3 d = Point(z * wide + x) - p; float q = d.x * d.x + d.z * d.z + Mathf.Max(0, Mathf.Abs(d.y) - 1.2f) * 4; if (q < bd) { bd = q; best = z * wide + x; } } } return best;
        }
        /// <summary>Can somebody at a see somebody at b? Only real walls and tall things count, not clutter you can look over.</summary>
        public bool Sees(Vector3 a, Vector3 b)
        {
            if (walls == null || walls.Length != wide * deep) return Clear(a, b); float ax = (a.x - origin.x) / cell - .5f, az = (a.z - origin.z) / cell - .5f, bx = (b.x - origin.x) / cell - .5f, bz = (b.z - origin.z) / cell - .5f; int x = Mathf.RoundToInt(ax), z = Mathf.RoundToInt(az), n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(bz - az)) * 4));
            for (int i = 1; i <= n; i++) { float t = i / (float)n; int nx = Mathf.RoundToInt(ax + (bx - ax) * t), nz = Mathf.RoundToInt(az + (bz - az) * t); if (nx != x) { int k = Mathf.Min(x, nx); if (k < 0 || k >= wide || z < 0 || z >= deep || (walls[z * wide + k] & 1) != 0) return false; x = nx; } if (nz != z) { int k = Mathf.Min(z, nz); if (k < 0 || k >= deep || x < 0 || x >= wide || (walls[k * wide + x] & 2) != 0) return false; z = nz; } } return true;
        }
        /// <summary>Nothing in the way of crawling straight from a to b?</summary>
        public bool Clear(Vector3 a, Vector3 b)
        {
            int last = At(a); if (!Open(last)) return false; float dx = b.x - a.x, dz = b.z - a.z, l = Mathf.Sqrt(dx * dx + dz * dz); int n = Mathf.Max(1, Mathf.CeilToInt(l / (cell * .4f))); for (int i = 1; i <= n; i++) { int c = At(new Vector3(a.x + dx * i / n, 0, a.z + dz * i / n)); if (c == last) continue; if (!Open(c) || !Joined(last, c)) return false; last = c; } return true;
        }
    }

    /// <summary>Finds the way across a NavMap a little at a time, so it never holds up a frame.</summary>
    public class NavPath
    {
        readonly NavMap map; readonly float[] cost; readonly int[] came, seen; readonly List<int> heap = new List<int>(); readonly List<float> rank = new List<float>(); int run, goal; public bool Busy { get; private set; } public bool Found { get; private set; }
        public readonly List<Vector3> points = new List<Vector3>();
        public NavPath(NavMap m) { map = m; cost = new float[m.floor.Length]; came = new int[m.floor.Length]; seen = new int[m.floor.Length]; }

        public void Begin(int from, int to) { run++; heap.Clear(); rank.Clear(); Found = false; goal = to; Busy = from >= 0 && to >= 0; if (!Busy) return; seen[from] = run; cost[from] = 0; came[from] = -1; Push(from, Guess(from)); }
        float Guess(int a) { float x = Mathf.Abs(a % map.wide - goal % map.wide), z = Mathf.Abs(a / map.wide - goal / map.wide); return Mathf.Max(x, z) + .414f * Mathf.Min(x, z); }

        /// <summary>Looks at up to this many squares. True when it has finished.</summary>
        public bool Work(int budget)
        {
            while (Busy && budget-- > 0)
            {
                if (heap.Count == 0) { Busy = false; break; } float f; int a = Pop(out f); if (a == goal) { Busy = false; Found = true; points.Clear(); for (int i = a; i >= 0; i = came[i]) points.Add(map.Point(i)); points.Reverse(); break; } if (f > cost[a] + Guess(a) + .001f) continue; int x = a % map.wide, z = a / map.wide;
                for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                    { if (i == 0 && j == 0 || x + i < 0 || z + j < 0 || x + i >= map.wide || z + j >= map.deep) continue; int b = a + j * map.wide + i; if (!map.Joined(a, b)) continue; if (i != 0 && j != 0 && (!map.Joined(a, a + i) || !map.Joined(a, a + j * map.wide))) continue; float c = cost[a] + (i != 0 && j != 0 ? 1.414f : 1); if (seen[b] == run && c >= cost[b]) continue; seen[b] = run; cost[b] = c; came[b] = a; Push(b, c + Guess(b)); }
            }
            return !Busy;
        }
        void Push(int v, float r) { heap.Add(v); rank.Add(r); int i = heap.Count - 1; while (i > 0) { int p = (i - 1) / 2; if (rank[p] <= rank[i]) break; Swap(i, p); i = p; } }
        int Pop(out float r) { int v = heap[0]; r = rank[0]; int n = heap.Count - 1; heap[0] = heap[n]; rank[0] = rank[n]; heap.RemoveAt(n); rank.RemoveAt(n); int i = 0; while (true) { int a = i * 2 + 1, b = a + 1, m = i; if (a < n && rank[a] < rank[m]) m = a; if (b < n && rank[b] < rank[m]) m = b; if (m == i) break; Swap(i, m); i = m; } return v; }
        void Swap(int a, int b) { int v = heap[a]; heap[a] = heap[b]; heap[b] = v; float r = rank[a]; rank[a] = rank[b]; rank[b] = r; }
    }
}
