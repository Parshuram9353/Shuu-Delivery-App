using System;
using UnityEngine;
using UnityEngine.UI;

namespace FoodDelivery.UI
{
    /// <summary>
    /// Runtime uGUI construction helpers shared by the mission HUD, minimap and
    /// garage screens. Everything the game draws beyond the M1 HUD is built here
    /// in code, so the scene needs no extra serialized UI references.
    /// </summary>
    public static class UIFactory
    {
        static Font font;
        public static readonly Color PanelDark = new Color(0.08f, 0.1f, 0.14f, 0.6f);
        public static readonly Color Accent = new Color(0.95f, 0.45f, 0.15f, 1f);
        public static readonly Color AccentAlt = new Color(0.15f, 0.55f, 0.3f, 1f);

        public static Font DefaultFont
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Canvas Canvas(string name, int sortingOrder)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static GameObject SafeRoot(Transform canvasTransform)
        {
            var go = Rect("SafeArea", canvasTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            go.AddComponent<SafeAreaFitter>();
            return go;
        }

        public static GameObject Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        public static void Stretch(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        public static GameObject Panel(string name, Transform parent, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            var go = Rect(name, parent, anchorMin, anchorMax, pivot, anchoredPos, size);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        public static GameObject FullOverlay(Transform parent, Color color)
        {
            var go = Panel("Overlay", parent, color, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(go.GetComponent<RectTransform>(), 0f, 0f);
            return go;
        }

        public static Text Label(string name, Transform parent, string text, int fontSize, Color color, TextAnchor alignment)
        {
            var go = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 40f));
            var t = go.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = alignment;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>Text sized/anchored in one call; pass anchors relative to parent.</summary>
        public static Text PlaceLabel(string name, Transform parent, string text, int fontSize, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 anchoredPos, Vector2 size, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var t = Label(name, parent, text, fontSize, color, alignment);
            var rt = t.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return t;
        }

        public static Button ButtonOf(string name, Transform parent, string label, Vector2 anchor, Vector2 pivot,
            Vector2 anchoredPos, Vector2 size, Action onClick, Color? bg = null, int fontSize = 30)
        {
            var go = Rect(name, parent, anchor, anchor, pivot, anchoredPos, size);
            var img = go.AddComponent<Image>();
            img.color = bg ?? Accent;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick());
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 0.6f, 0.3f);
            colors.pressedColor = new Color(0.8f, 0.35f, 0.1f);
            btn.colors = colors;
            var t = Label(name + "Label", go.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 0f, 0f);
            return btn;
        }

        /// <summary>Solid colour block used for minimap blips and bars.</summary>
        public static GameObject Blip(Transform parent, string name, Color color, Vector2 size)
        {
            var go = Rect(name, parent, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }
    }
}
