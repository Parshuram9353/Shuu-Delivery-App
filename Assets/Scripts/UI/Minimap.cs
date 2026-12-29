using UnityEngine;
using UnityEngine.UI;
using FoodDelivery.Core;
using FoodDelivery.Missions;
using FoodDelivery.Vehicle;
using FoodDelivery.World;

namespace FoodDelivery.UI
{
    /// <summary>
    /// Corner minimap: an overhead orthographic camera rendering to a small
    /// RenderTexture, plus live blips for the player, traffic-light intersections
    /// is unnecessary weight - instead the player arrow and the mission target
    /// pin update every frame, and a nav arrow under the map points the way.
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        public static Minimap Instance { get; private set; }

        const float MapSizePx = 300f;
        const float RerenderInterval = 0.12f;

        UnityEngine.Camera mapCam;
        RenderTexture rt;
        RectTransform mapRect;
        RectTransform playerBlip, targetBlip;
        RectTransform navArrow;
        Text navText;

        float rerenderIn;
        GameManager gm;

        void Awake() => Instance = this;

        void Start()
        {
            gm = GameManager.Instance;
            var canvas = UIFactory.Canvas("MinimapCanvas", 8);
            var root = UIFactory.SafeRoot(canvas.transform).transform;

            var panel = UIFactory.Panel("MinimapPanel", root, new Color(0.05f, 0.07f, 0.1f, 0.85f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -110f), new Vector2(MapSizePx + 12f, MapSizePx + 12f));
            mapRect = panel.GetComponent<RectTransform>();

            var frameGo = UIFactory.Rect("MapImage", panel.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UIFactory.Stretch(frameGo.GetComponent<RectTransform>(), 6f, 6f);
            var raw = frameGo.AddComponent<RawImage>();
            rt = new RenderTexture(512, 512, 16);
            rt.antiAliasing = 1;
            raw.texture = rt;
            raw.raycastTarget = false;

            // Overhead camera: environment/vehicle/player layers only, rendered on demand.
            var camGo = new GameObject("MinimapCamera");
            mapCam = camGo.AddComponent<UnityEngine.Camera>();
            mapCam.orthographic = true;
            mapCam.orthographicSize = CityLayout.Extent * 0.52f;
            mapCam.transform.position = new Vector3(CityLayout.Extent * 0.5f, 120f, CityLayout.Extent * 0.5f);
            mapCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            mapCam.targetTexture = rt;
            mapCam.clearFlags = CameraClearFlags.SolidColor;
            mapCam.backgroundColor = new Color(0.25f, 0.32f, 0.28f);
            mapCam.cullingMask = (1 << 8) | (1 << 9) | (1 << 10); // Environment, Vehicle, Player
            mapCam.enabled = false;

            playerBlip = UIFactory.Blip(panel.transform, "PlayerBlip", new Color(1f, 1f, 1f), new Vector2(22f, 22f), true).GetComponent<RectTransform>();
            var arrow = UIFactory.Blip(panel.transform, "PlayerBlipDir", new Color(0.35f, 0.85f, 1f, 0.95f), new Vector2(10f, 34f));
            arrow.GetComponent<Image>().transform.SetParent(playerBlip, false);
            arrow.GetComponent<Image>().rectTransform.anchoredPosition = Vector2.zero;
            playerBlipDir = arrow.GetComponent<RectTransform>();

            targetBlip = UIFactory.Blip(panel.transform, "TargetBlip", new Color(1f, 0.28f, 0.18f), new Vector2(28f, 28f), true).GetComponent<RectTransform>();
            targetBlip.gameObject.SetActive(false);

            // Navigation arrow + distance, centred under the minimap.
            var navPanel = UIFactory.Panel("NavPanel", root, UIFactory.PanelDark,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f + MapSizePx * 0.5f + 6f, -110f - MapSizePx - 20f), new Vector2(MapSizePx, 64f));
            navArrow = UIFactory.Blip(navPanel.transform, "NavArrow", new Color(0.3f, 0.85f, 1f), new Vector2(22f, 46f)).GetComponent<RectTransform>();
            navArrow.anchoredPosition = new Vector2(40f, 0f);
            navText = UIFactory.PlaceLabel("NavText", navPanel.transform, "", 24, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(70f, 0f), new Vector2(MapSizePx - 60f, 40f), TextAnchor.MiddleLeft);
        }

        RectTransform playerBlipDir;

        void Update()
        {
            if (gm == null) gm = GameManager.Instance;
            if (gm == null || gm.bike == null) return;

            Vector3 pos = gm.IsRiding ? gm.bike.transform.position : gm.riderRoot.position;

            // World -> panel-normalized coordinates (X -> UI x, Z -> UI y).
            float nx = Mathf.Clamp01(pos.x / CityLayout.Extent);
            float nz = Mathf.Clamp01(pos.z / CityLayout.Extent);
            SetBlip(playerBlip, nx, nz);

            float yaw = gm.IsRiding ? gm.bike.transform.eulerAngles.y : gm.riderRoot.eulerAngles.y;
            playerBlipDir.localRotation = Quaternion.Euler(0f, 0f, yaw);

            var missions = MissionManager.Instance;
            bool hasTarget = missions != null && missions.CurrentStep != FoodDelivery.Missions.MissionManager.Step.Idle;
            targetBlip.gameObject.SetActive(hasTarget);
            navPanelActive(hasTarget);
            if (hasTarget)
            {
                Vector3 target = missions.TargetPosition;
                SetBlip(targetBlip, Mathf.Clamp01(target.x / CityLayout.Extent), Mathf.Clamp01(target.z / CityLayout.Extent));
                float pulse = 1f + Mathf.Sin(Time.time * 5f) * 0.16f;
                targetBlip.localScale = Vector3.one * pulse;

                Vector3 flatTarget = new Vector3(target.x, 0f, target.z);
                Vector3 flatPos = new Vector3(pos.x, 0f, pos.z);
                float dist = Vector3.Distance(flatPos, flatTarget);
                navText.text = Mathf.RoundToInt(dist) + " m  " + StepName(missions);

                Vector3 toTarget = flatTarget - flatPos;
                if (toTarget.sqrMagnitude > 1f)
                {
                    float heading = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
                    float relative = heading - yaw;
                    navArrow.localRotation = Quaternion.Euler(0f, 0f, -relative);
                }
            }

            rerenderIn -= Time.deltaTime;
            if (rerenderIn <= 0f)
            {
                rerenderIn = RerenderInterval;
                if (mapCam != null) mapCam.Render();
            }
        }

        GameObject navPanelCache;

        void navPanelActive(bool on)
        {
            if (navPanelCache == null) navPanelCache = navArrow != null ? navArrow.parent.gameObject : null;
            if (navPanelCache != null && navPanelCache.activeSelf != on) navPanelCache.SetActive(on);
        }

        static string StepName(MissionManager m) =>
            m.CurrentStep == FoodDelivery.Missions.MissionManager.Step.ToRestaurant ? "to restaurant" : "to customer";

        void SetBlip(RectTransform blip, float nx, float nz)
        {
            Rect r = mapRect.rect;
            float px = (nx - 0.5f) * r.width;
            float py = (nz - 0.5f) * r.height;
            blip.anchoredPosition = new Vector2(px, py);
        }
    }
}
