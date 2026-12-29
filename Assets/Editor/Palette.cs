using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FoodDelivery.Editor
{
    /// <summary>
    /// The shared low-poly colour palette. Every material is a URP/Lit asset saved
    /// under Assets/Generated/Materials so static batching can merge the whole city
    /// into a handful of draw calls.
    /// </summary>
    public static class Palette
    {
        public const string Folder = "Assets/Generated/Materials";

        struct Def
        {
            public Color Color;
            public bool Emissive;
            public Def(string hex, bool emissive = false)
            {
                ColorUtility.TryParseHtmlString("#" + hex, out Color);
                Emissive = emissive;
            }
        }

        static readonly Dictionary<string, Def> Defs = new Dictionary<string, Def>
        {
            { "Asphalt", new Def("3a3f47") },
            { "RoadLineWhite", new Def("e8e8e0") },
            { "RoadLineYellow", new Def("f2c14e") },
            { "Sidewalk", new Def("9aa0a8") },
            { "Curb", new Def("7d838b") },
            { "Ground", new Def("6fae5c") },
            { "GroundDirt", new Def("b08a5a") },
            { "WallCream", new Def("f3e2c3") },
            { "WallPeach", new Def("f2b48c") },
            { "WallTeal", new Def("4fa3a5") },
            { "WallMustard", new Def("e0b64f") },
            { "WallPink", new Def("e88fa2") },
            { "WallWhite", new Def("f5f2ea") },
            { "WallBlue", new Def("7fa8d9") },
            { "WallLavender", new Def("b39ddb") },
            { "RoofSlab", new Def("8d9299") },
            { "Parapet", new Def("d8d2c4") },
            { "WindowGlass", new Def("274b57") },
            { "WindowFrame", new Def("f5f2ea") },
            { "DoorWood", new Def("7a5230") },
            { "DoorDark", new Def("3c4148") },
            { "AwningRed", new Def("d94f3d") },
            { "AwningGreen", new Def("3f8f5f") },
            { "AwningWhite", new Def("f5f2ea") },
            { "SignWhite", new Def("f8f6ef") },
            { "SignRed", new Def("c0392b") },
            { "SignBlue", new Def("2456a4") },
            { "SignGreen", new Def("1e7d4f") },
            { "SignYellow", new Def("f1c40f") },
            { "SignOrange", new Def("e67e22") },
            { "MetalDark", new Def("2f343b") },
            { "MetalSilver", new Def("b9bfc7") },
            { "MetalPole", new Def("565d66") },
            { "LampGlow", new Def("ffe9b0", true) },
            { "SignalBody", new Def("23272c") },
            { "SignalRed", new Def("ff3b30", true) },
            { "SignalYellow", new Def("ffcc00", true) },
            { "SignalGreen", new Def("34d058", true) },
            { "TreeTrunk", new Def("6d4c2f") },
            { "LeafA", new Def("3e8e4e") },
            { "LeafB", new Def("57a85e") },
            { "Hedge", new Def("2f6e3f") },
            { "BenchWood", new Def("8a5a33") },
            { "BenchMetal", new Def("3c4148") },
            { "WaterBlue", new Def("4aa3df") },
            { "PathStone", new Def("c9c2b2") },
            { "TireDark", new Def("1c1f24") },
            { "HubSilver", new Def("c4cad2") },
            { "ScooterTeal", new Def("2a9d8f") },
            { "ScooterRed", new Def("d64541") },
            { "SeatBlack", new Def("23262b") },
            { "PlasticDark", new Def("33383f") },
            { "Headlight", new Def("fff6d8", true) },
            { "Taillight", new Def("ff4444", true) },
            { "JacketOrange", new Def("f2762e") },
            { "JacketWhite", new Def("f5f2ea") },
            { "PantsNavy", new Def("2c3e66") },
            { "SkinTan", new Def("c98d5e") },
            { "HelmetWhite", new Def("f2f2ee") },
            { "HelmetVisor", new Def("1d2b33") },
            { "BackpackOrange", new Def("e8641f") },
            { "ShoeDark", new Def("23262b") },
            { "AutoYellow", new Def("f2c14e") },
            { "AutoGreen", new Def("2f6e3f") },
            { "AutoBlack", new Def("23262b") },
            { "CarWhite", new Def("eef0f2") },
            { "CarBlue", new Def("3d6fb5") },
            { "CarRed", new Def("c0392b") },
            { "CarGray", new Def("8d9299") },
            { "GlassDark", new Def("1d2b33") },
            { "CanopyWhite", new Def("f5f2ea") },
            { "CanopyRed", new Def("c0392b") },
            { "PumpRed", new Def("d64541") },
            { "PumpGreen", new Def("3f8f5f") },
            { "PumpWhite", new Def("f5f2ea") },
            { "BrickRed", new Def("a9553f") },
            { "TempleCream", new Def("f3e2c3") },
            { "TempleGold", new Def("e0b64f") },
            { "FlagSaffron", new Def("ff8c1a") },
            { "ConcreteGray", new Def("a7abb1") },
            { "SkeletonSteel", new Def("7d838b") },
            { "BillboardWhite", new Def("f8f6ef") },
            { "UmbrellaRed", new Def("d94f3d") },
            { "UmbrellaWhite", new Def("f5f2ea") },
            { "FruitOrange", new Def("f28c28") },
            { "FruitGreen", new Def("6fae5c") },
            { "CrateWood", new Def("a97c50") },
            { "BusBlue", new Def("2456a4") },
            { "BusWhite", new Def("f5f2ea") },
            { "ShrineRed", new Def("c0392b") },
        };

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static Material Get(string name)
        {
            if (Cache.TryGetValue(name, out var cached) && cached != null) return cached;

            string path = $"{Folder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                if (!Defs.TryGetValue(name, out var def))
                {
                    Debug.LogError($"Palette: unknown material '{name}'");
                    return null;
                }
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    Debug.LogError("Palette: URP/Lit shader not found. Is the URP package installed?");
                    return null;
                }
                mat = new Material(shader) { name = name };
                mat.SetColor("_BaseColor", def.Color);
                mat.SetFloat("_Smoothness", 0.12f);
                mat.SetFloat("_Metallic", 0f);
                if (def.Emissive)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", def.Color * 1.6f);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                AssetDatabase.CreateAsset(mat, path);
            }
            Cache[name] = mat;
            return mat;
        }

        public static void EnsureAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                System.IO.Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }
            foreach (var key in Defs.Keys) Get(key);
            AssetDatabase.SaveAssets();
        }

        public static void ClearCache() => Cache.Clear();
    }
}
