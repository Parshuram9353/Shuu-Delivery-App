using System.Collections.Generic;
using UnityEngine;

namespace FoodDelivery.Core
{
    /// <summary>
    /// Runtime low-poly mesh construction for traffic, pedestrians, mission
    /// markers and the delivery package. Mirrors the editor generators' flat,
    /// colourful style using Unity primitives, so no scene assets are required.
    /// </summary>
    public static class RuntimeKit
    {
        static readonly Dictionary<Color, Material> Mats = new Dictionary<Color, Material>();

        public static Material Mat(Color c)
        {
            if (Mats.TryGetValue(c, out var m)) return m;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader);
            m.name = "RuntimeKit_" + ColorUtility.ToHtmlStringRGB(c);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            Mats[c] = m;
            return m;
        }

        /// <summary>Child box on a parent; no collider, no shadows (mobile-cheap).</summary>
        public static Transform Box(Transform parent, string name, Vector3 localPos, Vector3 size, Color c)
        {
            var p = Primitive(parent, name, localPos, PrimitiveType.Cube, c);
            p.localScale = size;
            return p;
        }

        public static Transform Cyl(Transform parent, string name, Vector3 localPos, float radius, float height, Color c)
        {
            var p = Primitive(parent, name, localPos, PrimitiveType.Cylinder, c);
            // Unity cylinder primitive is 2 units tall with radius 0.5.
            p.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            return p;
        }

        public static Transform Ball(Transform parent, string name, Vector3 localPos, float radius, Color c)
        {
            var p = Primitive(parent, name, localPos, PrimitiveType.Sphere, c);
            p.localScale = Vector3.one * radius * 2f;
            return p;
        }

