using UnityEngine;

namespace MadBajaj
{
    /// <summary>Chase camera: follows travel direction (so flips stay readable), widens with speed, shakes on impacts.</summary>
    [RequireComponent(typeof(Camera))]
    public class FollowCamera : MonoBehaviour
    {
        public float distance = 7.2f, height = 3.1f, lookHeight = 1.4f;
        public BajajController target;

        Camera cam;
        Vector3 dir = Vector3.forward, up = Vector3.up, lag;
        float shake, orbit, dist;
        public bool Orbit { get; set; }

        void Awake() { cam = GetComponent<Camera>(); dist = distance; }

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        public void Snap()
        {
            dir = Vector3.ProjectOnPlane(target.transform.forward, Vector3.up).normalized;
            up = Vector3.up; orbit = 0; Orbit = false; lag = Vector3.zero;
            Place(1f);
        }

        void LateUpdate()
        {
            if (!target || Time.deltaTime <= 0) return;
            Place(Mathf.Min(Time.deltaTime, 0.05f));
        }

        void Place(float dt)
        {
            Transform t = target.transform;
            Vector3 vel = target.Body.linearVelocity;
            Vector3 wantUp = target.Grounded ? Vector3.Slerp(Vector3.up, target.GroundNormal, target.GroundNormal.y < 0.7f ? 1f : 0.35f) : Vector3.up;
            Vector3 wantDir = target.Grounded ? t.forward : (vel.sqrMagnitude > 9 ? vel.normalized : dir);
            if (!target.Grounded) { wantDir.y *= 0.45f; wantDir.Normalize(); }
            bool steep = wantUp.y < 0.75f;
            if (Vector3.Dot(wantDir, dir) < -0.98f) wantDir += t.right * 0.1f;
            dir = Vector3.Slerp(dir, wantDir, 1 - Mathf.Exp(-dt * (steep ? 11f : 5.5f))).normalized;
            up = Vector3.Slerp(up, wantUp, 1 - Mathf.Exp(-dt * (steep ? 10f : 4f))).normalized;

            float speed01 = Mathf.Clamp01(vel.magnitude / 38f);
            dist = Mathf.Lerp(dist, distance + speed01 * 1.6f + (target.NitroActive ? 1.1f : 0) + (target.Grounded ? 0 : 1.6f), dt * 4f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 58f + speed01 * 20f + (target.NitroActive ? 7f : 0), dt * 5f);

            Vector3 d = dir;
            if (Orbit) { orbit += dt * 38f; d = Quaternion.AngleAxis(orbit, Vector3.up) * dir; }
            Vector3 focus = t.position + up * lookHeight;
            Vector3 pos = focus - d * dist + up * (height - lookHeight);

            // Don't let scenery sit between the camera and the player.
            if (Physics.SphereCast(focus, 0.35f, pos - focus, out var hit, (pos - focus).magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.rigidbody == null)
                pos = focus + (pos - focus).normalized * Mathf.Max(hit.distance, 2.5f);

            shake = Mathf.MoveTowards(shake, 0, dt * 1.6f);
            float n = Time.time * 24f;
            Vector3 jitter = new Vector3(Mathf.PerlinNoise(n, 0) - .5f, Mathf.PerlinNoise(0, n) - .5f, 0) * (shake * shake * 2.2f + (target.NitroActive ? 0.05f : 0));
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(focus + d * 5f - pos, up);
            transform.position += transform.rotation * jitter;
        }
    }
}
