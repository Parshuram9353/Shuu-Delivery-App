using System;
using UnityEngine;
using UnityEngine.UI;

namespace FoodDelivery.UI
{
    /// <summary>
    /// Runtime uGUI construction helpers shared by the mission HUD, minimap,
    /// pause/settings and garage screens. Generates cached 9-slice rounded-rect
    /// and circle sprites so every panel, button and gauge has a modern casual
    /// mobile look without external UI texture dependencies.
    /// </summary>
    public static class UIFactory
    {
        static Font font;
        static Sprite roundedSprite;
        static Sprite circleSprite;

        public static readonly Color PanelDark = new Color(0.06f, 0.08f, 0.12f, 0.78f);
        public static readonly Color CardDark = new Color(0.09f, 0.12f, 0.17f, 0.96f);
        public static readonly Color Accent = new Color(0.96f, 0.45f, 0.14f, 1f);
        public static readonly Color AccentAlt = new Color(0.14f, 0.62f, 0.36f, 1f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.28f, 1f);

        public static Font DefaultFont
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Sprite RoundedSprite
        {
            get
            {
                if (roundedSprite == null) roundedSprite = BuildRoundedSprite(64, 16);
                return roundedSprite;
            }
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (circleSprite == null) circleSprite = BuildCircleSprite(64);
                return circleSprite;
            }
        }

        static Sprite BuildRoundedSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        static Sprite BuildCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            float r = size * 0.5f - 1f;
            float c = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c;
                    float dy = y + 0.5f - c;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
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
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, bool rounded = true)
        {
            var go = Rect(name, parent, anchorMin, anchorMax, pivot, anchoredPos, size);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            if (rounded)
            {
                img.sprite = RoundedSprite;
                img.type = Image.Type.Sliced;
                var outline = go.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 1f, 1f, 0.10f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }
            return go;
        }

        public static GameObject FullOverlay(Transform parent, Color color)
        {
            var go = Panel("Overlay", parent, color, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false);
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
            img.sprite = RoundedSprite;
            img.type = Image.Type.Sliced;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(0f, -3f);

            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick());
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 0.72f, 0.45f);
            colors.pressedColor = new Color(0.8f, 0.38f, 0.12f);
            btn.colors = colors;
            var t = Label(name + "Label", go.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 8f, 0f);
            return btn;
        }

        /// <summary>Rounded horizontal progress bar (track + filled bar).</summary>
        public static Image ProgressBar(string name, Transform parent, Vector2 anchor, Vector2 pivot,
            Vector2 anchoredPos, Vector2 size, Color fillColor)
        {
            var track = Panel(name + "Track", parent, new Color(0f, 0f, 0f, 0.42f), anchor, anchor, pivot, anchoredPos, size, true);
            var fillGo = Rect(name + "Fill", track.transform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(fillGo.GetComponent<RectTransform>(), 2f, 2f);
            var fill = fillGo.AddComponent<Image>();
            fill.color = fillColor;
            fill.sprite = RoundedSprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;
            return fill;
        }

        /// <summary>Solid colour block used for minimap blips and bars.</summary>
        public static GameObject Blip(Transform parent, string name, Color color, Vector2 size, bool circle = false)
        {
            var go = Rect(name, parent, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var img = go.AddComponent<Image>();
            img.color = color;
            if (circle) img.sprite = CircleSprite;
            img.raycastTarget = false;
            return go;
        }
    }
}
