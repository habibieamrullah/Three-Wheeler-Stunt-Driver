using TMPro;
using UnityEngine;

namespace MadBajaj
{
    /// <summary>Pops, holds, drifts up and fades.</summary>
    public class FloatText : MonoBehaviour
    {
        public float life = 1.3f; float t; TextMeshProUGUI text; Vector2 start;
        void Start() { text = GetComponent<TextMeshProUGUI>(); start = this.RT().anchoredPosition; transform.localScale = Vector3.zero; }
        void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.18f);
            transform.localScale = Vector3.one * (k < 1 ? k * 1.25f : Mathf.Lerp(1.25f, 1f, (t - 0.18f) / 0.12f));
            text.alpha = 1 - Mathf.Clamp01((t - life + 0.35f) / 0.35f);
            this.RT().anchoredPosition = start + Vector2.up * (t * 40f);
            if (t > life) Destroy(gameObject);
        }
    }
}
