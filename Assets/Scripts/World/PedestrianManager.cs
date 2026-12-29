using UnityEngine;
using FoodDelivery.Core;

namespace FoodDelivery.World
{
    /// <summary>
    /// Pedestrians walking the sidewalks: one perimeter loop per block, bodies
    /// from RuntimeKit with a light walking bob. No colliders (visual traffic).
    /// </summary>
    public class PedestrianManager : MonoBehaviour
    {
        public int pedestrianCount = 16;

        sealed class Walker
        {
            public Transform Root;
            public Transform LegL, LegR;
            public Vector3[] Path;
            public int Index;
            public float Speed;
            public float Phase;
        }

        readonly System.Collections.Generic.List<Walker> walkers = new System.Collections.Generic.List<Walker>();

        static readonly Color[] Shirts =
        {
            new Color(0.9f, 0.35f, 0.2f), new Color(0.25f, 0.55f, 0.85f), new Color(0.95f, 0.8f, 0.2f),
            new Color(0.5f, 0.3f, 0.7f), new Color(0.2f, 0.65f, 0.5f), new Color(0.85f, 0.85f, 0.9f)
        };
        static readonly Color[] Pants =
        {
            new Color(0.2f, 0.25f, 0.4f), new Color(0.35f, 0.3f, 0.25f), new Color(0.15f, 0.15f, 0.18f)
        };

        void Start()
        {
            var layout = new CityLayout();
            layout.Build();
            var rng = new System.Random(57);
            var circuits = TrafficAI.BlockCircuits(layout);
            if (circuits.Count == 0) return;

            for (int i = 0; i < pedestrianCount; i++)
            {
                var circuit = circuits[rng.Next(circuits.Count)];
                // Walk a smaller square: shrink the road circuit onto the block's sidewalk ring.
                var center = new Vector3(
                    (circuit[0].x + circuit[2].x) * 0.5f, 0f,
                    (circuit[0].z + circuit[2].z) * 0.5f);
                var path = new Vector3[4];
                for (int p = 0; p < 4; p++)
                {
                    var corner = circuit[p];
                    var dir = (corner - center).normalized;
                    path[p] = corner - dir * 10.4f; // pull inward from road lane to sidewalk ring
                }

                var go = RuntimeKit.Person(
                    Shirts[rng.Next(Shirts.Length)],
                    Pants[rng.Next(Pants.Length)],
                    new Color(0.8f + (float)rng.NextDouble() * 0.15f, 0.6f + (float)rng.NextDouble() * 0.2f, 0.45f));
                go.name = "Pedestrian_" + i;

                var walker = new Walker
                {
                    Root = go.transform,
                    LegL = go.transform.Find("LegL"),
                    LegR = go.transform.Find("LegR"),
                    Path = path,
                    Index = rng.Next(4),
                    Speed = 0.9f + (float)rng.NextDouble() * 0.5f,
                    Phase = (float)rng.NextDouble() * 6f
                };
                go.transform.position = path[walker.Index];
                walkers.Add(walker);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var w in walkers)
            {
                Vector3 target = w.Path[w.Index];
                Vector3 pos = w.Root.position;
                Vector3 toTarget = target - pos;
                toTarget.y = 0f;
                if (toTarget.magnitude < 0.6f)
                {
                    w.Index = (w.Index + 1) % w.Path.Length;
                    continue;
                }
                Vector3 dir = toTarget.normalized;
                w.Root.position = pos + dir * (w.Speed * dt);
                w.Root.rotation = Quaternion.Slerp(w.Root.rotation, Quaternion.LookRotation(dir, Vector3.up), 6f * dt);

                w.Phase += w.Speed * 4.5f * dt;
                float swing = Mathf.Sin(w.Phase) * 0.16f;
                if (w.LegL != null) w.LegL.localRotation = Quaternion.Euler(swing * 40f, 0f, 0f);
                if (w.LegR != null) w.LegR.localRotation = Quaternion.Euler(-swing * 40f, 0f, 0f);
            }
        }
    }
}
