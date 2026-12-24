using UnityEngine;

namespace MadBajaj
{
    /// <summary>Everything cosmetic on the vehicle: paint, wheels, body sway, smoke, flames and engine sound.</summary>
    public class BajajVisual : MonoBehaviour
    {
        public Transform body;
        public Transform[] wheels;      // same order as the controller mounts
        public Renderer[] painted;
        public ParticleSystem[] smoke, flames;
        public TrailRenderer[] trails;
        public Light headLight;

        BajajController car;
        AudioSource engine, skid, nitro;
        Vector3[] wheelRest;
        float spin, steerAngle, squash, squashVel, sway, tilt;

        public void ApplySkin(int index)
        {
            var m = GameAssets.I.skins[Mathf.Clamp(index, 0, GameAssets.I.skins.Length - 1)];
            foreach (var r in painted)
            {
                var a = r.sharedMaterials;
                for (int i = 0; i < a.Length; i++) a[i] = m;
                r.sharedMaterials = a;
            }
        }

        void Awake()
        {
            car = GetComponent<BajajController>();
            wheelRest = new Vector3[wheels.Length];
            for (int i = 0; i < wheels.Length; i++) wheelRest[i] = wheels[i].localPosition;
            ApplySkin(Save.Skin);
            if (!car) return;
            engine = Source("AccelerationLow", 0.35f);
            skid = Source("Skid", 0);
            nitro = Source("NitroLoop", 0);
            car.Landed += (t, p, r, impact) => squashVel -= Mathf.Clamp(impact * 0.32f, 0.5f, 5f);
        }

        AudioSource Source(string clip, float vol)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = GameAssets.Clip(clip); s.loop = true; s.volume = vol; s.spatialBlend = 0; s.mute = !Save.Sfx;
            s.Play();
            return s;
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0) return;
            float speed = car ? car.ForwardSpeed : 0f, steer = car ? car.Steer : 0f;
            bool grounded = !car || car.Grounded;

            float radius = car ? car.wheelRadius : 0.3f;
            spin = Mathf.Repeat(spin + speed / radius * Mathf.Rad2Deg * dt, 360f);
            steerAngle = Mathf.Lerp(steerAngle, steer * 28f, dt * 12f);
            for (int i = 0; i < wheels.Length; i++)
            {
                Vector3 p = wheelRest[i];
                if (car) p.y -= Mathf.Clamp(car.WheelDrop[i] - 0.277f, -0.16f, 0.05f);
                wheels[i].localPosition = Vector3.Lerp(wheels[i].localPosition, p, dt * 20f);
                wheels[i].localRotation = Quaternion.Euler(0, i == 0 ? steerAngle : 0, 0) * Quaternion.Euler(spin, 0, 0);
            }

            // Squash and sway make the little three-wheeler feel bouncy without touching the physics.
            squashVel += (-squash * 260f - squashVel * 13f) * dt;
            squash = Mathf.Clamp(squash + squashVel * dt, -0.28f, 0.22f);
            float s01 = Mathf.Clamp01(Mathf.Abs(speed) / 26f);
            sway = Mathf.Lerp(sway, grounded ? steer * 7f * s01 : 0, dt * 7f);
            tilt = Mathf.Lerp(tilt, car && car.InputEnabled ? (car.NitroActive ? -7f : -car.Throttle * 2f) : 0, dt * 6f);
            body.localRotation = Quaternion.Euler(tilt, 0, sway);
            body.localScale = new Vector3(1 - squash * 0.5f, 1 + squash, 1 - squash * 0.5f);
            if (!car) return;

            bool drifting = grounded && (Mathf.Abs(car.SideSpeed) > 2.6f || (car.Throttle < 0 && speed > 6f));
            Emit(smoke, drifting || (grounded && car.Throttle > 0.1f && speed < 7f && car.InputEnabled));
            Emit(flames, car.NitroActive);
            foreach (var t in trails) t.emitting = car.NitroActive || speed > car.maxSpeed * 1.08f;

            engine.pitch = Mathf.Lerp(engine.pitch, 0.7f + s01 * 1.1f + (car.NitroActive ? 0.35f : 0) + (grounded ? 0 : 0.25f * Mathf.Max(0, car.Throttle)), dt * 8f);
            engine.volume = 0.2f + 0.16f * Mathf.Max(0, car.Throttle);
            skid.volume = Mathf.Lerp(skid.volume, drifting ? 0.3f : 0, dt * 10f);
            nitro.volume = Mathf.Lerp(nitro.volume, car.NitroActive ? 0.5f : 0, dt * 10f);
        }

        public void Mute() { if (engine) { engine.mute = skid.mute = nitro.mute = true; } }

        static void Emit(ParticleSystem[] list, bool on)
        {
            foreach (var p in list) { var e = p.emission; if (e.enabled != on) e.enabled = on; }
        }
    }
}
