using System.Collections;
using UnityEngine;
using FoodDelivery.Garage;
using FoodDelivery.Missions;
using FoodDelivery.Player;
using FoodDelivery.UI;
using FoodDelivery.Vehicle;

namespace FoodDelivery.Core
{
    public enum PlayMode { OnFoot, Riding, Transition }

    /// <summary>
    /// Milestone 1 game flow: mount/dismount, pause, respawn, zone hints and
    /// mobile performance defaults. Mission flow plugs in here at Milestone 2.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene references (wired by scene builder)")]
        public MotorcycleController bike;
        public PlayerController player;
        public RiderAnimator riderAnimator;
        public Transform riderRoot;
        public CameraController cameraController;
        public PauseMenu pauseMenu;
        public MissionManager missions;
        public GarageManager garageShop;
        public Transform spawnPoint;
        public string districtName = "Indiranagar Starter District";

        public PlayMode Mode { get; private set; } = PlayMode.Riding;
        public bool IsRiding => Mode == PlayMode.Riding;
        public bool IsOnFoot => Mode == PlayMode.OnFoot;
        public string ZoneHint { get; set; }

        float flashHintExpiry;

        public float MountRange = 2.6f;
        public float MaxDismountSpeedKmh = 6f;

        Coroutine transition;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void Start()
        {
            if (bike == null || player == null || riderRoot == null)
            {
                Debug.LogError("GameManager references missing. Run 'Food Delivery > Setup Project (Milestone 1)'.");
                enabled = false;
                return;
            }
            MountImmediate();
            if (World.WeatherManager.Instance == null)
                new GameObject("Weather").AddComponent<World.WeatherManager>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            GameInput.ResetAll();
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (GameInput.ConsumePause() && pauseMenu != null) pauseMenu.Toggle();

            if (Time.timeScale <= 0f) return;

            // Interact priority: mission pickup/delivery, then garage shop, then mount/dismount.
            if (GameInput.ConsumeInteract())
            {
                if (missions != null && missions.TryHandleInteract()) { }
                else if (garageShop != null && garageShop.TryOpenFromWorld()) { }
                else TryInteract();
            }
            if (GameInput.ConsumeHorn() && IsRiding) bike.Honk();
            if (IsRiding) GameInput.ConsumeJump();

            if (flashHintExpiry > 0f && Time.time >= flashHintExpiry)
            {
                ZoneHint = null;
                flashHintExpiry = 0f;
            }

            if (riderAnimator != null)
            {
                if (IsRiding)
                {
                    riderAnimator.MoveSpeed = 0f;
                    riderAnimator.Steer = bike.SteerSmoothed;
                    riderAnimator.SpeedNorm = Mathf.Clamp01(bike.SpeedKmh / 60f);
                    riderAnimator.TurnRate = bike.SteerSmoothed;
                }
                else if (IsOnFoot)
                {
                    riderAnimator.MoveSpeed = player.CurrentSpeed;
                    riderAnimator.Steer = 0f;
                    riderAnimator.SpeedNorm = 0f;
                    riderAnimator.TurnRate = GameInput.Steer;
                    if (player.IsAirborne)
                    {
                        riderAnimator.SetState(RiderAnimator.PoseState.Jump);
                    }
                    else
                    {
                        riderAnimator.SetState(player.CurrentSpeed > 4.0f
                            ? RiderAnimator.PoseState.Run
                            : player.CurrentSpeed > 0.1f ? RiderAnimator.PoseState.Walk : RiderAnimator.PoseState.Idle);
                    }
                }
            }

            if (cameraController != null)
            {
                cameraController.Riding = IsRiding;
                cameraController.SpeedNorm = IsRiding ? Mathf.Clamp01(bike.SpeedKmh / 60f) : 0f;
            }
        }

        public void TryInteract()
        {
            if (Mode == PlayMode.Transition) return;

            if (IsRiding)
            {
                if (bike.SpeedKmh <= MaxDismountSpeedKmh)
                    StartTransition(DismountRoutine());
                else
                    FlashHint("Slow down below 6 km/h to get off");
            }
            else
            {
                float dist = Vector3.Distance(riderRoot.position, bike.transform.position);
                if (dist <= MountRange)
                    StartTransition(MountRoutine());
                else
                    FlashHint("Walk closer to the scooter to ride");
            }
        }

        public void FlashHint(string message)
        {
            ZoneHint = message;
            flashHintExpiry = Time.time + 2.5f;
        }

        public void Respawn()
        {
            if (transition != null) StopCoroutine(transition);
            transition = null;
            if (spawnPoint != null)
            {
                bike.Teleport(spawnPoint.position, spawnPoint.rotation);
            }
            MountImmediate();
            if (cameraController != null) cameraController.Snap();
            ZoneHint = null;
        }

        void StartTransition(IEnumerator routine)
        {
            Mode = PlayMode.Transition;
            transition = StartCoroutine(routine);
        }

        IEnumerator MountRoutine()
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.enabled = false;
            riderAnimator.SetState(RiderAnimator.PoseState.Ride);

            Transform seat = bike.seatAnchor;
            Vector3 startPos = riderRoot.position;
            Quaternion startRot = riderRoot.rotation;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.35f;
                float e = Mathf.SmoothStep(0f, 1f, t);
                riderRoot.position = Vector3.Lerp(startPos, seat.position, e);
                riderRoot.rotation = Quaternion.Slerp(startRot, seat.rotation, e);
                yield return null;
            }

            riderRoot.SetParent(seat, false);
            riderRoot.localPosition = Vector3.zero;
            riderRoot.localRotation = Quaternion.identity;
            bike.Mount();
            Mode = PlayMode.Riding;
            transition = null;
        }

        IEnumerator DismountRoutine()
        {
            bike.Dismount();
            riderAnimator.SetState(RiderAnimator.PoseState.Idle);

            riderRoot.SetParent(null, true);
            Vector3 startPos = riderRoot.position;
            Quaternion startRot = riderRoot.rotation;
            Vector3 endPos = bike.dismountPoint != null ? bike.dismountPoint.position : bike.transform.position - bike.transform.right * 0.8f;
            Quaternion endRot = Quaternion.LookRotation(bike.transform.forward, Vector3.up);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.3f;
                float e = Mathf.SmoothStep(0f, 1f, t);
                riderRoot.position = Vector3.Lerp(startPos, endPos, e);
                riderRoot.rotation = Quaternion.Slerp(startRot, endRot, e);
                yield return null;
            }

            var cc = player.GetComponent<CharacterController>();
            cc.enabled = true;
            player.enabled = true;
            Mode = PlayMode.OnFoot;
            transition = null;
        }

        void MountImmediate()
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.enabled = false;
            riderRoot.SetParent(bike.seatAnchor, false);
            riderRoot.localPosition = Vector3.zero;
            riderRoot.localRotation = Quaternion.identity;
            riderAnimator.SetState(RiderAnimator.PoseState.Ride);
            bike.Mount();
            Mode = PlayMode.Riding;
            if (cameraController != null)
            {
                cameraController.target = bike.transform;
                cameraController.Snap();
            }
        }

        void LateUpdate()
        {
            // Camera target follows the active mode (set here so transitions are smooth).
            if (cameraController != null && Mode != PlayMode.Transition)
                cameraController.target = IsRiding ? bike.transform : riderRoot;
        }
    }
}
