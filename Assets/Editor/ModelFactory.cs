using UnityEditor;
using UnityEngine;
using FoodDelivery.Audio;
using FoodDelivery.Player;
using FoodDelivery.Vehicle;

namespace FoodDelivery.Editor
{
    /// <summary>
    /// Builds the playable scooter and rider as original low-poly models and saves
    /// them as prefabs. Meshes are saved as assets so prefabs stay valid on reload.
    /// </summary>
    public static class ModelFactory
    {
        public const string MeshFolder = "Assets/Generated/Meshes";
        public const string PrefabFolder = "Assets/Generated/Prefabs";
        const int LayerVehicle = 9;
        const int LayerPlayer = 10;

        public static GameObject MeshObject(string name, MeshBuilder mb, int layer, Transform parent = null)
        {
            var go = new GameObject(name);
            go.layer = layer;
            if (parent != null) go.transform.SetParent(parent, false);

            var mesh = mb.Build(name);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{MeshFolder}/{name}.asset");
            AssetDatabase.CreateAsset(mesh, path);

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mb.Materials;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            return go;
        }

        static Material M(string name) => Palette.Get(name);

        // ---------------- Scooter ----------------

        /// <summary>Step-through Indian-style scooter. Root at ground, +Z forward.</summary>
        public static GameObject BuildScooter()
        {
            var root = new GameObject("Scooter");
            root.layer = LayerVehicle;

            var leanRoot = new GameObject("LeanRoot").transform;
            leanRoot.SetParent(root.transform, false);

            // Body
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 0.30f, 0.10f), new Vector3(0.42f, 0.06f, 0.55f), M("ScooterTeal"));          // floorboard
            mb.AddBox(new Vector3(0f, 0.55f, 0.62f), new Vector3(0.40f, 0.55f, 0.10f), Quaternion.Euler(-12f, 0f, 0f), M("ScooterTeal")); // apron
            mb.AddCylinder(new Vector3(0f, 0.82f, 0.55f), 0.04f, 0.04f, 0.5f, 8, Quaternion.Euler(-15f, 0f, 0f), M("MetalSilver")); // column
            mb.AddCylinder(new Vector3(0f, 1.02f, 0.50f), 0.03f, 0.03f, 0.56f, 8, Quaternion.Euler(0f, 0f, 90f), M("MetalSilver")); // handlebar
            mb.AddCylinder(new Vector3(-0.27f, 1.02f, 0.50f), 0.045f, 0.045f, 0.10f, 8, Quaternion.Euler(0f, 0f, 90f), M("SeatBlack")); // grip L
            mb.AddCylinder(new Vector3(0.27f, 1.02f, 0.50f), 0.045f, 0.045f, 0.10f, 8, Quaternion.Euler(0f, 0f, 90f), M("SeatBlack")); // grip R
            mb.AddBox(new Vector3(0f, 0.86f, 0.67f), new Vector3(0.16f, 0.12f, 0.06f), M("Headlight"));            // headlight
            mb.AddBox(new Vector3(-0.14f, 0.86f, 0.66f), new Vector3(0.06f, 0.06f, 0.04f), M("IndicatorAmber"));  // front ind L
            mb.AddBox(new Vector3(0.14f, 0.86f, 0.66f), new Vector3(0.06f, 0.06f, 0.04f), M("IndicatorAmber"));   // front ind R
            mb.AddBox(new Vector3(0f, 1.03f, 0.56f), new Vector3(0.14f, 0.06f, 0.08f), Quaternion.Euler(-25f, 0f, 0f), M("SeatBlack")); // dash cluster
            mb.AddBox(new Vector3(0f, 1.13f, 0.60f), new Vector3(0.24f, 0.16f, 0.02f), Quaternion.Euler(-22f, 0f, 0f), M("GlassDark")); // windscreen
            mb.AddBox(new Vector3(0f, 0.44f, 0.66f), new Vector3(0.16f, 0.08f, 0.42f), Quaternion.Euler(8f, 0f, 0f), M("ScooterTeal")); // front fender
            mb.AddBox(new Vector3(0f, 0.50f, -0.45f), new Vector3(0.36f, 0.30f, 0.62f), M("ScooterTeal"));        // rear body
            mb.AddCylinder(new Vector3(0f, 0.62f, -0.45f), 0.18f, 0.18f, 0.36f, 10, Quaternion.Euler(0f, 0f, 90f), M("ScooterTeal")); // rounded top
            mb.AddBox(new Vector3(0f, 0.74f, -0.28f), new Vector3(0.32f, 0.10f, 0.55f), M("SeatBlack"));           // seat
            mb.AddBox(new Vector3(0f, 0.40f, -0.66f), new Vector3(0.16f, 0.08f, 0.36f), M("ScooterTeal"));        // rear fender
            mb.AddBox(new Vector3(0f, 0.60f, -0.78f), new Vector3(0.14f, 0.08f, 0.04f), M("Taillight"));            // taillight
            mb.AddBox(new Vector3(-0.12f, 0.60f, -0.77f), new Vector3(0.05f, 0.06f, 0.04f), M("IndicatorAmber")); // rear ind L
            mb.AddBox(new Vector3(0.12f, 0.60f, -0.77f), new Vector3(0.05f, 0.06f, 0.04f), M("IndicatorAmber"));  // rear ind R
            mb.AddBox(new Vector3(0f, 0.44f, -0.82f), new Vector3(0.18f, 0.10f, 0.02f), M("SignWhite"));            // number plate
            mb.AddCylinder(new Vector3(0.16f, 0.28f, -0.45f), 0.045f, 0.045f, 0.5f, 8, Quaternion.Euler(90f, 0f, 0f), M("MetalChrome")); // exhaust
            mb.AddCylinder(new Vector3(-0.14f, 0.38f, -0.52f), 0.025f, 0.025f, 0.24f, 6, Quaternion.Euler(15f, 0f, 0f), M("MetalSilver")); // rear shock
            mb.AddCylinder(new Vector3(0f, 0.80f, -0.62f), 0.02f, 0.02f, 0.30f, 6, Quaternion.Euler(0f, 0f, 90f), M("MetalChrome")); // grab rail
            // Mirrors
            mb.AddCylinder(new Vector3(-0.30f, 1.10f, 0.48f), 0.015f, 0.015f, 0.16f, 6, Quaternion.Euler(0f, 0f, 20f), M("MetalDark"));
            mb.AddCylinder(new Vector3(0.30f, 1.10f, 0.48f), 0.015f, 0.015f, 0.16f, 6, Quaternion.Euler(0f, 0f, -20f), M("MetalDark"));
            mb.AddBox(new Vector3(-0.33f, 1.19f, 0.48f), new Vector3(0.10f, 0.07f, 0.02f), M("GlassDark"));
            mb.AddBox(new Vector3(0.33f, 1.19f, 0.48f), new Vector3(0.10f, 0.07f, 0.02f), M("GlassDark"));
            MeshObject("ScooterBody", mb, LayerVehicle, leanRoot);

