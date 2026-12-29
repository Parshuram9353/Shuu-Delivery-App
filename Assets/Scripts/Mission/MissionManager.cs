using System.Collections;
using UnityEngine;
using FoodDelivery.Audio;
using FoodDelivery.Core;
using FoodDelivery.Player;
using FoodDelivery.UI;
using FoodDelivery.Vehicle;
using FoodDelivery.World;

namespace FoodDelivery.Missions
{
    /// <summary>
    /// The delivery loop: receive order -> ride to restaurant -> pick up the food
    /// (package appears on the rider's backpack) -> ride to the customer ->
    /// hand it over -> reward screen. Timers, rewards, ratings and XP all flow
    /// through EconomyManager; the HUD/Minimap read this component live.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public enum Step { Idle, ToRestaurant, ToCustomer }

        public static MissionManager Instance { get; private set; }

        [Header("Scene references (wired by scene builder)")]
        public CityRegistry registry;
        public MotorcycleController bike;
        public RiderAnimator riderAnimator;
        public GameManager gameManager;

        [Header("Tuning")]
        public float pickupRadius = 8f;
        public float deliverRadius = 7f;
        public float maxInteractSpeedKmh = 8f;
        public float secondsBetweenOrders = 2.5f;

        public Step CurrentStep { get; private set; } = Step.Idle;
        public string RestaurantName { get; private set; }
        public string FoodName { get; private set; }
        public string CustomerArea { get; private set; }
        public int RewardBase { get; private set; }
        public int RewardFinal { get; private set; }
        public float SecondsLeft { get; private set; }
        public float SecondsLimit { get; private set; }
        public Vector3 TargetPosition => CurrentStep switch
        {
            Step.ToRestaurant => restaurantAnchor != null ? restaurantAnchor.position : transform.position,
            Step.ToCustomer => customerAnchor != null ? customerAnchor.position : transform.position,
            _ => transform.position
        };

        readonly System.Random rng = new System.Random(2026);
        MissionCatalog.OrderTemplate[] orderQueue;
        int orderCursor = -1;
        Transform restaurantAnchor, customerAnchor;
        GameObject restaurantBeacon, customerBeacon, customerFigure, package;
        Coroutine handover;
        float idleTimer;

        void Awake() => Instance = this;

        void Start()
        {
            orderQueue = MissionCatalog.SampleOrders().ToArray();
            // Begin at the first mission after a short beat so the camera settles.
            idleTimer = secondsBetweenOrders;
        }

        void Update()
        {
            switch (CurrentStep)
            {
                case Step.Idle:
                    idleTimer -= Time.deltaTime;
                    if (idleTimer <= 0f) BeginNextOrder();
                    break;
                case Step.ToRestaurant:
                case Step.ToCustomer:
                    SecondsLeft = Mathf.Max(0f, SecondsLeft - Time.deltaTime);
                    SpinBeacon(CurrentStep == Step.ToRestaurant ? restaurantBeacon : customerBeacon);
                    if (SecondsLeft <= 0f) FailOrder();
                    break;
            }
        }

        // ---------------- order lifecycle ----------------

        void BeginNextOrder()
        {
            orderCursor = (orderCursor + 1) % orderQueue.Length;
            var order = orderQueue[orderCursor];

            restaurantAnchor = PickAnchor(registry != null ? registry.restaurants : null, order.RestaurantIndex);
            customerAnchor = PickAnchor(registry != null ? registry.customerHouses : null, order.HouseIndex);
            if (restaurantAnchor == null || customerAnchor == null)
            {
                Debug.LogWarning("Food Delivery: mission anchors missing; waiting for city registry.");
                idleTimer = 3f;
                return;
            }

            FoodName = order.FoodName;
            RestaurantName = RestaurantNameFor(order.RestaurantIndex);
            CustomerArea = AreaNameFor(order.HouseIndex);
            RewardBase = order.BaseReward;

            float route = Vector3.Distance(registry.spawnPoint.position, restaurantAnchor.position)
                        + Vector3.Distance(restaurantAnchor.position, customerAnchor.position);
            SecondsLimit = MissionCatalog.TimeLimitFor(route);
            SecondsLeft = SecondsLimit;

            restaurantBeacon = SpawnBeacon(restaurantAnchor, new Color(0.95f, 0.55f, 0.1f));
            customerFigure = null;
            customerBeacon = null;
            package = null;

            CurrentStep = Step.ToRestaurant;
            GameAudio.Play2D(ProceduralAudio.OrderChime);
            if (gameManager != null) gameManager.FlashHint("New order! Ride to " + RestaurantName);
            MissionHUD.Refresh(this);
        }

