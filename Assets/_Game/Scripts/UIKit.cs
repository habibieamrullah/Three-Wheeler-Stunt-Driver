using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MadBajaj
{
    /// <summary>Small helpers that build the game's UI in code with one consistent look.</summary>
    public static class UIKit
    {
        public static readonly Color Orange = Hex(0xFF8A1F), Yellow = Hex(0xFFD23F), Green = Hex(0x35C759), Red = Hex(0xF0443E),
            Blue = Hex(0x2E8BFF), Purple = Hex(0x8E5BFF), Navy = Hex(0x151B3D), Panel = Hex(0x232B5C), Cell = Hex(0x33407F), Grey = Hex(0x6B749C);

        public static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        public static Color Alpha(this Color c, float a) { c.a = a; return c; }

        public static RectTransform Canvas(string name, int order = 0)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 0.75f;
            if (!EventSystem.current) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var safe = Rect("Safe", (RectTransform)go.transform);
            Stretch(safe);
            Rect a = Screen.safeArea;
            if (Screen.width > 0 && Screen.height > 0)
            {
                safe.anchorMin = new Vector2(a.xMin / Screen.width, a.yMin / Screen.height);
                safe.anchorMax = new Vector2(a.xMax / Screen.width, a.yMax / Screen.height);
            }
            return safe;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform r, float pad = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.one * pad; r.offsetMax = Vector2.one * -pad;
            return r;
        }

        /// <summary>Anchors and pivots at the same normalised point.</summary>
        public static RectTransform Place(this RectTransform r, float ax, float ay, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay);
            r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
            return r;
        }

        public static Image Img(Transform parent, string sprite, Color color, bool raycast = false)
        {
            var i = Rect(sprite ?? "Fill", parent).gameObject.AddComponent<Image>();
            if (sprite != null) i.sprite = GameAssets.Sprite(sprite);
            i.color = color; i.raycastTarget = raycast;
            if (sprite == "round") { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.25f; }
            else i.preserveAspect = sprite != null && sprite != "fade";
            return i;
        }

        /// <summary>Rounded card with a darker lip at the bottom.</summary>
        public static Image Card(Transform parent, Color color, bool raycast = false)
        {
            var lip = Img(parent, "round", Color.Lerp(color, Color.black, 0.42f), raycast);
            var face = Img(lip.transform, "round", color);
            Stretch(face.rectTransform); face.rectTransform.offsetMin = new Vector2(0, 10);
            face.name = "Face";
            return lip;
        }

        public static TextMeshProUGUI Text(Transform parent, string s, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Rect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = GameAssets.I.font; t.text = s; t.fontSize = size; t.color = color; t.alignment = align;
            t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        public static UIButton Button(Transform parent, string label, string icon, Color color, Action onClick, float fontSize = 46)
        {
            var card = Card(parent, color, true);
            var b = card.gameObject.AddComponent<UIButton>();
            b.onClick = onClick; b.face = card.transform.GetChild(0).GetComponent<Image>(); b.lip = card;
            var content = Stretch(Rect("Content", b.face.transform));
            if (icon != null)
            {
                b.icon = Img(content, icon, Color.white);
                if (label == null) Stretch(b.icon.rectTransform, 22);
                else b.icon.rectTransform.Place(0, .5f, 24, 0, fontSize * 1.15f, fontSize * 1.15f);
            }
            if (label != null)
            {
                b.label = Text(content, label, fontSize, Color.white);
                Stretch(b.label.rectTransform);
                b.label.rectTransform.offsetMin = new Vector2(icon != null ? fontSize * 1.15f + 34 : 16, 0);
                b.label.rectTransform.offsetMax = new Vector2(-16, 0);
                b.label.enableAutoSizing = true; b.label.fontSizeMin = 18; b.label.fontSizeMax = fontSize;
            }
            return b;
        }

        public static RectTransform RT(this Component c) => (RectTransform)c.transform;

        /// <summary>Coin counter pill that follows the saved balance.</summary>
        public static CoinCounter CoinPill(Transform parent)
        {
            var p = Img(parent, "round", Navy.Alpha(0.8f));
            var c = Img(p.transform, "coin", Color.white); c.rectTransform.Place(0, .5f, -8, 0, 78, 78);
            var t = Text(p.transform, "0", 46, Yellow, TextAlignmentOptions.Right); Stretch(t.rectTransform); t.rectTransform.offsetMax = new Vector2(-26, 0);
            var cc = p.gameObject.AddComponent<CoinCounter>(); cc.text = t; cc.icon = c.rectTransform;
            return cc;
        }

        public static void Pop(Component c, float delay = 0) => c.gameObject.AddComponent<PopIn>().delay = delay;
    }
}
