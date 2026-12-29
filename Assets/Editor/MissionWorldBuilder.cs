using UnityEditor;
using UnityEngine;
using FoodDelivery.World;

namespace FoodDelivery.Editor
{
    /// <summary>
    /// Milestone-5 world additions: district gates (level-locked barriers with
    /// signage across the boundary road openings), segmented boundary walls that
    /// leave those openings reachable, and short district road stubs beyond the
    /// gate so unlocking actually leads somewhere rideable.
    /// </summary>
    public static class MissionWorldBuilder
    {
        const int Env = 8;

        static Material M(string name) => Palette.Get(name);

        struct GateSpec
        {
            public int Id, RequiredLevel;
            public string Title, Sub;
            public Vector3 Center;
            public float Yaw; // barrier long axis orientation
        }

        public static void BuildGatedEdges(Transform root, CityLayout layout, CityRegistry registry)
        {
            float extent = CityLayout.Extent;
            float opening = 9f; // half-width kept clear of walls around each opening

            // ---- North edge (z = extent): openings at x = 56, 154, 252 ----
            SegmentedWall(root, new Vector3(extent * 0.5f, 4f, extent + 1.5f), new Vector3(extent + 4f, 8f, 1f), true, extent, opening);

            // ---- East edge (x = extent): opening at z = 154 only ----
            SegmentedWall(root, new Vector3(extent + 1.5f, 4f, extent * 0.5f), new Vector3(1f, 8f, extent + 4f), false, extent, opening);

            // ---- Gates across the openings ----
            var gates = new[]
            {
                new GateSpec { Id = 0, RequiredLevel = 2, Title = "KORAMANGALA EXT.", Sub = "Unlocks at level 2", Center = new Vector3(154f, 0f, extent),     Yaw = 0f },
                new GateSpec { Id = 1, RequiredLevel = 4, Title = "WHITEFIELD ROAD",  Sub = "Unlocks at level 4", Center = new Vector3(extent, 0f, 154f),     Yaw = 90f },
                new GateSpec { Id = 2, RequiredLevel = 8, Title = "HSR LAYOUT",       Sub = "Unlocks at level 8", Center = new Vector3(56f, 0f, extent),      Yaw = 0f },
            };

            foreach (var spec in gates)
            {
                var gateGo = new GameObject("DistrictGate_" + spec.Id);
                gateGo.layer = Env;
                gateGo.transform.SetParent(root, false);
                gateGo.transform.localPosition = spec.Center;
                gateGo.transform.localRotation = Quaternion.Euler(0f, spec.Yaw, 0f);

                // Boom barrier visual: striped arm between two posts.
                var mb = new MeshBuilder();
                for (int i = 0; i < 9; i++)
                {
                    float x = -6.3f + i * 1.4f;
                    string c = i % 2 == 0 ? "RoadLineWhite" : "RoadLineYellow";
                    mb.AddBox(new Vector3(x, 1.15f, 0f), new Vector3(1.4f, 0.28f, 0.16f), M(c));
                }
                mb.AddBox(new Vector3(-6.9f, 0.9f, 0f), new Vector3(0.5f, 1.8f, 0.5f), M("MetalPole"));
                mb.AddBox(new Vector3(6.9f, 0.9f, 0f), new Vector3(0.5f, 1.8f, 0.5f), M("MetalPole"));
                mb.AddBox(new Vector3(0f, 2.6f, 0f), new Vector3(15f, 0.6f, 0.2f), M("SignBlue"));
                var visuals = ModelFactory.MeshObject("GateVisuals", mb, Env, gateGo.transform);
                GameObjectUtility.SetStaticEditorFlags(visuals, StaticEditorFlags.OccludeeStatic);

                var gate = gateGo.AddComponent<DistrictGate>();
                gate.gateId = spec.Id;
                gate.requiredLevel = spec.RequiredLevel;
                gate.districtTitle = spec.Title;

                var col = gateGo.AddComponent<BoxCollider>();
                col.size = new Vector3(15f, 4f, 0.6f);
                col.center = new Vector3(0f, 2f, 0f);

                var sign = PropFactory.Billboard(spec.Title, spec.Sub);
                sign.transform.SetParent(root, false);
                // Stand the sign beside the gate, inside the district.
                Vector3 inward = spec.Yaw == 0f ? Vector3.back : Vector3.left;
                sign.transform.localPosition = spec.Center + inward * 6f + (spec.Yaw == 0f ? Vector3.right * 10f : Vector3.forward * 10f);
                sign.transform.localRotation = Quaternion.Euler(0f, spec.Yaw == 0f ? 180f : 90f, 0f);

                registry.districtGates.Add(gateGo.transform);
            }

            // ---- Rideable district stubs beyond each gate ----
            foreach (var spec in gates)
            {
                bool north = spec.Yaw == 0f;
                var mb = new MeshBuilder();
                if (north)
                {
                    mb.AddBox(new Vector3(spec.Center.x, 0.01f, extent + 45f), new Vector3(CityLayout.RoadWidth, 0.02f, 90f), M("Asphalt"));
                    mb.AddBox(new Vector3(spec.Center.x - CityLayout.RoadWidth * 0.5f + 0.6f, 0.03f, extent + 45f), new Vector3(0.18f, 0.02f, 90f), M("RoadLineWhite"));
                    mb.AddBox(new Vector3(spec.Center.x + CityLayout.RoadWidth * 0.5f - 0.6f, 0.03f, extent + 45f), new Vector3(0.18f, 0.02f, 90f), M("RoadLineWhite"));
                }
                else
                {
                    mb.AddBox(new Vector3(extent + 45f, 0.01f, spec.Center.z), new Vector3(90f, 0.02f, CityLayout.RoadWidth), M("Asphalt"));
                    mb.AddBox(new Vector3(extent + 45f, 0.03f, spec.Center.z - CityLayout.RoadWidth * 0.5f + 0.6f), new Vector3(90f, 0.02f, 0.18f), M("RoadLineWhite"));
                    mb.AddBox(new Vector3(extent + 45f, 0.03f, spec.Center.z + CityLayout.RoadWidth * 0.5f - 0.6f), new Vector3(90f, 0.02f, 0.18f), M("RoadLineWhite"));
                }
                var road = ModelFactory.MeshObject("DistrictStub", mb, Env, root);
                GameObjectUtility.SetStaticEditorFlags(road, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            }
        }

        /// <summary>One edge wall split into segments that skip the road openings.</summary>
        static void SegmentedWall(Transform root, Vector3 center, Vector3 size, bool alongX, float extent, float opening)
        {
            float[] roadCenters = { 56f, 154f, 252f };
            float length = alongX ? size.x : size.z;
            float start = center.x - (alongX ? length * 0.5f : 0f);
            float startZ = center.z - (alongX ? 0f : length * 0.5f);
            float pos = alongX ? start : startZ;

            float cursor = 0f;
            while (cursor < length)
            {
                float worldPos = pos + cursor;
                float nearestOpening = float.MaxValue;
                foreach (var rc in roadCenters) nearestOpening = Mathf.Min(nearestOpening, Mathf.Abs(worldPos - rc));

                float step;
                if (nearestOpening <= opening)
                {
                    // Inside an opening gap: jump to its far side.
                    float nextGapEdge = float.MaxValue;
                    foreach (var rc in roadCenters)
                        if (rc > worldPos) nextGapEdge = Mathf.Min(nextGapEdge, rc + opening);
                    float target = nextGapEdge == float.MaxValue ? extent : nextGapEdge;
                    step = Mathf.Max(0.5f, target - worldPos);
                }
                else
                {
                    step = Mathf.Min(20f, length - cursor);
                    float remainingToGap = float.MaxValue;
                    foreach (var rc in roadCenters)
                        if (rc - opening > worldPos) remainingToGap = Mathf.Min(remainingToGap, rc - opening - worldPos);
                    step = Mathf.Min(step, Mathf.Max(0.5f, remainingToGap));
                }

                var wallGo = new GameObject("BoundaryWall");
                wallGo.layer = Env;
                wallGo.transform.SetParent(root, false);
                float mid = worldPos + step * 0.5f;
                wallGo.transform.localPosition = alongX
                    ? new Vector3(mid, center.y, center.z)
                    : new Vector3(center.x, center.y, mid);
                var col = wallGo.AddComponent<BoxCollider>();
                col.size = alongX ? new Vector3(step, size.y, size.z) : new Vector3(size.x, size.y, step);

                cursor += step;
            }
        }
    }
}