            // Front fork + wheel
            var fork = new GameObject("FrontFork").transform;
            fork.SetParent(leanRoot, false);
            fork.localPosition = new Vector3(0f, 0f, 0.66f);
            var fmb = new MeshBuilder();
            fmb.AddCylinder(new Vector3(-0.08f, 0.36f, -0.02f), 0.025f, 0.025f, 0.34f, 6, Quaternion.Euler(10f, 0f, 0f), M("MetalSilver"));
            fmb.AddCylinder(new Vector3(0.08f, 0.36f, -0.02f), 0.025f, 0.025f, 0.34f, 6, Quaternion.Euler(10f, 0f, 0f), M("MetalSilver"));
            MeshObject("ScooterFork", fmb, LayerVehicle, fork);

            var frontWheel = BuildWheel("FrontWheel", LayerVehicle);
            frontWheel.transform.SetParent(fork, false);
            frontWheel.transform.localPosition = new Vector3(0f, 0.23f, 0f);

            var rearWheel = BuildWheel("RearWheel", LayerVehicle);
            rearWheel.transform.SetParent(leanRoot, false);
            rearWheel.transform.localPosition = new Vector3(0f, 0.23f, -0.66f);

            // Anchors
            var seat = new GameObject("SeatAnchor").transform;
            seat.SetParent(root.transform, false);
            seat.localPosition = new Vector3(0f, -0.10f, -0.13f);

            var dismount = new GameObject("DismountPoint").transform;
            dismount.SetParent(root.transform, false);
            dismount.localPosition = new Vector3(-0.85f, 0f, -0.2f);

