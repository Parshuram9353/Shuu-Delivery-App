using System.Collections.Generic;
using UnityEngine;
using FoodDelivery.Audio;
using FoodDelivery.Core;

namespace FoodDelivery.World
{
    /// <summary>
    /// A level-gated barrier across a road opening in the district boundary.
    /// Consumes interact to open the garage/shop, keeps its collider until the
    /// player reaches the required level, then lowers itself out of the way.
    /// </summary>
    public class DistrictGate : MonoBehaviour
    {
        public static readonly List<DistrictGate> All = new List<DistrictGate>();

        /// <summary>Gate id -> level requirement (one gate per unlockable district).</summary>
        public static int GateForLevel(int level)
        {
            if (level >= 8) return 2;
            if (level >= 4) return 1;
            return level >= 2 ? 0 : -1;
        }

        public int gateId;
        public int requiredLevel = 2;
        public string districtTitle = "Koramangala Extension";

        public bool IsUnlocked { get; private set; }

        Vector3 closedPos;
        BoxCollider barrier;
        float animT;

        void Awake()
        {
            All.Add(this);
            barrier = GetComponent<BoxCollider>();
            if (barrier == null) barrier = gameObject.AddComponent<BoxCollider>();
            closedPos = transform.position;
        }

        void OnDestroy()
        {
            All.Remove(this);
        }

        void Start()
        {
            var economy = EconomyManager.Instance;
            if (economy != null && economy.State != null && economy.State.IsDistrictUnlocked(gateId))
                SetUnlocked(instant: true);
        }

        void Update()
        {
            if (IsUnlocked && animT < 1f)
            {
                animT = Mathf.MoveTowards(animT, 1f, Time.deltaTime / 1.2f);
                transform.position = closedPos + Vector3.down * (6f * animT);
                if (animT >= 1f) transform.gameObject.SetActive(false);
            }
        }

        public void SetUnlocked(bool instant)
        {
            if (IsUnlocked) return;
            IsUnlocked = true;
            if (barrier != null) barrier.enabled = false;
            if (instant)
            {
                animT = 1f;
                gameObject.SetActive(false);
                return;
            }
            var gm = GameManager.Instance;
            if (gm != null) gm.FlashHint("Level up! " + districtTitle + " unlocked");
            GameAudio.Play2D(FoodDelivery.Audio.ProceduralAudio.SuccessChime);
        }

        public static void RefreshAll(int playerLevel)
        {
            foreach (var gate in All)
                if (!gate.IsUnlocked && playerLevel >= gate.requiredLevel) gate.SetUnlocked(false);
        }
    }
}
