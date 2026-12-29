using System.Collections.Generic;
using UnityEngine;

namespace FoodDelivery.Core
{
    /// <summary>
    /// Runtime low-poly mesh construction for traffic, pedestrians, mission
    /// markers, food packages and pooled VFX bursts. Mirrors the editor
    /// generators' colourful casual-mobile style with cheap blob shadows.
    /// </summary>
    public static class RuntimeKit
    {
        struct MatKey
        {
            public Color32 Color;
            public int SmoothBucket;
            public int MetalBucket;
            public bool Emissive;
        }

        static readonly Dictionary<MatKey, Material> Mats = new Dictionary<MatKey, Material>();
        static readonly Color ShadowColor = new Color(0.08f, 0.09f, 0.12f);

        static readonly ParticleSystem[] BurstPool = new ParticleSystem[4];
        static int burstCursor;

        public static Material Mat(Color c, float smoothness = 0.22f, float metallic = 0f, bool emissive = false)
        {
            var key = new MatKey
            {
                Color = c,
                SmoothBucket = Mathf.RoundToInt(smoothness * 10f),
                MetalBucket = Mathf.RoundToInt(metallic * 10f),
                Emissive = emissive
            };
            if (Mats.TryGetValue(key, out var m) && m != null) return m;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader);
            m.name = "RuntimeKit_" + ColorUtility.ToHtmlStringRGB(c);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 1.8f);
            }
            Mats[key] = m;
            return m;
        }

        /// <summary>Child box on a parent; no collider, no shadows (mobile-cheap).</summary>
        public static Transform Box(Transform parent, string name, Vector3 localPos, Vector3 size, Color c,
            float smoothness = 0.22f, float metallic = 0f, bool emissive = false)
        {
            var p = Primitive(parent, name, localPos, PrimitiveType.Cube, c, smoothness, metallic, emissive);
            p.localScale = size;
            return p;
        }

        public static Transform Cyl(Transform parent, string name, Vector3 localPos, float radius, float height, Color c,
            float smoothness = 0.22f, float metallic = 0f, bool emissive = false)
        {
            var p = Primitive(parent, name, localPos, PrimitiveType.Cylinder, c, smoothness, metallic, emissive);
            p.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            return p;
        }

        public static Transform Ball(Transform parent, string name, Vector3 localPos, float radius, Color c,
            float smoothness = 0.22f, float metallic = 0f, bool emissive = false)
        {
            var p = Primitive(parent, name, localPos, PrimitiveType.Sphere, c, smoothness, metallic, emissive);
            p.localScale = Vector3.one * radius * 2f;
            return p;
        }

        static Transform Primitive(Transform parent, string name, Vector3 localPos, PrimitiveType type, Color c,
            float smoothness, float metallic, bool emissive)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            foreach (var r in go.GetComponents<Renderer>())
            {
                r.sharedMaterial = Mat(c, smoothness, metallic, emissive);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        static void ShadowBlob(Transform parent, float width, float length)
        {
            var p = Primitive(parent, "BlobShadow", new Vector3(0f, 0.03f, 0f), PrimitiveType.Cylinder, ShadowColor, 0f, 0f, false);
            p.localScale = new Vector3(width, 0.008f, length);
        }

        // ---------------- assembled props ----------------

        /// <summary>Colourful Indian hatchback with bumpers, glass, hubcaps, lights and blob shadow.</summary>
        public static GameObject Car(Color body)
        {
            var root = new GameObject("TrafficCar");
            ShadowBlob(root.transform, 1.85f, 4.1f);
            Box(root.transform, "Body", new Vector3(0f, 0.55f, 0f), new Vector3(1.7f, 0.55f, 3.9f), body, 0.62f, 0.15f);
            Box(root.transform, "Cabin", new Vector3(0f, 1.05f, -0.2f), new Vector3(1.52f, 0.5f, 2.0f), body, 0.62f, 0.15f);
            var glass = new Color(0.12f, 0.18f, 0.24f);
            Box(root.transform, "GlassF", new Vector3(0f, 1.05f, 0.84f), new Vector3(1.38f, 0.4f, 0.06f), glass, 0.9f, 0.1f);
            Box(root.transform, "GlassB", new Vector3(0f, 1.05f, -1.24f), new Vector3(1.38f, 0.4f, 0.06f), glass, 0.9f, 0.1f);
            Box(root.transform, "GlassSide", new Vector3(0f, 1.05f, -0.2f), new Vector3(1.55f, 0.36f, 1.65f), glass, 0.9f, 0.1f);
            var bumper = new Color(0.16f, 0.18f, 0.22f);
            Box(root.transform, "BumperF", new Vector3(0f, 0.32f, 1.98f), new Vector3(1.66f, 0.16f, 0.12f), bumper);
            Box(root.transform, "BumperB", new Vector3(0f, 0.32f, -1.98f), new Vector3(1.66f, 0.16f, 0.12f), bumper);

            foreach (var w in new[] { new Vector2(-0.8f, 1.25f), new Vector2(0.8f, 1.25f), new Vector2(-0.8f, -1.25f), new Vector2(0.8f, -1.25f) })
            {
                var tire = Cyl(root.transform, "Wheel", new Vector3(w.x, 0.32f, w.y), 0.32f, 0.2f, new Color(0.12f, 0.12f, 0.12f), 0.1f);
                tire.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var hub = Cyl(root.transform, "Hub", new Vector3(w.x, 0.32f, w.y), 0.16f, 0.22f, new Color(0.75f, 0.78f, 0.82f), 0.7f, 0.8f);
                hub.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            Box(root.transform, "HeadL", new Vector3(-0.55f, 0.6f, 1.96f), new Vector3(0.3f, 0.15f, 0.06f), new Color(1f, 0.95f, 0.7f), 0.5f, 0f, true);
            Box(root.transform, "HeadR", new Vector3(0.55f, 0.6f, 1.96f), new Vector3(0.3f, 0.15f, 0.06f), new Color(1f, 0.95f, 0.7f), 0.5f, 0f, true);
            Box(root.transform, "TailL", new Vector3(-0.55f, 0.6f, -1.96f), new Vector3(0.28f, 0.14f, 0.06f), new Color(0.95f, 0.2f, 0.2f), 0.5f, 0f, true);
            Box(root.transform, "TailR", new Vector3(0.55f, 0.6f, -1.96f), new Vector3(0.28f, 0.14f, 0.06f), new Color(0.95f, 0.2f, 0.2f), 0.5f, 0f, true);
            return root;
        }

        /// <summary>Green-yellow auto-rickshaw, +Z forward, root at ground.</summary>
        public static GameObject Auto()
        {
            var root = new GameObject("TrafficAuto");
            ShadowBlob(root.transform, 1.35f, 2.5f);
            var green = new Color(0.18f, 0.52f, 0.28f);
            var yellow = new Color(0.95f, 0.78f, 0.18f);
            Box(root.transform, "Cab", new Vector3(0f, 1.15f, -0.3f), new Vector3(1.2f, 1.0f, 1.6f), green, 0.5f, 0.1f);
            Box(root.transform, "Roof", new Vector3(0f, 1.72f, -0.25f), new Vector3(1.25f, 0.12f, 1.7f), yellow, 0.4f);
            Box(root.transform, "Front", new Vector3(0f, 0.9f, 0.95f), new Vector3(1.0f, 0.7f, 0.4f), yellow, 0.5f, 0.1f);
            Box(root.transform, "Windshield", new Vector3(0f, 1.36f, 0.96f), new Vector3(0.9f, 0.48f, 0.05f), new Color(0.12f, 0.18f, 0.24f), 0.9f);
            Ball(root.transform, "Head", new Vector3(0f, 0.95f, 1.2f), 0.12f, new Color(1f, 0.95f, 0.7f), 0.5f, 0f, true);
            foreach (var p in new[] { new Vector3(0f, 0.3f, 0.95f), new Vector3(-0.6f, 0.3f, -0.7f), new Vector3(0.6f, 0.3f, -0.7f) })
            {
                var w = Cyl(root.transform, "Wheel", p, 0.3f, 0.12f, new Color(0.12f, 0.12f, 0.12f), 0.1f);
                w.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            return root;
        }

        /// <summary>City bus, +Z forward, root at ground.</summary>
        public static GameObject Bus(Color body)
        {
            var root = new GameObject("TrafficBus");
            ShadowBlob(root.transform, 2.55f, 9.2f);
            Box(root.transform, "Body", new Vector3(0f, 1.6f, 0f), new Vector3(2.4f, 2.2f, 9f), body, 0.55f, 0.12f);
            Box(root.transform, "Skirt", new Vector3(0f, 0.6f, 0f), new Vector3(2.42f, 0.4f, 9f), new Color(0.95f, 0.95f, 0.95f), 0.45f);
            var glass = new Color(0.12f, 0.18f, 0.24f);
            Box(root.transform, "GlassF", new Vector3(0f, 2.0f, 4.51f), new Vector3(2.0f, 0.9f, 0.06f), glass, 0.9f);
            Box(root.transform, "GlassSide", new Vector3(0f, 2.05f, -0.2f), new Vector3(2.44f, 0.78f, 7.6f), glass, 0.9f);
            Box(root.transform, "HeadL", new Vector3(-0.85f, 0.85f, 4.52f), new Vector3(0.32f, 0.18f, 0.05f), new Color(1f, 0.95f, 0.7f), 0.5f, 0f, true);
            Box(root.transform, "HeadR", new Vector3(0.85f, 0.85f, 4.52f), new Vector3(0.32f, 0.18f, 0.05f), new Color(1f, 0.95f, 0.7f), 0.5f, 0f, true);
            foreach (var z in new[] { 3f, -1.5f, -3f })
            {
                var wl = Cyl(root.transform, "WheelL", new Vector3(-1.05f, 0.45f, z), 0.45f, 0.26f, new Color(0.12f, 0.12f, 0.12f), 0.1f);
                wl.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var wr = Cyl(root.transform, "WheelR", new Vector3(1.05f, 0.45f, z), 0.45f, 0.26f, new Color(0.12f, 0.12f, 0.12f), 0.1f);
                wr.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            return root;
        }

        /// <summary>Commuter scooter, +Z forward, root at ground.</summary>
        public static GameObject Scooter(Color body)
        {
            var root = new GameObject("TrafficScooter");
            ShadowBlob(root.transform, 0.75f, 1.75f);
            Box(root.transform, "Floor", new Vector3(0f, 0.3f, 0.1f), new Vector3(0.42f, 0.08f, 0.55f), body, 0.58f, 0.15f);
            Box(root.transform, "Column", new Vector3(0f, 0.55f, 0.62f), new Vector3(0.4f, 0.55f, 0.1f), body, 0.58f, 0.15f);
            Box(root.transform, "Rear", new Vector3(0f, 0.5f, -0.45f), new Vector3(0.36f, 0.3f, 0.62f), body, 0.58f, 0.15f);
            Box(root.transform, "Seat", new Vector3(0f, 0.74f, -0.28f), new Vector3(0.32f, 0.1f, 0.55f), new Color(0.12f, 0.12f, 0.14f));
            Box(root.transform, "Head", new Vector3(0f, 0.85f, 0.68f), new Vector3(0.14f, 0.1f, 0.05f), new Color(1f, 0.95f, 0.7f), 0.5f, 0f, true);
            var wf = Cyl(root.transform, "WheelF", new Vector3(0f, 0.28f, 0.66f), 0.28f, 0.12f, new Color(0.12f, 0.12f, 0.12f), 0.1f);
            wf.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var wr = Cyl(root.transform, "WheelR", new Vector3(0f, 0.28f, -0.66f), 0.28f, 0.12f, new Color(0.12f, 0.12f, 0.12f), 0.1f);
            wr.localRotation = Quaternion.Euler(0f, 0f, 90f);
            return root;
        }

        /// <summary>Walking person: torso, head + hair, arms, legs, shoes and blob shadow. Root at feet.</summary>
        public static GameObject Person(Color shirt, Color pants, Color skin)
        {
            var root = new GameObject("Person");
            ShadowBlob(root.transform, 0.45f, 0.45f);
            Box(root.transform, "Torso", new Vector3(0f, 1.15f, 0f), new Vector3(0.34f, 0.55f, 0.2f), shirt);
            Ball(root.transform, "Head", new Vector3(0f, 1.58f, 0f), 0.13f, skin);
            Ball(root.transform, "Hair", new Vector3(0f, 1.63f, -0.02f), 0.125f, new Color(0.14f, 0.11f, 0.09f));
            Box(root.transform, "LegL", new Vector3(-0.09f, 0.4f, 0f), new Vector3(0.13f, 0.8f, 0.16f), pants);
            Box(root.transform, "LegR", new Vector3(0.09f, 0.4f, 0f), new Vector3(0.13f, 0.8f, 0.16f), pants);
            Box(root.transform, "ArmL", new Vector3(-0.24f, 1.12f, 0f), new Vector3(0.1f, 0.5f, 0.12f), shirt);
            Box(root.transform, "ArmR", new Vector3(0.24f, 1.12f, 0f), new Vector3(0.1f, 0.5f, 0.12f), shirt);
            return root;
        }

        /// <summary>Tall pulsing destination beacon with ground ring. Root at ground.</summary>
        public static GameObject Beacon(Color c)
        {
            var root = new GameObject("Beacon");
            Cyl(root.transform, "Ring", new Vector3(0f, 0.06f, 0f), 1.85f, 0.08f, c, 0.4f, 0f, true);
            Cyl(root.transform, "Column", new Vector3(0f, 3f, 0f), 0.65f, 6f, new Color(c.r, c.g, c.b, 1f) * 0.7f + Color.white * 0.15f, 0.3f, 0f, true);
            Ball(root.transform, "Top", new Vector3(0f, 6.2f, 0f), 0.55f, c, 0.5f, 0f, true);
            return root;
        }

        /// <summary>Detailed insulated food delivery package (lid, handle, trim, receipt label).</summary>
        public static GameObject Package()
        {
            var root = new GameObject("FoodPackage");
            Box(root.transform, "Box", Vector3.zero, new Vector3(0.28f, 0.24f, 0.24f), new Color(0.95f, 0.46f, 0.12f), 0.32f);
            Box(root.transform, "Lid", new Vector3(0f, 0.11f, 0f), new Vector3(0.30f, 0.04f, 0.26f), new Color(0.16f, 0.18f, 0.22f), 0.3f);
            Box(root.transform, "Handle", new Vector3(0f, 0.15f, 0f), new Vector3(0.12f, 0.03f, 0.04f), new Color(0.14f, 0.15f, 0.18f));
            Box(root.transform, "Strap", new Vector3(0f, 0f, 0f), new Vector3(0.30f, 0.05f, 0.26f), new Color(0.18f, 0.2f, 0.24f));
            Box(root.transform, "ReceiptTag", new Vector3(0f, 0.04f, 0.125f), new Vector3(0.14f, 0.09f, 0.01f), new Color(0.97f, 0.96f, 0.92f));
            return root;
        }

        /// <summary>Pooled lightweight particle burst for pickup / delivery / reward feedback.</summary>
        public static void SpawnBurst(Vector3 worldPos, Color color)
        {
            var ps = BurstPool[burstCursor];
            burstCursor = (burstCursor + 1) % BurstPool.Length;

            if (ps == null)
            {
                var go = new GameObject("VFX_Burst_" + burstCursor);
                ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.duration = 0.5f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6.0f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
                main.gravityModifier = 0.6f;
                main.playOnAwake = false;
                main.maxParticles = 24;

                var emission = ps.emission;
                emission.enabled = true;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.4f;

                var sizeOverLife = ps.sizeOverLifetime;
                sizeOverLife.enabled = true;
                sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = Mat(color, 0.2f, 0f, true);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                BurstPool[(burstCursor + BurstPool.Length - 1) % BurstPool.Length] = ps;
            }

            var m = ps.main;
            m.startColor = color;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (r != null) r.sharedMaterial = Mat(color, 0.2f, 0f, true);
            ps.transform.position = worldPos;
            ps.Clear();
            ps.Play();
        }
    }
}
