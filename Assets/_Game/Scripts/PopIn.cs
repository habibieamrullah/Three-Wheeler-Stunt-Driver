using UnityEngine;

namespace MadBajaj
{
    /// <summary>Overshooting scale-in that removes itself; works while the game is paused.</summary>
    public class PopIn : MonoBehaviour
    {
        public float delay; public string sound;
        float t;
        void Start() { transform.localScale = Vector3.zero; }
        void Update()
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float k = Mathf.Clamp01((t - delay) / 0.32f);
            if (k > 0 && sound != null) { AudioManager.Play(sound, .7f); sound = null; }
            float s = k - 1; // back-out easing
            transform.localScale = Vector3.one * (k <= 0 ? 0 : 1 + 2.70158f * s * s * s + 1.70158f * s * s);
            if (k >= 1) { transform.localScale = Vector3.one; Destroy(this); }
        }
    }
}
