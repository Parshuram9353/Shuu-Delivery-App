using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using FoodDelivery.UI;
using FoodDelivery.Vehicle;

namespace FoodDelivery.Editor
{
    /// <summary>
    /// Builds the mobile HUD and touch controls. Every button is wired to a real
    /// action through PressableButton channels or PauseMenu methods.
    /// Reference resolution 1920x1080 landscape, safe-area aware.
    /// </summary>
    public static class UIBuilder
    {
        static Font font;
        static readonly Color PanelDark = UIFactory.PanelDark;
        static readonly Color Accent = UIFactory.Accent;

        public static (HUD hud, PauseMenu pause) Build(MotorcycleController bike)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvasGo = new GameObject("GameCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safe = Rect("SafeArea", canvasGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            var root = safe.transform;

            // Right side of the screen: drag to orbit the camera. Created first so buttons stay on top.
            var lookPad = Rect("CameraDragPad", root, new Vector2(0.38f, 0f), new Vector2(1f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var lookImg = lookPad.AddComponent<Image>();
            lookImg.color = new Color(1f, 1f, 1f, 0.02f);
            lookImg.raycastTarget = true;
            lookPad.AddComponent<CameraDragPad>();
            var lookHint = Label("LookHint", lookPad.transform, "DRAG TO LOOK", 26, new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleCenter);
            lookHint.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            lookHint.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            lookHint.rectTransform.anchoredPosition = new Vector2(80f, 40f);
            lookHint.rectTransform.sizeDelta = new Vector2(360f, 40f);

            // ---- Top bar ----
            var topBg = Panel("TopBarBg", root, PanelDark, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -25f), new Vector2(720f, 60f));
            var district = Label("DistrictText", topBg.transform, "District", 30, Color.white, TextAnchor.MiddleLeft);
            Stretch(district.rectTransform, 20f, 0f);

            DriveButton("PauseButton", root, PressableButton.Channel.Pause, "II",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -25f), new Vector2(90f, 90f), 40);

            var hintBg = Panel("HintBg", root, PanelDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -95f), new Vector2(1150f, 56f));
            var hint = Label("HintText", hintBg.transform, "", 26, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleCenter);
            Stretch(hint.rectTransform, 16f, 0f);

            // ---- Bottom-left: joystick (on foot) + arrow keys (while driving) + horn + ride ----
            var joystick = BuildJoystick(root);
            var drivingArrows = BuildDrivingArrows(root);
            drivingArrows.SetActive(false);
            var jumpBtn = DriveButton("JumpButton", root, PressableButton.Channel.Jump, "JUMP",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-145f, 185f), new Vector2(160f, 110f), 32);
            var jumpRt = jumpBtn.GetComponent<RectTransform>();
            jumpRt.pivot = new Vector2(0.5f, 0.5f);
            jumpBtn.SetActive(false);
            DriveButton("Horn", root, PressableButton.Channel.Horn, "HORN",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 430f), new Vector2(150f, 90f), 32);
            var interact = DriveButton("Interact", root, PressableButton.Channel.Interact, "GET OFF",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(210f, 430f), new Vector2(190f, 90f), 30);
            var interactLabel = interact.GetComponentInChildren<Text>();

            // ---- Bottom-centre: speedometer + gauges ----
            var dash = Panel("Dashboard", root, PanelDark, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(400f, 170f));
            var speed = Label("SpeedText", dash.transform, "0", 76, Color.white, TextAnchor.MiddleCenter);
            speed.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            speed.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            speed.rectTransform.pivot = new Vector2(0.5f, 1f);
            speed.rectTransform.anchoredPosition = new Vector2(-30f, -8f);
            speed.rectTransform.sizeDelta = new Vector2(220f, 90f);
            var unit = Label("KmhLabel", dash.transform, "km/h", 26, new Color(0.8f, 0.85f, 0.9f), TextAnchor.MiddleLeft);
            unit.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            unit.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            unit.rectTransform.pivot = new Vector2(0f, 1f);
            unit.rectTransform.anchoredPosition = new Vector2(85f, -45f);
            unit.rectTransform.sizeDelta = new Vector2(100f, 40f);

            var fuelFill = Gauge(dash.transform, "FUEL", new Vector2(15f, 52f), new Color(0.3f, 0.85f, 0.4f));
            var damageFill = Gauge(dash.transform, "DMG", new Vector2(15f, 22f), new Color(0.9f, 0.45f, 0.2f));

            var fuelWarning = Label("FuelWarning", dash.transform, "LOW FUEL", 22, new Color(1f, 0.35f, 0.3f), TextAnchor.MiddleRight);
            fuelWarning.rectTransform.anchorMin = new Vector2(1f, 1f);
            fuelWarning.rectTransform.anchorMax = new Vector2(1f, 1f);
            fuelWarning.rectTransform.pivot = new Vector2(1f, 1f);
            fuelWarning.rectTransform.anchoredPosition = new Vector2(-15f, -12f);
            fuelWarning.rectTransform.sizeDelta = new Vector2(140f, 30f);
            fuelWarning.gameObject.SetActive(false);

