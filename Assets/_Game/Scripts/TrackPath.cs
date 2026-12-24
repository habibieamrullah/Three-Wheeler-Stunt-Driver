using UnityEngine;

namespace MadBajaj
{
    /// <summary>Centre line of the track: progress, fall detection, respawn heading and the test driver use it.</summary>
    public class TrackPath : MonoBehaviour
    {
        public Vector3[] points;
        public float[] distance;
        public float Length => distance[distance.Length - 1];

        /// <summary>Nearest index, searched in a window around the last one so loops and crossings can't confuse it.</summary>
        public int Nearest(Vector3 p, int from, int back = 6, int ahead = 14)
        {
            int best = from; float bd = float.MaxValue;
            for (int i = Mathf.Max(0, from - back); i <= Mathf.Min(points.Length - 1, from + ahead); i++)
            {
                float d = (points[i] - p).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        public int NearestGlobal(Vector3 p) => Nearest(p, 0, 0, points.Length);

        public Vector3 At(float dist)
        {
            int lo = 0, hi = distance.Length - 1;
            if (dist <= 0) return points[0];
            if (dist >= distance[hi]) return points[hi];
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (distance[m] <= dist) lo = m; else hi = m; }
            return Vector3.Lerp(points[lo], points[hi], (dist - distance[lo]) / Mathf.Max(0.001f, distance[hi] - distance[lo]));
        }

        /// <summary>Lowest track height from just behind the index to a bit ahead of it.</summary>
        public float FloorAround(int i, float ahead = 60f)
        {
            float y = points[i].y, end = distance[i] + ahead;
            for (int k = Mathf.Max(0, i - 3); k < points.Length && distance[k] < end; k++) y = Mathf.Min(y, points[k].y);
            return y;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (points == null) return;
            Gizmos.color = Color.yellow;
            for (int i = 1; i < points.Length; i++) Gizmos.DrawLine(points[i - 1] + Vector3.up, points[i] + Vector3.up);
        }
#endif
    }
}
