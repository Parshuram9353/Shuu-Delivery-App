using UnityEngine;

namespace FoodDelivery.World
{
    /// <summary>
    /// Cycles a traffic signal head (green -> yellow -> red). Glow meshes are
    /// toggled instead of swapping materials so static batching stays intact.
    /// </summary>
    public class TrafficLightController : MonoBehaviour
    {
        public GameObject greenGlow;
        public GameObject yellowGlow;
        public GameObject redGlow;
        public float greenSeconds = 8f;
        public float yellowSeconds = 2f;
        public float redSeconds = 8f;
        public float phaseOffset;

        void Update()
        {
            float cycle = greenSeconds + yellowSeconds + redSeconds;
            float t = Mathf.Repeat(Time.time + phaseOffset, cycle);

            bool green = t < greenSeconds;
            bool yellow = t >= greenSeconds && t < greenSeconds + yellowSeconds;
            bool red = t >= greenSeconds + yellowSeconds;

            if (greenGlow != null) greenGlow.SetActive(green);
            if (yellowGlow != null) yellowGlow.SetActive(yellow);
            if (redGlow != null) redGlow.SetActive(red);
        }
    }
}
