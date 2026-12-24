using System;
using UnityEngine;

namespace MadBajaj
{
    /// <summary>
    /// Arcade three-wheeler: raycast suspension on 3 wheels, direct yaw steering, sideways grip,
    /// and in the air either self-levelling or player-driven flips.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class BajajController : MonoBehaviour
    {
        [Header("Set by the prefab builder")]
        public Transform[] wheelMounts;   // 0 = front, 1 = rear left, 2 = rear right
        public float wheelRadius = 0.3f;

        [Header("Speed (m/s)")]
        public float maxSpeed = 26f;
        public float acceleration = 15f;
        public float reverseSpeed = 8f;
        public float brakeForce = 34f;

        [Header("Handling")]
        public float turnRateSlow = 2.4f;
        public float turnRateFast = 1.45f;
        public float grip = 9f;

        [Header("Air")]
        public float flipSpeed = 6.6f;
        public float airSteer = 0.55f;

        [Header("Nitro")]
        public float nitroPower = 17f;
        public float nitroDuration = 2.4f;

        const float SuspensionTravel = 0.32f;
        const float Spring = 170f;
        const float Damper = 15f;

        // --- input, written by the player HUD or the test driver
        [NonSerialized] public float Throttle, Steer;
        [NonSerialized] public bool Stunt, NitroHeld;
        [NonSerialized] public bool InputEnabled;
        /// <summary>Brake to a stop on its own (after the finish line).</summary>
        [NonSerialized] public bool Parking;

        // --- state
        public Rigidbody Body { get; private set; }
        public bool Grounded { get; private set; }
        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public float ForwardSpeed { get; private set; }
        public float SideSpeed { get; private set; }
        public float AirTime { get; private set; }
        public float NitroFuel { get; private set; } = 0.5f;
        public bool NitroActive { get; private set; }
        public float PitchTurned { get; private set; }
        public float RollTurned { get; private set; }
        public readonly float[] WheelDrop = new float[3];

        public event Action<float, float, float, float> Landed; // air time, pitch degrees, roll degrees, impact speed
        public event Action Flipped;                            // stuck on roof
        public event Action Boosted;

        float boostTime, boostSpeed, roofTime;
        bool nitroLatch;
        static readonly RaycastHit[] Hits = new RaycastHit[8];

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.mass = 400f;
            Body.linearDamping = 0f;
            Body.angularDamping = 0.6f;
            Body.maxAngularVelocity = 14f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.centerOfMass = new Vector3(0, 0.35f, 0);
            Body.inertiaTensor = new Vector3(420f, 460f, 360f);
            Body.inertiaTensorRotation = Quaternion.identity;
            maxSpeed *= 1f + 0.03f * Save.Upgrade(0);
            acceleration *= 1f + 0.06f * Save.Upgrade(0);
            grip *= 1f + 0.10f * Save.Upgrade(1);
            turnRateFast *= 1f + 0.05f * Save.Upgrade(1);
            nitroDuration *= 1f + 0.18f * Save.Upgrade(2);
        }

        public void AddNitro(float amount) => NitroFuel = Mathf.Clamp01(NitroFuel + amount);

        /// <summary>Speed pad: brings the vehicle to a known speed so the jump after it is always makeable.</summary>
        public void Boost(Vector3 direction, float speed)
        {
            boostTime = 1.6f; boostSpeed = speed;
            float along = Vector3.Dot(Body.linearVelocity, direction);
            if (along < speed) Body.linearVelocity += direction * (speed - along);
            AddNitro(0.12f);
            Boosted?.Invoke();
        }

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            Body.position = pos; Body.rotation = rot;
            transform.SetPositionAndRotation(pos, rot);
            Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero;
            AirTime = PitchTurned = RollTurned = boostTime = roofTime = 0;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float throttle = InputEnabled ? Throttle : 0f, steer = InputEnabled ? Mathf.Clamp(Steer, -1, 1) : 0f;
            bool wasGrounded = Grounded;
            float fallSpeed = -Vector3.Dot(Body.linearVelocity, GroundNormal);

            Suspension(out Vector3 groundVelocity);

