using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DriveGame
{
    /// <summary>Small uGUI construction kit used by the scene builders (edit time) and for runtime pop-ups.</summary>
    public static class UIKit
    {
        public static readonly Color Card = new Color(0.08f, 0.10f, 0.15f, 0.92f);
        public static readonly Color CardLight = new Color(0.15f, 0.18f, 0.25f, 0.96f);
        public static readonly Color Accent = new Color(1f, 0.62f, 0.12f);
        public static readonly Color Green = new Color(0.16f, 0.74f, 0.43f);
        public static readonly Color Red = new Color(0.90f, 0.24f, 0.27f);
        public static readonly Color Blue = new Color(0.22f, 0.52f, 0.98f);
        public static readonly Color Purple = new Color(0.55f, 0.36f, 0.92f);
        public static readonly Color Teal = new Color(0.10f, 0.66f, 0.70f);
        public static readonly Color Gold = new Color(1f, 0.83f, 0.25f);
        public static readonly Color Dim = new Color(0.72f, 0.78f, 0.86f);
        public static readonly Color Locked = new Color(0.07f, 0.08f, 0.11f, 0.80f);
        public static readonly Color Shade = new Color(0.02f, 0.03f, 0.06f, 0.62f);

        public static DGAssets A;   // set by the builders (or falls back to Resources)
        static DGAssets Assets { get { return A != null ? A : DGAssets.I; } }

        static Font font;
        public static Font Font { get { if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return font; } }

        public static Vector2 TL { get { return new Vector2(0, 1); } }
        public static Vector2 TC { get { return new Vector2(0.5f, 1); } }
        public static Vector2 TR { get { return new Vector2(1, 1); } }
        public static Vector2 ML { get { return new Vector2(0, 0.5f); } }
        public static Vector2 MC { get { return new Vector2(0.5f, 0.5f); } }
        public static Vector2 MR { get { return new Vector2(1, 0.5f); } }
        public static Vector2 BL { get { return new Vector2(0, 0); } }
        public static Vector2 BC { get { return new Vector2(0.5f, 0); } }
        public static Vector2 BR { get { return new Vector2(1, 0); } }

        public static Canvas MakeCanvas(Transform parent, string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            s.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = 5; // UI
            return (RectTransform)go.transform;
        }

        /// <summary>Anchors and pivots at 'anchor', then positions (pos is the offset from the anchor).</summary>
        public static RectTransform Set(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Set(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Fill(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
            return rt;
        }

        public static Image Img(Transform parent, string name, Sprite sprite, Color color, bool sliced = false, bool raycast = false)
        {
            var rt = Node(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sliced && sprite != null) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; }
            else img.preserveAspect = true;
            return img;
        }

        public static Image Panel(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size, bool raycast = false)
        {
            var img = Img(parent, name, Assets != null ? Assets.round : null, color, true, raycast);
            Set(img.rectTransform, anchor, pos, size);
            return img;
        }

        public static Text Txt(Transform parent, string name, string text, int size, Color color, TextAnchor align, bool outline = true)
        {
            var rt = Node(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Shadow>();
                o.effectColor = new Color(0f, 0f, 0f, 0.55f);
                o.effectDistance = new Vector2(2f, -3f);
            }
            return t;
        }

        public static Text Txt(Transform parent, string name, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 boxSize, bool outline = true)
        {
            var t = Txt(parent, name, text, size, color, align, outline);
            Set(t.rectTransform, anchor, pos, boxSize);
            return t;
        }

        /// <summary>Rounded button with an optional icon and label.</summary>
        public static Button Btn(Transform parent, string name, string label, Color bg, Vector2 anchor, Vector2 pos, Vector2 size, Sprite icon = null, int fontSize = 40)
        {
            var img = Img(parent, name, Assets != null ? Assets.round : null, bg, true, true);
            Set(img.rectTransform, anchor, pos, size);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
            cb.fadeDuration = 0.06f;
            b.colors = cb;
            var nav = b.navigation; nav.mode = Navigation.Mode.Automatic; b.navigation = nav;
            img.gameObject.AddComponent<UIPress>();

            bool hasLabel = !string.IsNullOrEmpty(label);
            if (icon != null)
            {
                var ic = Img(img.transform, "Icon", icon, Color.white);
                float s = Mathf.Min(size.y * 0.62f, size.x * 0.62f);
                if (hasLabel) Set(ic.rectTransform, ML, new Vector2(size.y * 0.22f, 0f), new Vector2(s, s));
                else Set(ic.rectTransform, MC, Vector2.zero, new Vector2(s, s));
            }
            if (hasLabel)
            {
                var t = Txt(img.transform, "Label", label, fontSize, Color.white, TextAnchor.MiddleCenter);
                Fill(t.rectTransform);
                if (icon != null) t.rectTransform.offsetMin = new Vector2(size.y * 0.75f, 0f);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            return b;
        }

        public static Button IconBtn(Transform parent, string name, Sprite icon, Color bg, Vector2 anchor, Vector2 pos, float size)
        {
            return Btn(parent, name, null, bg, anchor, pos, new Vector2(size, size), icon);
        }

        /// <summary>Buttons used while driving must never take keyboard focus.</summary>
        public static Button NoFocus(Button b)
        {
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            return b;
        }

        public static void SetLabel(Button b, string text)
        {
            var t = b.transform.Find("Label");
            if (t != null) t.GetComponent<Text>().text = text;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }
    }

}