        static Transform Primitive(Transform parent, string name, Vector3 localPos, PrimitiveType type, Color c)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            foreach (var r in go.GetComponents<Renderer>())
            {
                r.sharedMaterial = Mat(c);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        // ---------------- assembled props ----------------

        /// <summary>Colourful Indian hatchback, ~9 boxes, +Z forward, root at ground.</summary>
        public static GameObject Car(Color body)
        {
            var root = new GameObject("TrafficCar");
            Box(root.transform, "Body", new Vector3(0f, 0.55f, 0f), new Vector3(1.7f, 0.55f, 3.9f), body);
            Box(root.transform, "Cabin", new Vector3(0f, 1.05f, -0.2f), new Vector3(1.55f, 0.5f, 2.0f), body);
            Box(root.transform, "GlassF", new Vector3(0f, 1.05f, 0.85f), new Vector3(1.4f, 0.4f, 0.06f), new Color(0.15f, 0.2f, 0.25f));
            Box(root.transform, "GlassB", new Vector3(0f, 1.05f, -1.25f), new Vector3(1.4f, 0.4f, 0.06f), new Color(0.15f, 0.2f, 0.25f));
            foreach (var w in new[] { new Vector2(-0.8f, 1.25f), new Vector2(0.8f, 1.25f), new Vector2(-0.8f, -1.25f), new Vector2(0.8f, -1.25f) })
                Cyl(root.transform, "Wheel", new Vector3(w.x, 0.32f, w.y), 0.32f, 0.2f, new Color(0.12f, 0.12f, 0.12f));
            Box(root.transform, "HeadL", new Vector3(-0.55f, 0.6f, 1.96f), new Vector3(0.3f, 0.15f, 0.06f), new Color(1f, 0.95f, 0.7f));
            Box(root.transform, "HeadR", new Vector3(0.55f, 0.6f, 1.96f), new Vector3(0.3f, 0.15f, 0.06f), new Color(1f, 0.95f, 0.7f));
            return root;
        }

        /// <summary>Green-yellow auto-rickshaw, +Z forward, root at ground.</summary>
        public static GameObject Auto()
        {
            var root = new GameObject("TrafficAuto");
            var green = new Color(0.2f, 0.55f, 0.3f);
            var yellow = new Color(0.95f, 0.8f, 0.15f);
            Box(root.transform, "Cab", new Vector3(0f, 1.15f, -0.3f), new Vector3(1.2f, 1.0f, 1.6f), green);
            Box(root.transform, "Roof", new Vector3(0f, 1.72f, -0.25f), new Vector3(1.25f, 0.1f, 1.7f), yellow);
            Box(root.transform, "Front", new Vector3(0f, 0.9f, 0.95f), new Vector3(1.0f, 0.7f, 0.4f), yellow);
            Ball(root.transform, "Head", new Vector3(0f, 0.95f, 1.2f), 0.12f, new Color(1f, 0.95f, 0.7f));
            Cyl(root.transform, "WheelF", new Vector3(0f, 0.3f, 0.95f), 0.3f, 0.12f, new Color(0.12f, 0.12f, 0.12f));
            Cyl(root.transform, "WheelL", new Vector3(-0.6f, 0.3f, -0.7f), 0.3f, 0.12f, new Color(0.12f, 0.12f, 0.12f));
            Cyl(root.transform, "WheelR", new Vector3(0.6f, 0.3f, -0.7f), 0.3f, 0.12f, new Color(0.12f, 0.12f, 0.12f));
            return root;
        }

        /// <summary>City bus, +Z forward, root at ground.</summary>
        public static GameObject Bus(Color body)
        {
            var root = new GameObject("TrafficBus");
            Box(root.transform, "Body", new Vector3(0f, 1.6f, 0f), new Vector3(2.4f, 2.2f, 9f), body);
            Box(root.transform, "Skirt", new Vector3(0f, 0.6f, 0f), new Vector3(2.42f, 0.4f, 9f), new Color(0.95f, 0.95f, 0.95f));
            Box(root.transform, "GlassF", new Vector3(0f, 2.0f, 4.51f), new Vector3(2.0f, 0.9f, 0.06f), new Color(0.15f, 0.2f, 0.25f));
            foreach (var z in new[] { 3f, -1.5f, -3f })
            {
                Cyl(root.transform, "WheelL", new Vector3(-1.05f, 0.45f, z), 0.45f, 0.26f, new Color(0.12f, 0.12f, 0.12f));
                Cyl(root.transform, "WheelR", new Vector3(1.05f, 0.45f, z), 0.45f, 0.26f, new Color(0.12f, 0.12f, 0.12f));
            }
            return root;
        }

        /// <summary>Commuter scooter, +Z forward, root at ground.</summary>
        public static GameObject Scooter(Color body)
        {
            var root = new GameObject("TrafficScooter");
            Box(root.transform, "Floor", new Vector3(0f, 0.3f, 0.1f), new Vector3(0.42f, 0.08f, 0.55f), body);
            Box(root.transform, "Column", new Vector3(0f, 0.55f, 0.62f), new Vector3(0.4f, 0.55f, 0.1f), body);
            Box(root.transform, "Rear", new Vector3(0f, 0.5f, -0.45f), new Vector3(0.36f, 0.3f, 0.62f), body);
            Box(root.transform, "Seat", new Vector3(0f, 0.74f, -0.28f), new Vector3(0.32f, 0.1f, 0.55f), new Color(0.1f, 0.1f, 0.1f));
            Cyl(root.transform, "WheelF", new Vector3(0f, 0.28f, 0.66f), 0.28f, 0.12f, new Color(0.12f, 0.12f, 0.12f));
            Cyl(root.transform, "WheelR", new Vector3(0f, 0.28f, -0.66f), 0.28f, 0.12f, new Color(0.12f, 0.12f, 0.12f));
            return root;
        }

        /// <summary>Walking person: capsule body, head, legs. Root at feet.</summary>
        public static GameObject Person(Color shirt, Color pants, Color skin)
        {
            var root = new GameObject("Person");
            Box(root.transform, "Torso", new Vector3(0f, 1.15f, 0f), new Vector3(0.34f, 0.55f, 0.2f), shirt);
            Ball(root.transform, "Head", new Vector3(0f, 1.58f, 0f), 0.13f, skin);
            Box(root.transform, "LegL", new Vector3(-0.09f, 0.4f, 0f), new Vector3(0.13f, 0.8f, 0.16f), pants);
            Box(root.transform, "LegR", new Vector3(0.09f, 0.4f, 0f), new Vector3(0.13f, 0.8f, 0.16f), pants);
            Box(root.transform, "ArmL", new Vector3(-0.24f, 1.12f, 0f), new Vector3(0.1f, 0.5f, 0.12f), shirt);
            Box(root.transform, "ArmR", new Vector3(0.24f, 1.12f, 0f), new Vector3(0.1f, 0.5f, 0.12f), shirt);
            return root;
        }

        /// <summary>Tall pulsing destination beacon. Root at ground.</summary>
        public static GameObject Beacon(Color c)
        {
            var root = new GameObject("Beacon");
            Cyl(root.transform, "Column", new Vector3(0f, 3f, 0f), 0.8f, 6f, new Color(c.r, c.g, c.b, 1f) * 0.6f + Color.white * 0.15f);
            Ball(root.transform, "Top", new Vector3(0f, 6.2f, 0f), 0.5f, c);
            return root;
        }

        /// <summary>The delivery food package (insulated cube with strap).</summary>
        public static GameObject Package()
        {
            var root = new GameObject("FoodPackage");
            Box(root.transform, "Box", Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), new Color(0.95f, 0.45f, 0.1f));
            Box(root.transform, "Strap", new Vector3(0f, 0f, 0f), new Vector3(0.26f, 0.05f, 0.26f), new Color(0.2f, 0.2f, 0.2f));
            return root;
        }
    }
}