            // Physics + components
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.55f, 0f);
            col.size = new Vector3(0.6f, 0.9f, 1.8f);

            root.AddComponent<Rigidbody>();
            var controller = root.AddComponent<MotorcycleController>();
            controller.frontWheelVisual = frontWheel.transform;
            controller.rearWheelVisual = rearWheel.transform;
            controller.frontForkVisual = fork;
            controller.leanRoot = leanRoot;
            controller.seatAnchor = seat;
            controller.dismountPoint = dismount;
            controller.groundMask = (1 << 8) | (1 << 0);
            root.AddComponent<VehicleAudio>();

            return root;
        }

        static GameObject BuildWheel(string name, int layer)
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(Vector3.zero, 0.28f, 0.28f, 0.13f, 14, Quaternion.Euler(0f, 0f, 90f), M("TireDark"));
            mb.AddCylinder(Vector3.zero, 0.18f, 0.18f, 0.14f, 10, Quaternion.Euler(0f, 0f, 90f), M("HubSilver"));
            mb.AddCylinder(Vector3.zero, 0.08f, 0.08f, 0.155f, 8, Quaternion.Euler(0f, 0f, 90f), M("MetalDark"));
            return MeshObject(name, mb, layer);
        }

        // ---------------- Rider ----------------

        /// <summary>Delivery rider: helmet, orange jacket, backpack. Root at feet.</summary>
        public static GameObject BuildRider()
        {
            var root = new GameObject("Rider");
            root.layer = LayerPlayer;

            var hips = Joint(root.transform, "Hips", new Vector3(0f, 0.95f, 0f));
            var torso = Joint(hips, "Torso", new Vector3(0f, 0.18f, 0f));
            var neck = Joint(torso, "Neck", new Vector3(0f, 0.32f, 0f));
            var shoulderL = Joint(torso, "ShoulderL", new Vector3(-0.24f, 0.26f, 0f));
            var shoulderR = Joint(torso, "ShoulderR", new Vector3(0.24f, 0.26f, 0f));
            var elbowL = Joint(shoulderL, "ElbowL", new Vector3(0f, -0.28f, 0f));
            var elbowR = Joint(shoulderR, "ElbowR", new Vector3(0f, -0.28f, 0f));
            var hipL = Joint(hips, "HipL", new Vector3(-0.11f, -0.05f, 0f));
            var hipR = Joint(hips, "HipR", new Vector3(0.11f, -0.05f, 0f));
            var kneeL = Joint(hipL, "KneeL", new Vector3(0f, -0.42f, 0f));
            var kneeR = Joint(hipR, "KneeR", new Vector3(0f, -0.42f, 0f));

            // Pelvis
            var mb = new MeshBuilder();
            mb.AddBox(Vector3.zero, new Vector3(0.30f, 0.18f, 0.18f), M("PantsNavy"));
            MeshObject("RiderPelvis", mb, LayerPlayer, hips);

            // Torso + delivery uniform jacket + collar + reflective strips + detailed thermal backpack
            mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 0.10f, 0f), new Vector3(0.37f, 0.41f, 0.23f), M("JacketOrange"));
            mb.AddBox(new Vector3(0f, 0.31f, 0f), new Vector3(0.22f, 0.06f, 0.18f), M("FoodBagTrim")); // collar
            mb.AddBox(new Vector3(0f, 0.12f, 0.12f), new Vector3(0.32f, 0.06f, 0.01f), M("JacketWhite")); // reflective chest strip
            mb.AddBox(new Vector3(0f, 0.00f, 0.12f), new Vector3(0.32f, 0.04f, 0.01f), M("FoodBagTrim")); // waist trim
            // Insulated delivery backpack
            mb.AddBox(new Vector3(0f, 0.11f, -0.21f), new Vector3(0.34f, 0.39f, 0.20f), M("BackpackOrange"));
            mb.AddBox(new Vector3(0f, 0.29f, -0.21f), new Vector3(0.35f, 0.06f, 0.21f), M("FoodBagTrim")); // top lid
            mb.AddBox(new Vector3(0f, 0.33f, -0.21f), new Vector3(0.14f, 0.03f, 0.04f), M("MetalDark")); // top handle
            mb.AddBox(new Vector3(0f, 0.13f, -0.315f), new Vector3(0.22f, 0.14f, 0.01f), M("JacketWhite")); // rear reflective badge
            mb.AddBox(new Vector3(0f, 0.03f, -0.315f), new Vector3(0.28f, 0.04f, 0.01f), M("FoodBagTrim")); // lower trim
            mb.AddBox(new Vector3(-0.18f, 0.08f, -0.21f), new Vector3(0.03f, 0.18f, 0.12f), M("FoodBagTrim")); // side pocket L
            mb.AddBox(new Vector3(0.18f, 0.08f, -0.21f), new Vector3(0.03f, 0.18f, 0.12f), M("FoodBagTrim"));  // side pocket R
            mb.AddBox(new Vector3(-0.10f, 0.16f, 0.02f), new Vector3(0.05f, 0.30f, 0.25f), M("FoodBagTrim")); // strap L
            mb.AddBox(new Vector3(0.10f, 0.16f, 0.02f), new Vector3(0.05f, 0.30f, 0.25f), M("FoodBagTrim"));  // strap R
            MeshObject("RiderTorso", mb, LayerPlayer, torso);

            // Head + full-face stylized helmet + visor + chin guard + spoiler
            mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 0.10f, 0f), new Vector3(0.19f, 0.21f, 0.19f), M("SkinTan"));
            mb.AddSphere(new Vector3(0f, 0.16f, 0f), 0.15f, 6, 10, M("HelmetWhite"));
            mb.AddBox(new Vector3(0f, 0.06f, 0.09f), new Vector3(0.18f, 0.07f, 0.08f), M("HelmetWhite")); // chin guard
            mb.AddBox(new Vector3(0f, 0.13f, 0.115f), new Vector3(0.19f, 0.09f, 0.03f), M("HelmetVisor"));
            mb.AddBox(new Vector3(0f, 0.30f, -0.01f), new Vector3(0.05f, 0.03f, 0.22f), M("ScooterRed")); // helmet stripe
            mb.AddBox(new Vector3(0f, 0.22f, -0.14f), new Vector3(0.12f, 0.04f, 0.06f), Quaternion.Euler(-15f, 0f, 0f), M("FoodBagTrim")); // rear vent
            MeshObject("RiderHead", mb, LayerPlayer, neck);

            // Arms + riding gloves
            mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, -0.14f, 0f), new Vector3(0.105f, 0.28f, 0.105f), M("JacketOrange"));
            MeshObject("RiderUpperArmL", mb, LayerPlayer, shoulderL);
            MeshObject("RiderUpperArmR", mb, LayerPlayer, shoulderR);

            mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, -0.12f, 0f), new Vector3(0.09f, 0.24f, 0.09f), M("SkinTan"));
            mb.AddBox(new Vector3(0f, -0.26f, 0f), new Vector3(0.10f, 0.08f, 0.10f), M("SeatBlack")); // glove
            MeshObject("RiderForearmL", mb, LayerPlayer, elbowL);
            MeshObject("RiderForearmR", mb, LayerPlayer, elbowR);

            // Legs + sneakers with white soles
            mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, -0.21f, 0f), new Vector3(0.135f, 0.42f, 0.145f), M("PantsNavy"));
            MeshObject("RiderThighL", mb, LayerPlayer, hipL);
            MeshObject("RiderThighR", mb, LayerPlayer, hipR);

            mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, -0.20f, 0f), new Vector3(0.115f, 0.40f, 0.125f), M("PantsNavy"));
            mb.AddBox(new Vector3(0f, -0.40f, 0.05f), new Vector3(0.125f, 0.06f, 0.24f), M("ShoeDark"));
            mb.AddBox(new Vector3(0f, -0.44f, 0.05f), new Vector3(0.13f, 0.03f, 0.25f), M("JacketWhite")); // sole
            MeshObject("RiderShinL", mb, LayerPlayer, kneeL);
            MeshObject("RiderShinR", mb, LayerPlayer, kneeR);

            root.AddComponent<CharacterController>();
            root.AddComponent<PlayerController>();
            var animator = root.AddComponent<RiderAnimator>();
            animator.hips = hips;
            animator.torso = torso;
            animator.neck = neck;
            animator.shoulderL = shoulderL;
            animator.shoulderR = shoulderR;
            animator.elbowL = elbowL;
            animator.elbowR = elbowR;
            animator.hipL = hipL;
            animator.hipR = hipR;
            animator.kneeL = kneeL;
            animator.kneeR = kneeR;

            return root;
        }

        static Transform Joint(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        // ---------------- Prefab saving ----------------

        public static void SavePrefabs()
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
            {
                System.IO.Directory.CreateDirectory(PrefabFolder);
                AssetDatabase.Refresh();
            }

            Save(BuildScooter(), $"{PrefabFolder}/Scooter.prefab");
            Save(BuildRider(), $"{PrefabFolder}/Rider.prefab");
            AssetDatabase.SaveAssets();
        }

        static void Save(GameObject go, string path)
        {
            if (System.IO.File.Exists(path)) AssetDatabase.DeleteAsset(path);
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }
    }
}