        Transform PickAnchor(System.Collections.Generic.List<Transform> list, int index)
        {
            if (list == null || list.Count == 0) return null;
            return list[Mathf.Clamp(index, 0, list.Count - 1)];
        }

        string RestaurantNameFor(int index)
        {
            if (registry != null && registry.restaurantNames != null && registry.restaurantNames.Count > 0)
                return registry.restaurantNames[Mathf.Clamp(index, 0, registry.restaurantNames.Count - 1)];
            return "Restaurant " + index;
        }

        string AreaNameFor(int houseIndex)
        {
            if (registry == null) return "the customer";
            var names = registry.customerAreaNames;
            if (names != null && names.Count > 0)
                return names[houseIndex % names.Count];
            return "the customer";
        }

        GameObject SpawnBeacon(Transform anchor, Color c)
        {
            var beacon = RuntimeKit.Beacon(c);
            beacon.transform.position = anchor.position + Vector3.up * 0.05f;
            return beacon;
        }

        GameObject SpawnCustomerFigure(Transform anchor)
        {
            var person = RuntimeKit.Person(new Color(0.7f, 0.3f, 0.4f), new Color(0.2f, 0.25f, 0.35f), new Color(0.85f, 0.65f, 0.5f));
            person.transform.position = anchor.position + anchor.forward * 3.2f + Vector3.up * 0f;
            person.transform.rotation = Quaternion.LookRotation(-anchor.forward, Vector3.up);
            return person;
        }

        GameObject SpawnPackageOnRider()
        {
            var pkg = RuntimeKit.Package();
            Transform attach = riderAnimator != null && riderAnimator.torso != null ? riderAnimator.torso : (gameManager != null ? gameManager.riderRoot : transform);
            pkg.transform.SetParent(attach, false);
            pkg.transform.localPosition = new Vector3(0f, 0.02f, -0.32f);
            pkg.transform.localRotation = Quaternion.identity;
            return pkg;
        }

        void SpinBeacon(GameObject beacon)
        {
            if (beacon == null) return;
            beacon.transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
            var top = beacon.transform.Find("Top");
            if (top != null) top.localPosition = new Vector3(0f, 6.2f + Mathf.Sin(Time.time * 3f) * 0.25f, 0f);
            var ring = beacon.transform.Find("Ring");
            if (ring != null)
            {
                float s = 3.5f + Mathf.Sin(Time.time * 3.5f) * 0.35f;
                ring.localScale = new Vector3(s, 0.04f, s);
            }
        }

        // ---------------- interaction ----------------

        /// <summary>Label the dynamic interact button should show right now.</summary>
        public string ActionLabel
        {
            get
            {
                if (CurrentStep == Step.ToRestaurant && Near(restaurantAnchor, pickupRadius)) return "PICK UP";
                if (CurrentStep == Step.ToCustomer && Near(customerAnchor, deliverRadius)) return "DELIVER";
                return null;
            }
        }

        bool Near(Transform anchor, float radius)
        {
            if (anchor == null || gameManager == null) return false;
            Vector3 pos = gameManager.IsRiding && bike != null ? bike.transform.position : gameManager.riderRoot.position;
            return Vector3.Distance(pos, anchor.position) <= radius;
        }

        bool SpeedOk()
        {
            if (gameManager != null && gameManager.IsOnFoot) return true;
            return bike == null || bike.SpeedKmh <= maxInteractSpeedKmh;
        }

        /// <summary>Called by GameManager BEFORE mount/dismount consumes the interact key.</summary>
        public bool TryHandleInteract()
        {
            if (CurrentStep == Step.ToRestaurant && Near(restaurantAnchor, pickupRadius) && SpeedOk())
            {
                PickupFood();
                return true;
            }
            if (CurrentStep == Step.ToCustomer && Near(customerAnchor, deliverRadius) && SpeedOk())
            {
                DeliverFood();
                return true;
            }
            return false;
        }