#if UNITY_EDITOR
            var help = Label("KeyboardHelp", root, "Joystick or WASD moves   -   Space jump   -   drag right side to look   -   E ride   -   H horn   -   Esc pause",
                22, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter);
            help.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            help.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            help.rectTransform.pivot = new Vector2(0.5f, 0f);
            help.rectTransform.anchoredPosition = new Vector2(160f, 210f);
            help.rectTransform.sizeDelta = new Vector2(980f, 30f);
#endif

            // ---- Pause menu ----
            var pause = canvasGo.AddComponent<PauseMenu>();
            var overlay = Panel("PauseOverlay", root, new Color(0f, 0f, 0f, 0.65f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch((RectTransform)overlay.transform, 0f, 0f);
            var box = Panel("PauseBox", overlay.transform, UIFactory.CardDark,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 670f));
            var title = Label("PauseTitle", box.transform, "PAUSED", 58, Color.white, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -30f);
            title.rectTransform.sizeDelta = new Vector2(500f, 80f);

            MenuButton(box.transform, "Resume", new Vector2(0f, -130f), pause.Resume);
            MenuButton(box.transform, "Garage", new Vector2(0f, -230f), pause.OpenGarage);
            MenuButton(box.transform, "Respawn", new Vector2(0f, -330f), pause.Respawn);
            MenuButton(box.transform, "Quit", new Vector2(0f, -430f), pause.Quit);
            pause.panel = overlay;
            overlay.SetActive(false);

            // ---- HUD component ----
            var hud = canvasGo.AddComponent<HUD>();
            hud.bike = bike;
            hud.speedText = speed;
            hud.hintText = hint;
            hud.districtText = district;
            hud.interactLabel = interactLabel;
            hud.fuelFill = fuelFill;
            hud.damageFill = damageFill;
            hud.fuelWarning = fuelWarning.gameObject;
            hud.joystickRoot = joystick;
            hud.drivingArrowsRoot = drivingArrows;
            hud.jumpButtonRoot = jumpBtn;

            return (hud, pause);
        }

        // ---------------- helpers ----------------

        static GameObject Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        static void Stretch(RectTransform rt, float horizontalPadding, float verticalPadding)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(horizontalPadding, verticalPadding);
            rt.offsetMax = new Vector2(-horizontalPadding, -verticalPadding);
        }

        static GameObject Panel(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            var go = Rect(name, parent, anchorMin, anchorMax, pivot, anchoredPos, size);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.sprite = UIFactory.RoundedSprite;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.10f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return go;
        }

        static Text Label(string name, Transform parent, string text, int fontSize, Color color, TextAnchor alignment)
        {
            var go = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 50f));
            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = alignment;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static GameObject BuildJoystick(Transform parent)
        {
            var go = Rect("Joystick", parent, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(210f, 230f), new Vector2(360f, 360f));
            var img = go.AddComponent<Image>();
            img.color = new Color(0.08f, 0.11f, 0.16f, 0.45f);
            img.sprite = UIFactory.CircleSprite;
            var stick = go.AddComponent<VirtualJoystick>();
            stick.handleRange = 110f;

            Arrow(go.transform, "ArrowUp", "\u2191", new Vector2(0f, 145f));
            Arrow(go.transform, "ArrowDown", "\u2193", new Vector2(0f, -145f));
            Arrow(go.transform, "ArrowLeft", "\u2190", new Vector2(-145f, 0f));
            Arrow(go.transform, "ArrowRight", "\u2192", new Vector2(145f, 0f));

            var knob = Rect("Knob", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));
            var knobImg = knob.AddComponent<Image>();
            knobImg.color = new Color(1f, 1f, 1f, 0.65f);
            knobImg.sprite = UIFactory.CircleSprite;
            knobImg.raycastTarget = false;
            stick.knob = knob.GetComponent<RectTransform>();
            return go;
        }

        static void Arrow(Transform parent, string name, string glyph, Vector2 pos)
        {
            var t = Label(name, parent, glyph, 54, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter);
            t.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = new Vector2(70f, 70f);
        }

        static GameObject BuildDrivingArrows(Transform parent)
        {
            // Full-stretch container so Up/Down anchor bottom-left and Left/Right anchor bottom-right responsively.
            var go = Rect("DrivingArrows", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(go.GetComponent<RectTransform>(), 0f, 0f);

            // +20% button dimensions: 105x105 -> 126x126
            Vector2 btnSize = new Vector2(126f, 126f);

            // Left side: UP / DOWN
            var up = DriveButton("ArrowUpBtn", go.transform, PressableButton.Channel.Throttle, "\u2191",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(150f, 295f), btnSize, 64);
            up.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            var down = DriveButton("ArrowDownBtn", go.transform, PressableButton.Channel.Brake, "\u2193",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(150f, 145f), btnSize, 64);
            down.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            // Right side: LEFT / RIGHT (thumb-reachable, side by side)
            var left = DriveButton("ArrowLeftBtn", go.transform, PressableButton.Channel.SteerLeft, "\u2190",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-265f, 175f), btnSize, 64);
            left.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            var right = DriveButton("ArrowRightBtn", go.transform, PressableButton.Channel.SteerRight, "\u2192",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-115f, 175f), btnSize, 64);
            right.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

            return go;
        }

        static GameObject DriveButton(string name, Transform parent, PressableButton.Channel channel, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, int fontSize)
        {
            var go = Rect(name, parent, anchorMin, anchorMax, anchorMin, anchoredPos, size);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.08f, 0.11f, 0.16f, 0.62f);
            img.sprite = UIFactory.RoundedSprite;
            img.type = Image.Type.Sliced;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.22f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            var btn = go.AddComponent<PressableButton>();
            btn.channel = channel;
            var t = Label(name + "Label", go.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 0f, 0f);
            return go;
        }

        static Image Gauge(Transform parent, string label, Vector2 pos, Color fillColor)
        {
            var l = Label(label + "Label", parent, label, 20, new Color(0.85f, 0.88f, 0.92f), TextAnchor.MiddleLeft);
            l.rectTransform.anchorMin = new Vector2(0f, 0f);
            l.rectTransform.anchorMax = new Vector2(0f, 0f);
            l.rectTransform.pivot = new Vector2(0f, 0.5f);
            l.rectTransform.anchoredPosition = pos;
            l.rectTransform.sizeDelta = new Vector2(70f, 24f);

            var bg = Rect(label + "Bg", parent, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0.5f),
                pos + new Vector2(80f, 0f), new Vector2(280f, 18f));
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0f, 0f, 0f, 0.5f);
            bgImg.raycastTarget = false;

            var fill = Rect(label + "Fill", bg.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(fill.GetComponent<RectTransform>(), 2f, 2f);
            var img = fill.AddComponent<Image>();
            img.color = fillColor;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            img.raycastTarget = false;
            return img;
        }

        static void MenuButton(Transform parent, string text, Vector2 pos, UnityEngine.Events.UnityAction action)
        {
            var go = Rect(text + "Button", parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, new Vector2(420f, 80f));
            var img = go.AddComponent<Image>();
            img.color = Accent;
            img.sprite = UIFactory.RoundedSprite;
            img.type = Image.Type.Sliced;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(0f, -3f);
            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 0.6f, 0.3f);
            colors.pressedColor = new Color(0.8f, 0.35f, 0.1f);
            btn.colors = colors;
            UnityEventTools.AddPersistentListener(btn.onClick, action);
            var t = Label(text + "Label", go.transform, text.ToUpper(), 34, Color.white, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 0f, 0f);
        }
    }
}
