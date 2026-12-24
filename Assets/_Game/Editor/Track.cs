using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace MadBajaj.EditorTools
{
    /// <summary>
    /// "Turtle" that lays road: every call extends the track from where the last one ended.
    /// Placement calls (Coins, Hammer, ...) act on the segment laid just before them; frac is 0..1 along it.
    /// The road is emitted as editable ProBuilder meshes.
    /// </summary>
    public class Track
    {
        public struct P { public Vector3 pos; public Quaternion rot; public float w; public bool rail; }
        public const float Gravity = 22f;

        readonly List<List<P>> pieces = new List<List<P>>();
        public readonly List<Vector3> path = new List<Vector3>();
        public readonly List<GameManager.Hint> hints = new List<GameManager.Hint>();
        public readonly List<string> log = new List<string>();
        List<P> cur = new List<P>();
        List<P> last = new List<P>();
        bool lastIsGap;
        Vector3 pos; float yaw, half = 4.5f; bool rail;
        readonly Transform root, props;
        readonly Kit kit;
        public Transform coinRoot;
        public Vector3 EndPos => pos; public Quaternion EndRot => Quaternion.Euler(0, yaw, 0);
        public float Length { get; private set; }

        public Track(Transform root, Transform props, Transform coinRoot, Kit kit)
        {
            this.root = root; this.props = props; this.coinRoot = coinRoot; this.kit = kit;
            Push(Quaternion.identity);
        }

        // ---- laying road ---------------------------------------------------
        void AddPath(Vector3 p)
        {
            if (path.Count > 0) Length += Vector3.Distance(path[path.Count - 1], p);
            path.Add(p);
        }

        void Push(Quaternion rot)
        {
            var p = new P { pos = pos, rot = rot, w = half, rail = rail };
            cur.Add(p); last.Add(p); AddPath(pos);
        }

        void Begin()
        {
            lastIsGap = false; last = new List<P>();
            if (cur.Count > 0) last.Add(cur[cur.Count - 1]);
        }

        Vector3 Fwd => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

        public Track W(float width) { half = width / 2; return this; }
        public Track Rail(bool on = true) { rail = on; return this; }

        public Track S(float len)
        {
            Begin(); int n = Mathf.Max(1, Mathf.RoundToInt(len / 4f));
            for (int i = 0; i < n; i++) { pos += Fwd * (len / n); Push(Quaternion.Euler(0, yaw, 0)); }
            return this;
        }

        /// <summary>Positive degrees turn right. Banks into the corner; dy climbs or drops along the way.</summary>
        public Track Turn(float deg, float radius, float bank = 10, float dy = 0)
        {
            Begin(); float arc = Mathf.Abs(deg) * Mathf.Deg2Rad * radius; int n = Mathf.Max(4, Mathf.RoundToInt(arc / 3.5f));
            float y0 = pos.y;
            for (int i = 1; i <= n; i++)
            {
                float step = deg / n; yaw += step / 2; pos += Fwd * (arc / n); yaw += step / 2;
                float t = (float)i / n; pos.y = y0 + dy * Mathf.SmoothStep(0, 1, t);
                float slope = dy * 6 * t * (1 - t) / arc;
                float b = Mathf.Clamp01(Mathf.Min(t, 1 - t) * 4f) * bank * -Mathf.Sign(deg);
                Push(Quaternion.Euler(-Mathf.Atan(slope) * Mathf.Rad2Deg, yaw, b));
            }
            return this;
        }

        public Track Slope(float len, float dy)
        {
            Begin(); int n = Mathf.Max(4, Mathf.RoundToInt(len / 3f)); float y0 = pos.y;
            for (int i = 1; i <= n; i++)
            {
                float t = (float)i / n; pos += Fwd * (len / n); pos.y = y0 + dy * Mathf.SmoothStep(0, 1, t);
                Push(Quaternion.Euler(-Mathf.Atan(dy * 6 * t * (1 - t) / len) * Mathf.Rad2Deg, yaw, 0));
            }
            return this;
        }

        public Track Bumps(int count, float len, float h)
        {
            Begin(); int n = Mathf.RoundToInt(count * 10); float y0 = pos.y;
            for (int i = 1; i <= n; i++)
            {
                float t = (float)i / n, a = t * count * Mathf.PI * 2; pos += Fwd * (len / n);
                pos.y = y0 + h * .5f * (1 - Mathf.Cos(a));
                float d = h * .5f * Mathf.Sin(a) * count * Mathf.PI * 2 / len;
                Push(Quaternion.Euler(-Mathf.Atan(d) * Mathf.Rad2Deg, yaw, 0));
            }
            return this;
        }

        /// <summary>Take-off ramp curving up to the given angle, followed by a gap. dy is the landing height relative to the lip.</summary>
        public Track Jump(float rampLen, float angle, float gap, float dy = -1.5f)
        {
            Begin(); const int n = 8; float a = 0;
            for (int i = 1; i <= n; i++)
            {
                float next = angle * i / n, mid = (a + next) / 2 * Mathf.Deg2Rad; a = next;
                pos += (Fwd * Mathf.Cos(mid) + Vector3.up * Mathf.Sin(mid)) * (rampLen / n);
                Push(Quaternion.Euler(-a, yaw, 0));
            }
            return GapFrom(angle, gap, dy);
        }

        /// <summary>Plain hole in the road.</summary>
        public Track Gap(float gap, float dy = -1f) => GapFrom(0, gap, dy);

        Track GapFrom(float angle, float gap, float dy)
        {
            float th = angle * Mathf.Deg2Rad, x = gap + 7f;
            float drop = x * Mathf.Tan(th) - dy; if (drop < .3f) drop = .3f;
            float v = Mathf.Sqrt(Gravity * x * x / (2 * Mathf.Cos(th) * Mathf.Cos(th) * drop));
            float mx = gap + 1f, md = Mathf.Max(.2f, mx * Mathf.Tan(th) - dy);
            float vmin = Mathf.Sqrt(Gravity * mx * mx / (2 * Mathf.Cos(th) * Mathf.Cos(th) * md));
            log.Add($"jump at {Length:0}m gap {gap} angle {angle}: needs {vmin:0.0} m/s");
            Vector3 p0 = pos, f = Fwd;
            pieces.Add(cur); cur = new List<P>();
            last = new List<P>(); lastIsGap = true;
            for (int i = 0; i <= 12; i++)
            {
                float d = x * i / 12f, t = d / (v * Mathf.Cos(th));
                Vector3 q = p0 + f * d + Vector3.up * (v * Mathf.Sin(th) * t - .5f * Gravity * t * t);
                last.Add(new P { pos = q, rot = Quaternion.Euler(0, yaw, 0), w = half });
                if (i > 0 && d < gap - 1) AddPath(q);
            }
            pos = p0 + f * gap + Vector3.up * dy;
            var keep = last; last = new List<P>(); Push(Quaternion.Euler(0, yaw, 0)); last = keep;
            return this;
        }

        /// <summary>Full vertical loop; the exit is shifted sideways so it clears the entry.</summary>
        public Track Loop(float radius = 9.5f, float shift = 11f)
        {
            Begin(); const int n = 36; Vector3 c = pos + Vector3.up * radius, f = Fwd, r = Quaternion.Euler(0, yaw, 0) * Vector3.right, start = pos;
            Vector3 At(float t)
            {
                float a = t * Mathf.PI * 2;
                return start + f * (Mathf.Sin(a) * radius + t * 3f) + Vector3.up * (radius - Mathf.Cos(a) * radius) + r * (shift * Mathf.SmoothStep(0, 1, t));
            }
            for (int i = 1; i <= n; i++)
            {
                float t = (float)i / n, a = t * Mathf.PI * 2; pos = At(t);
                Vector3 tan = (At(Mathf.Min(1, t + .004f)) - At(t - .004f)).normalized;
                Vector3 inward = Vector3.up * Mathf.Cos(a) - f * Mathf.Sin(a);
                if (i == n) { tan = f; inward = Vector3.up; }
                Push(Quaternion.LookRotation(tan, inward));
            }
            return this;
        }

        // ---- placing things on the last segment ----------------------------
        P At(float frac)
        {
            float k = Mathf.Clamp01(frac) * (last.Count - 1); int i = Mathf.Min((int)k, last.Count - 2); if (last.Count < 2) return last[0];
            P a = last[i], b = last[i + 1]; float t = k - i;
            return new P { pos = Vector3.Lerp(a.pos, b.pos, t), rot = Quaternion.Slerp(a.rot, b.rot, t), w = Mathf.Lerp(a.w, b.w, t) };
        }

        GameObject Put(GameObject prefab, float frac, float x, float y, Transform parent = null)
        {
            var p = At(frac); var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent ? parent : props);
            go.transform.SetPositionAndRotation(p.pos + p.rot * new Vector3(x, y, 0), p.rot);
            return go;
        }

        public Track Coins(int n, float x0 = 0, float x1 = float.NaN)
        {
            if (float.IsNaN(x1)) x1 = x0;
            for (int i = 0; i < n; i++)
            {
                float t = n == 1 ? .5f : Mathf.Lerp(lastIsGap ? .12f : .08f, lastIsGap ? .8f : .92f, (float)i / (n - 1));
                Put(kit.coin, t, Mathf.Lerp(x0, x1, (float)i / Mathf.Max(1, n - 1)), lastIsGap ? .9f : 1.1f, coinRoot);
            }
            return this;
        }

        /// <summary>Coins weaving left and right.</summary>
        public Track CoinWave(int n, float amp = 2.6f, float waves = 1)
        {
            for (int i = 0; i < n; i++) { float t = (i + .5f) / n; Put(kit.coin, t, Mathf.Sin(t * waves * Mathf.PI * 2) * amp, 1.1f, coinRoot); }
            return this;
        }

        public Track Boost(float speed = 36, float frac = .75f, float x = 0) { Put(kit.boost, frac, x, .03f).GetComponent<BoostPad>().speed = speed; return this; }
        public Track Ring(float frac = .42f) { Put(kit.ring, frac, 0, .9f); return this; }

        public Track Check()
        {
            var g = Put(kit.gate, .98f, 0, 0); float k = (At(.98f).w + .9f) / 5.4f;
            g.transform.localScale = new Vector3(k, 1, 1); return this;
        }

        public Track Hammer(float frac = .5f, float period = 3.2f, float phase = 0)
        {
            var g = Put(kit.hammer, frac, 0, 0); var m = g.GetComponentInChildren<Mover>(); m.period = period; m.phase = phase; return this;
        }

        public Track Sweeper(float frac = .5f, float speed = 95, float x = 0)
        {
            var g = Put(kit.sweeper, frac, x, 0); g.GetComponentInChildren<Mover>().amount = speed; return this;
        }

        public Track Piston(float frac = .5f, bool fromLeft = true, float period = 2.6f, float phase = 0)
        {
            var g = Put(kit.piston, frac, (At(frac).w + .8f) * (fromLeft ? -1 : 1), 0);
            if (!fromLeft) g.transform.rotation *= Quaternion.Euler(0, 180, 0);
            var m = g.GetComponentInChildren<Mover>(); m.period = period; m.phase = phase; return this;
        }

        public Track Crates(float frac = .5f, int columns = 3, int rows = 2, float x = 0)
        {
            for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++)
                Put((r + c) % 3 == 1 ? kit.barrel : kit.crate, frac, x + (c - (columns - 1) / 2f) * 1.35f, .05f + r * 1.22f);
            return this;
        }

        public Track Cones(float frac0, float frac1, int n, float x0, float x1)
        {
            for (int i = 0; i < n; i++) { float t = (float)i / Mathf.Max(1, n - 1); Put(kit.cone, Mathf.Lerp(frac0, frac1, t), Mathf.Lerp(x0, x1, t), .02f); }
            return this;
        }

        /// <summary>Gap bridged by sliding platforms.</summary>
        public Track Sliders(int count, float amp = 3.2f, float period = 4f, float hole = 2f, float size = 13f)
        {
            float total = hole + count * (size + hole); Vector3 p0 = pos; Vector3 f = Fwd; var rot = Quaternion.Euler(0, yaw, 0);
            Gap(total, -.45f * (count + 1));
            for (int i = 0; i < count; i++)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(kit.platform, props);
                float d = hole + i * (size + hole) + size / 2;
                g.transform.SetPositionAndRotation(p0 + f * d + Vector3.up * (-.45f * (i + 1) - .03f), rot);
                var m = g.GetComponent<Mover>(); m.amount = amp; m.period = period; m.phase = i * .5f;
                Flatten(p0, f, total);
                for (int c = -1; c <= 1; c++) CoinAt(p0 + f * (d + c * 3.5f) + Vector3.up * 1f, rot);
            }
            return this;
        }

        /// <summary>Row of tiles that fall after being touched.</summary>
        public Track Crumble(int count, float hole = 1.2f, float size = 6f)
        {
            float total = hole + count * (size + hole); Vector3 p0 = pos; Vector3 f = Fwd; var rot = Quaternion.Euler(0, yaw, 0);
            Gap(total, 0);
            for (int i = 0; i < count; i++)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(kit.crumble, props);
                float d = hole + i * (size + hole) + size / 2;
                g.transform.SetPositionAndRotation(p0 + f * d, rot);
                CoinAt(p0 + f * d + Vector3.up * 1.1f, rot);
            }
            Flatten(p0, f, total);
            return this;
        }

        void CoinAt(Vector3 p, Quaternion r)
        {
            var c = (GameObject)PrefabUtility.InstantiatePrefab(kit.coin, coinRoot); c.transform.SetPositionAndRotation(p, r);
        }

        /// <summary>A bridged gap is driven level, so drop the ballistic arc from the path.</summary>
        void Flatten(Vector3 p0, Vector3 f, float total)
        {
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 d = path[i] - p0; float a = Vector3.Dot(d, f);
                if (i > path.Count - 16 && a > .1f && a < total - .1f) path[i] = p0 + f * a;
            }
        }

        public Track Hint(string id, string en, float before = 0)
        {
            hints.Add(new GameManager.Hint { at = Mathf.Max(0, Length - before), id = id, en = en }); return this;
        }

        public void Finish()
        {
            S(20); Put(kit.finish, .5f, 0, 0).transform.localScale = new Vector3((half + .9f) / 5.4f, 1, 1);
            bool r = rail; rail = true; S(34); rail = r;
            pieces.Add(cur); cur = new List<P>();
        }

        // ---- meshing -------------------------------------------------------
        public void Build(Material[] mats)
        {
            int n = 0;
            foreach (var piece in pieces) if (piece.Count > 1) Mesh(piece, "Road " + ++n, mats);
        }

        static readonly int[] Smooth = { 0, 0, 1, 1, 1, 0, 0, 2, 3, 4 };

        void Mesh(List<P> s, string name, Material[] mats)
        {
            Vector3 origin = s[0].pos; var pts = new Vector3[s.Count][];
            for (int i = 0; i < s.Count; i++)
            {
                float w = s[i].w, h = s[i].rail ? .95f : .2f, o = w + .6f;
                Vector2[] c = { new(-o, h), new(-w, h), new(-w, 0), new(-.13f, 0), new(.13f, 0), new(w, 0), new(w, h), new(o, h), new(w * .75f, -1.2f), new(-w * .75f, -1.2f) };
                pts[i] = new Vector3[10];
                for (int k = 0; k < 10; k++) pts[i][k] = s[i].pos - origin + s[i].rot * new Vector3(c[k].x, c[k].y, 0);
            }
            var v = new List<Vector3>(); var faces = new List<Face>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int mat, int smooth)
            {
                int k = v.Count; if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-8f || Vector3.Cross(c - a, d - a).sqrMagnitude < 1e-8f) return;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                faces.Add(new Face(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }) { submeshIndex = mat, smoothingGroup = smooth });
            }
            for (int i = 0; i + 1 < s.Count; i++)
                for (int k = 0; k < 10; k++)
                {
                    int m = (k + 1) % 10, mat = k == 2 || k == 4 ? 0 : k == 3 ? (i % 3 == 1 ? 3 : 0) : k == 0 || k == 1 || k == 5 || k == 6 ? 1 + i % 2 : 4;
                    Quad(pts[i][k], pts[i + 1][k], pts[i + 1][m], pts[i][m], mat, Smooth[k]);
                }
            void Cap(Vector3[] c, bool flip)
            {
                void Q(int a, int b, int d, int e) { if (flip) Quad(c[e], c[d], c[b], c[a], 4, 0); else Quad(c[a], c[b], c[d], c[e], 4, 0); }
                Q(1, 2, 9, 0); Q(2, 5, 8, 9); Q(6, 7, 8, 5);
            }
            Cap(pts[0], false); Cap(pts[s.Count - 1], true);

            var pb = ProBuilderMesh.Create(v, faces);
            pb.gameObject.name = name;
            pb.transform.SetParent(root, false); pb.transform.position = origin;
            pb.GetComponent<MeshRenderer>().sharedMaterials = mats;
            pb.ToMesh(); pb.Refresh();
            var col = pb.gameObject.GetComponent<MeshCollider>(); if (!col) col = pb.gameObject.AddComponent<MeshCollider>();
            col.sharedMesh = pb.GetComponent<MeshFilter>().sharedMesh;
            var nn = col.sharedMesh.normals; var vv = col.sharedMesh.vertices; for (int i = 0; i < nn.Length; i++) if (!(nn[i].sqrMagnitude > .01f)) Debug.Log($"PROBE {name}: empty normal {i}/{nn.Length} at {vv[i]:F3}");
            col.sharedMaterial = kit.slick;
            GameObjectUtility.SetStaticEditorFlags(pb.gameObject, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>Support pillars down to the ground, skipping spots where another part of the road is underneath.</summary>
        public void Pillars(float ground)
        {
            int since = 0;
            foreach (var piece in pieces) for (int i = 1; i < piece.Count; i++)
            {
                if (++since < 8) continue;
                var p = piece[i]; if ((p.rot * Vector3.up).y < .93f) continue;
                bool blocked = false;
                foreach (var q in path)
                {
                    Vector3 d = q - p.pos; if (d.y > -3f) continue; d.y = 0; if (d.sqrMagnitude < 90) { blocked = true; break; }
                }
                if (blocked) continue;
                since = 0;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(kit.pillar, props);
                g.transform.position = new Vector3(p.pos.x, ground, p.pos.z); g.transform.rotation = Quaternion.Euler(0, p.rot.eulerAngles.y, 0);
                g.transform.localScale = new Vector3(1, p.pos.y - 1.1f - ground, 1);
            }
        }
    }
}
