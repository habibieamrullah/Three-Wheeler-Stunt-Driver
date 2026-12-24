using UnityEngine;

namespace MadBajaj
{
    /// <summary>Kinematic motion for every moving hazard: swinging hammers, sweepers, sliding platforms and pistons.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Mover : MonoBehaviour
    {
        public enum Kind { Slide, Swing, Spin, Piston }
        public Kind kind;
        public Vector3 axis = Vector3.right; // local: travel direction, or rotation axis
        public float amount = 5f;            // metres, or degrees (Spin: degrees per second)
        public float period = 3f;
        public float phase;

        Rigidbody body; Vector3 pos; Quaternion rot; float clock;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true; body.interpolation = RigidbodyInterpolation.Interpolate;
            pos = transform.position; rot = transform.rotation; clock = phase * period;
        }

        void FixedUpdate()
        {
            clock += Time.fixedDeltaTime;
            float t = clock / period * Mathf.PI * 2f;
            switch (kind)
            {
                case Kind.Slide: body.MovePosition(pos + rot * axis * (Mathf.Sin(t) * amount)); break;
                case Kind.Piston:
                    float k = Mathf.Repeat(clock / period, 1f); // wait, punch out, retract slowly
                    float e = k < .5f ? 0 : k < .58f ? (k - .5f) / .08f : k < .7f ? 1 : 1 - (k - .7f) / .3f;
                    body.MovePosition(pos + rot * axis * (e * amount)); break;
                case Kind.Swing: body.MoveRotation(rot * Quaternion.AngleAxis(Mathf.Sin(t) * amount, axis)); break;
                case Kind.Spin: body.MoveRotation(rot * Quaternion.AngleAxis(clock * amount, axis)); break;
            }
        }
    }
}
