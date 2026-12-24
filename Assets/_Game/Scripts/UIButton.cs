using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MadBajaj
{
    /// <summary>Tap button with a squash animation; also exposes Held for driving controls.</summary>
    public class UIButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler, IPointerEnterHandler
    {
        public Action onClick;
        public Image face, lip, icon;
        public TextMeshProUGUI label;
        public bool hold;      // driving control: allow sliding a finger on and off
        public bool pulse;
        public bool Held { get; private set; }
        public bool Interactable = true;
        float scale = 1;

        public void SetColor(Color c)
        {
            face.color = c;
            if (lip) lip.color = Color.Lerp(c, Color.black, 0.42f);
        }

        public void OnPointerDown(PointerEventData e) => Held = Interactable;
        public void OnPointerUp(PointerEventData e) => Held = false;
        public void OnPointerExit(PointerEventData e) => Held = false;
        public void OnPointerEnter(PointerEventData e) { if (hold && e.eligibleForClick) Held = true; }
        public void OnPointerClick(PointerEventData e)
        {
            if (!Interactable || onClick == null) return;
            AudioManager.Play("Click", 0.7f);
            onClick();
        }
        void OnDisable() { Held = false; scale = 1; transform.localScale = Vector3.one; }
        void Update()
        {
            float want = Held ? 0.9f : 1f + (pulse ? 0.035f * Mathf.Sin(Time.unscaledTime * 5f) : 0);
            scale = Mathf.Lerp(scale, want, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 22f));
            if (!TryGetComponent<PopIn>(out _)) transform.localScale = Vector3.one * scale;
        }
    }
}
