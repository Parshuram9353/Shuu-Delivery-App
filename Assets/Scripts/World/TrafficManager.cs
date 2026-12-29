using System.Collections.Generic;
using UnityEngine;
using FoodDelivery.Core;

namespace FoodDelivery.World
{
    /// <summary>
    /// AI traffic: pooled cars, autos, buses and commuter scooters driving
    /// clockwise lane circuits around the district's blocks. Kinematic movement,
    /// forward obstacle checks against the player and each other, and traffic
    /// that slows instead of clipping through. Waypoint data is pure
    /// (TrafficAI) so EditMode tests can verify the circuits.
    /// </summary>
    public class TrafficManager : MonoBehaviour
    {
        [Header("Tuning")]
        public int vehicleCount = 12;
        public float carSpeed = 9f;
        public float busSpeed = 6.5f;
        public float autoSpeed = 7.5f;
        public float scooterSpeed = 10f;
        public float obstacleAheadDistance = 7f;
        public LayerMask obstacleMask = (1 << 9) | (1 << 10);

        sealed class Vehicle
        {
            public Transform Root;
            public Rigidbody Body;
            public Vector3[] Path;
            public int Index;
            public float Speed;
            public float BaseSpeed;
        }

        readonly List<Vehicle> vehicles = new List<Vehicle>();
        static readonly Color[] CarColors =
        {
            new Color(0.85f, 0.15f, 0.15f), new Color(0.15f, 0.35f, 0.8f), new Color(0.9f, 0.9f, 0.92f),
            new Color(0.2f, 0.6f, 0.3f), new Color(0.95f, 0.75f, 0.1f), new Color(0.45f, 0.45f, 0.5f)
        };

        void Start()
        {
            var layout = new CityLayout();
            layout.Build();
            var circuits = TrafficAI.BlockCircuits(layout);
            if (circuits.Count == 0) return;

            var rng = new System.Random(31);
            for (int i = 0; i < vehicleCount; i++)
            {
                var circuit = circuits[rng.Next(circuits.Count)];
                float speed;
                GameObject go;
                switch (i % 5)
                {
                    case 1: go = RuntimeKit.Auto(); speed = autoSpeed; break;
                    case 2: go = RuntimeKit.Bus(new Color(0.15f, 0.3f, 0.65f)); speed = busSpeed; break;
                    case 3: go = RuntimeKit.Scooter(new Color(0.9f, 0.5f, 0.1f)); speed = scooterSpeed; break;
                    default: go = RuntimeKit.Car(CarColors[rng.Next(CarColors.Length)]); speed = carSpeed; break;
                }

                go.name = "Traffic_" + i;
                go.layer = 9; // Vehicle layer (colliders live on the root).
                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                var col = go.AddComponent<BoxCollider>();
                var bounds = new Bounds(go.transform.position, Vector3.zero);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
                col.size = bounds.size + new Vector3(0.1f, 0.1f, 0.1f);
                col.center = bounds.center - go.transform.position;

                var path = circuit;
                int start = rng.Next(path.Length);
                var v = new Vehicle
                {
                    Root = go.transform,
                    Body = rb,
                    Path = path,
                    Index = start,
                    BaseSpeed = speed,
                    Speed = speed
                };
                go.transform.position = path[start];
                go.transform.rotation = Quaternion.LookRotation(path[(start + 1) % path.Length] - path[start], Vector3.up);
                vehicles.Add(v);
            }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            foreach (var v in vehicles)
            {
                Vector3 target = v.Path[v.Index];
                Vector3 pos = v.Root.position;
                Vector3 toTarget = target - pos;
                toTarget.y = 0f;
                if (toTarget.magnitude < 1.5f)
                {
                    v.Index = (v.Index + 1) % v.Path.Length;
                    continue;
                }

                Vector3 dir = toTarget.normalized;
                float desired = ObstacleAhead(v) ? 0f : v.BaseSpeed;
                v.Speed = Mathf.MoveTowards(v.Speed, desired, (desired > v.Speed ? 6f : 14f) * dt);

                Quaternion want = Quaternion.LookRotation(dir, Vector3.up);
                v.Body.MoveRotation(Quaternion.Slerp(v.Root.rotation, want, 4f * dt));
                v.Body.MovePosition(pos + dir * (v.Speed * dt));
            }
        }

        bool ObstacleAhead(Vehicle v)
        {
            Vector3 origin = v.Root.position + Vector3.up * 0.9f;
            Vector3 dir = v.Root.forward;
            return Physics.BoxCast(origin, new Vector3(1.1f, 0.7f, 0.4f), dir,
                out _, v.Root.rotation, obstacleAheadDistance, obstacleMask, QueryTriggerInteraction.Ignore);
        }
    }

    /// <summary>Pure traffic path math shared with EditMode tests.</summary>
    public static class TrafficAI
    {
        /// <summary>
        /// One clockwise lane circuit per block, offset 3.4 m left of travel
        /// (Indian left-hand driving), lying on the roads surrounding the block.
        /// </summary>
        public static List<Vector3[]> BlockCircuits(CityLayout layout)
        {
            var result = new List<Vector3[]>();
            float lane = 3.4f;
            for (int row = 0; row < CityLayout.GridSize; row++)
            {
                for (int col = 0; col < CityLayout.GridSize; col++)
                {
                    float xw = col * CityLayout.Cell + CityLayout.RoadWidth * 0.5f;
                    float xe = (col + 1) * CityLayout.Cell + CityLayout.RoadWidth * 0.5f;
                    float zs = row * CityLayout.Cell + CityLayout.RoadWidth * 0.5f;
                    float zn = (row + 1) * CityLayout.Cell + CityLayout.RoadWidth * 0.5f;

                    // Corner points offset diagonally so straight segments sit in the lane.
                    Vector3 nw = new Vector3(xw - lane, 0f, zn + lane);
                    Vector3 ne = new Vector3(xe + lane, 0f, zn + lane);
                    Vector3 se = new Vector3(xe + lane, 0f, zs - lane);
                    Vector3 sw = new Vector3(xw - lane, 0f, zs - lane);
                    result.Add(new[] { nw, ne, se, sw });
                }
            }
            return result;
        }
    }
}