        void PickupFood()
        {
            CurrentStep = Step.ToCustomer;
            if (restaurantBeacon != null) Destroy(restaurantBeacon);
            restaurantBeacon = null;

            customerBeacon = SpawnBeacon(customerAnchor, new Color(0.2f, 0.85f, 0.35f));
            customerFigure = SpawnCustomerFigure(customerAnchor);
            package = SpawnPackageOnRider();

            if (riderAnimator != null) riderAnimator.TriggerPickup();
            if (restaurantAnchor != null) RuntimeKit.SpawnBurst(restaurantAnchor.position + Vector3.up * 1.2f, new Color(1f, 0.6f, 0.15f));

            GameAudio.Play2D(ProceduralAudio.PickupBlip);
            if (gameManager != null) gameManager.FlashHint("Food collected - deliver to " + CustomerArea);
            MissionHUD.Refresh(this);
        }

        void DeliverFood()
        {
            CurrentStep = Step.Idle;
            float secondsLeft = SecondsLeft;
            var economy = EconomyManager.Instance;
            RewardFinal = EconomyManager.RewardFor(RewardBase, secondsLeft, SecondsLimit);
            float rating = EconomyManager.RatingFor(secondsLeft, SecondsLimit);
            int xp = MissionCatalog.XpFor(
                Vector3.Distance(registry.spawnPoint.position, restaurantAnchor.position) +
                Vector3.Distance(restaurantAnchor.position, customerAnchor.position), RewardBase);

            if (riderAnimator != null) riderAnimator.TriggerDeliver();

            if (handover != null) StopCoroutine(handover);
            handover = StartCoroutine(HandoverRoutine(() =>
            {
                if (customerAnchor != null) RuntimeKit.SpawnBurst(customerAnchor.position + Vector3.up * 1.4f, new Color(0.3f, 0.95f, 0.45f));
                if (riderAnimator != null) riderAnimator.TriggerCelebrate();
                CleanupOrder();
                if (economy != null) economy.RegisterDelivery(RewardFinal, xp, rating);
                GameAudio.Play2D(ProceduralAudio.SuccessChime);
                MissionHUD.ShowCompletion(this, rating, xp, economy);
                idleTimer = float.PositiveInfinity; // Continue button restarts the queue.
                MissionHUD.Refresh(this);
            }));
        }

        IEnumerator HandoverRoutine(System.Action done)
        {
            if (package != null)
            {
                package.transform.SetParent(null, true);
                Vector3 start = package.transform.position;
                Vector3 end = customerFigure != null ? customerFigure.transform.position + Vector3.up * 1.2f
                                                    : customerAnchor.position + Vector3.up * 1.2f;
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / 0.7f;
                    float e = Mathf.SmoothStep(0f, 1f, t);
                    package.transform.position = Vector3.Lerp(start, end, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.6f;
                    package.transform.Rotate(90f * Time.deltaTime, 140f * Time.deltaTime, 0f, Space.World);
                    yield return null;
                }
                Destroy(package);
                package = null;
            }

            // Hand wave from the customer figure, then settle.
            if (customerFigure != null)
            {
                float t = 0f;
                Vector3 basePos = customerFigure.transform.position;
                while (t < 0.5f)
                {
                    t += Time.deltaTime;
                    customerFigure.transform.position = basePos + Vector3.up * Mathf.Abs(Mathf.Sin(t * 8f)) * 0.08f;
                    yield return null;
                }
            }
            done();
        }

        void FailOrder()
        {
            if (gameManager != null) gameManager.FlashHint("Order expired - the next one is on its way");
            GameAudio.Play2D(ProceduralAudio.FailBlip);
            CleanupOrder();
            CurrentStep = Step.Idle;
            idleTimer = secondsBetweenOrders;
            MissionHUD.Refresh(this);
        }

        void CleanupOrder()
        {
            if (restaurantBeacon != null) Destroy(restaurantBeacon);
            if (customerBeacon != null) Destroy(customerBeacon);
            if (customerFigure != null) Destroy(customerFigure);
            if (package != null) Destroy(package);
            restaurantBeacon = customerBeacon = customerFigure = package = null;
            restaurantAnchor = customerAnchor = null;
            SecondsLeft = 0f;
        }

        /// <summary>Continue button on the completion screen calls this.</summary>
        public void Continue()
        {
            MissionHUD.HideCompletion();
            idleTimer = secondsBetweenOrders;
        }
    }
}