            // Nitro drains as one burst until released or empty; needs a little fuel to ignite.
            boostTime -= dt;
            bool want = InputEnabled && NitroHeld;
            if (!want) nitroLatch = false;
            if (want && NitroFuel > 0.12f) nitroLatch = true;
            if (NitroFuel <= 0f) nitroLatch = false;
            NitroActive = nitroLatch;
            NitroFuel = Mathf.Clamp01(NitroFuel + (NitroActive ? -dt / nitroDuration : dt * 0.035f));

            if (Grounded)
            {
                if (!wasGrounded && AirTime > 0.25f)
                    Landed?.Invoke(AirTime, PitchTurned, RollTurned, Mathf.Max(0, fallSpeed));
                AirTime = PitchTurned = RollTurned = 0;
                Drive(throttle, steer, groundVelocity, dt);
            }
            else
            {
                AirTime += dt;
                Fly(steer, dt);
            }

            bool roof = Vector3.Dot(transform.up, Vector3.up) < 0.35f && !Grounded && touching;
            roofTime = roof ? roofTime + dt : 0;
            if (roofTime > 0.7f) { roofTime = 0; Flipped?.Invoke(); }
            touching = false;
        }

        bool touching;
        void OnCollisionStay(Collision c) => touching = true;

        void Suspension(out Vector3 groundVelocity)
        {
            groundVelocity = Vector3.zero;
            Vector3 normal = Vector3.zero, up = transform.up;
            int count = 0;
            const float lift = 0.6f;
            float reach = lift + SuspensionTravel + wheelRadius;
            for (int i = 0; i < 3; i++)
            {
                Vector3 mount = wheelMounts[i].position, origin = mount + up * lift;
                int n = Physics.RaycastNonAlloc(origin, -up, Hits, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float best = float.MaxValue; int bi = -1;
                for (int k = 0; k < n; k++)
                    if (Hits[k].rigidbody != Body && Hits[k].distance < best && Vector3.Dot(Hits[k].normal, up) > 0.35f) { best = Hits[k].distance; bi = k; }
                if (bi < 0) { WheelDrop[i] = Mathf.MoveTowards(WheelDrop[i], SuspensionTravel, Time.fixedDeltaTime * 2f); continue; }

                var hit = Hits[bi];
                float compression = Mathf.Clamp(reach - hit.distance, 0, 0.5f);
                Vector3 gv = hit.rigidbody ? hit.rigidbody.GetPointVelocity(hit.point) : Vector3.zero;
                float vel = Vector3.Dot(Body.GetPointVelocity(mount) - gv, up);
                float accel = Mathf.Max(0, compression * Spring - vel * Damper);
                Body.AddForceAtPosition(up * (accel * Body.mass), mount);
                WheelDrop[i] = SuspensionTravel - compression;
                normal += hit.normal; groundVelocity += gv; count++;
            }
            Grounded = count >= 1 && !(count == 1 && AirTime > 0.05f && Vector3.Dot(up, Vector3.up) < 0.4f);
            if (count > 0) { GroundNormal = normal.normalized; groundVelocity /= count; }
            else GroundNormal = Vector3.up;
        }

        void Drive(float throttle, float steer, Vector3 groundVelocity, float dt)
        {
            Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, GroundNormal).normalized;
            Vector3 right = Vector3.Cross(GroundNormal, fwd);
            Vector3 vel = Body.linearVelocity - groundVelocity;
            ForwardSpeed = Vector3.Dot(vel, fwd);
            SideSpeed = Vector3.Dot(vel, right);

            float top = maxSpeed;
            if (NitroActive) top *= 1.35f;
            if (boostTime > 0) top = Mathf.Max(top, boostSpeed);

            float a = 0;
            if (Parking) a = -Mathf.Clamp(ForwardSpeed * 6f, -20f, 48f);
            else if (throttle > 0.01f)
            {
                if (ForwardSpeed < top) a = throttle * acceleration * Mathf.Clamp01((top - ForwardSpeed) / (top * 0.35f) + 0.12f);
            }
            else if (throttle < -0.01f)
                a = ForwardSpeed > 0.5f ? -brakeForce : (ForwardSpeed > -reverseSpeed ? -acceleration * 0.7f : 0);
            else if (boostTime <= 0)
                a = -Mathf.Clamp(ForwardSpeed / Mathf.Max(dt, 0.001f), -3.5f, 3.5f);
            if (NitroActive && ForwardSpeed < top) a += nitroPower;
            if (ForwardSpeed > top) a -= (ForwardSpeed - top) * 2f;

            // Hold still on slopes when the player isn't driving.
            float side = Mathf.Clamp(-SideSpeed * grip, -55f, 55f);
            Body.AddForce(fwd * a + right * side, ForceMode.Acceleration);

            // Extra stick at speed: keeps wheels down over crests and through loops.
            float stick = Mathf.Clamp(Mathf.Abs(ForwardSpeed) * 0.45f, 0, 16f);
            Body.AddForce(-GroundNormal * stick, ForceMode.Acceleration);

            float speed01 = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / maxSpeed);
            float rate = steer * Mathf.Lerp(turnRateSlow, turnRateFast, speed01) * Mathf.Clamp(ForwardSpeed / 5f, -1f, 1f);

            // Yaw follows the stick; roll and pitch are pulled level with the road so it never tips in turns.
            Vector3 w = Body.angularVelocity;
            float yaw = Vector3.Dot(w, GroundNormal);
            Vector3 rest = w - GroundNormal * yaw;
            yaw = Mathf.MoveTowards(yaw, rate, 14f * dt);
            Vector3 level = Vector3.Cross(transform.up, GroundNormal);
            rest += (level * 55f - rest * 7f) * dt;
            Body.angularVelocity = rest + GroundNormal * yaw;
        }

        void Fly(float steer, float dt)
        {
            Vector3 w = Body.angularVelocity, vel = Body.linearVelocity;
            PitchTurned += Vector3.Dot(w, transform.right) * Mathf.Rad2Deg * dt;
            RollTurned += Vector3.Dot(w, transform.forward) * Mathf.Rad2Deg * dt;

            if (InputEnabled && Stunt && AirTime > 0.08f)
            {
                Vector3 target = Mathf.Abs(steer) > 0.3f
                    ? transform.forward * (-Mathf.Sign(steer) * flipSpeed)
                    : transform.right * -flipSpeed;
                Body.angularVelocity = Vector3.MoveTowards(w, target, 45f * dt);
            }
            else
            {
                Vector3 flat = Vector3.ProjectOnPlane(vel, Vector3.up);
                if (flat.sqrMagnitude > 4f)
                {
                    if (Mathf.Abs(steer) > 0.05f)
                    {
                        Quaternion q = Quaternion.AngleAxis(steer * airSteer * Mathf.Rad2Deg * dt, Vector3.up);
                        vel = q * vel; flat = q * flat;
                        Body.linearVelocity = vel;
                    }
                    float pitch = Mathf.Clamp(Mathf.Atan2(vel.y, flat.magnitude) * Mathf.Rad2Deg, -22f, 25f);
                    // Rolling backwards off a ledge must not spin the nose around.
                    if (Vector3.Dot(flat, transform.forward) < 0 && AirTime < 0.6f) flat = -flat;
                    Quaternion goal = Quaternion.LookRotation(flat) * Quaternion.Euler(-pitch * 0.7f, 0, 0);
                    Quaternion delta = goal * Quaternion.Inverse(Body.rotation);
                    if (delta.w < 0) delta = new Quaternion(-delta.x, -delta.y, -delta.z, -delta.w);
                    delta.ToAngleAxis(out float ang, out Vector3 axis);
                    if (float.IsNaN(axis.x) || float.IsInfinity(axis.x)) axis = Vector3.up;
                    Vector3 target = axis * Mathf.Clamp(ang * Mathf.Deg2Rad * 7f, 0, flipSpeed * 1.15f);
                    Body.angularVelocity = Vector3.MoveTowards(w, target, 38f * dt);
                }
            }
            if (NitroActive)
            {
                Vector3 dir = vel.sqrMagnitude > 1 ? Vector3.ProjectOnPlane(vel, Vector3.up).normalized : transform.forward;
                if (vel.magnitude < maxSpeed * 1.45f) Body.AddForce(dir * (nitroPower * 0.6f), ForceMode.Acceleration);
            }
        }
    }
}
