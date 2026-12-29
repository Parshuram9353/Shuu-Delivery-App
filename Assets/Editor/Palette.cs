using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FoodDelivery.Editor
{
    /// <summary>
    /// The shared stylized low-poly colour palette and procedural texture library.
    /// Every material is a URP/Lit asset saved under Assets/Generated/Materials so
    /// static batching and the SRP Batcher merge the city into minimal draw calls.
    /// </summary>
    public static class Palette
    {
        public const string Folder = "Assets/Generated/Materials";
        public const string TextureFolder = "Assets/Generated/Textures";

        enum TexKind { None, Asphalt, Sidewalk, Grass, Stucco, Wood, Brick }

        struct Def
        {
            public Color Color;
            public bool Emissive;
            public float EmissionBoost;
            public float Smoothness;
            public float Metallic;
            public TexKind Texture;
            public Vector2 Tiling;

            public Def(string hex, bool emissive = false, float smoothness = 0.18f, float metallic = 0f,
                TexKind texture = TexKind.None, float tiling = 1f, float emissionBoost = 1.9f)
            {
                ColorUtility.TryParseHtmlString("#" + hex, out Color);
                Emissive = emissive;
                EmissionBoost = emissionBoost;
                Smoothness = smoothness;
                Metallic = metallic;
                Texture = texture;
                Tiling = new Vector2(tiling, tiling);
            }
        }

        static readonly Dictionary<string, Def> Defs = new Dictionary<string, Def>
        {
            // Roads & terrain
            { "Asphalt", new Def("383e47", false, 0.14f, 0f, TexKind.Asphalt, 6f) },
            { "AsphaltDark", new Def("2b3038", false, 0.16f, 0f, TexKind.Asphalt, 4f) },
            { "RoadLineWhite", new Def("f0efe8", false, 0.22f) },
            { "RoadLineYellow", new Def("f5c542", false, 0.22f) },
            { "Sidewalk", new Def("a4aab3", false, 0.16f, 0f, TexKind.Sidewalk, 4f) },
            { "Curb", new Def("828891", false, 0.15f, 0f, TexKind.Sidewalk, 2f) },
            { "Ground", new Def("63ab52", false, 0.08f, 0f, TexKind.Grass, 12f) },
            { "GroundDirt", new Def("b08a5a", false, 0.08f, 0f, TexKind.Stucco, 4f) },
            { "PathStone", new Def("cfc7b6", false, 0.18f, 0f, TexKind.Sidewalk, 3f) },

            // Buildings
            { "WallCream", new Def("f5e5c8", false, 0.16f, 0f, TexKind.Stucco, 2f) },
            { "WallPeach", new Def("f4b68e", false, 0.16f, 0f, TexKind.Stucco, 2f) },
            { "WallTeal", new Def("4aa6a8", false, 0.18f, 0f, TexKind.Stucco, 2f) },
            { "WallMustard", new Def("e5ba50", false, 0.16f, 0f, TexKind.Stucco, 2f) },
            { "WallPink", new Def("eb92a5", false, 0.16f, 0f, TexKind.Stucco, 2f) },
            { "WallWhite", new Def("f7f4ec", false, 0.18f, 0f, TexKind.Stucco, 2f) },
            { "WallBlue", new Def("7ba6db", false, 0.18f, 0f, TexKind.Stucco, 2f) },
            { "WallLavender", new Def("b59ede", false, 0.16f, 0f, TexKind.Stucco, 2f) },
            { "RoofSlab", new Def("8e949c", false, 0.14f, 0f, TexKind.Stucco, 3f) },
            { "Parapet", new Def("dcd6c8", false, 0.16f) },
            { "WindowGlass", new Def("295463", false, 0.88f, 0.15f) },
            { "WindowGlowWarm", new Def("ffe4a8", true, 0.65f, 0f, TexKind.None, 1f, 0.7f) },
            { "WindowFrame", new Def("f7f4ec", false, 0.25f) },
            { "DoorWood", new Def("7f5532", false, 0.26f, 0f, TexKind.Wood, 2f) },
            { "DoorDark", new Def("383d45", false, 0.3f, 0.2f) },
            { "AwningRed", new Def("de4f3c", false, 0.22f) },
            { "AwningGreen", new Def("39945f", false, 0.22f) },
            { "AwningWhite", new Def("f7f4ec", false, 0.22f) },

            // Signage
            { "SignWhite", new Def("faf8f2", false, 0.35f) },
            { "SignRed", new Def("c9382b", false, 0.35f) },
            { "SignBlue", new Def("255bb0", false, 0.35f) },
            { "SignGreen", new Def("1c8252", false, 0.35f) },
            { "SignYellow", new Def("f5c714", false, 0.35f) },
            { "SignOrange", new Def("eb7d1e", false, 0.35f) },
            { "SignTeal", new Def("1c9690", false, 0.35f) },

            // Metals & lights
            { "MetalDark", new Def("2d3239", false, 0.52f, 0.75f) },
            { "MetalSilver", new Def("c2c8d1", false, 0.68f, 0.85f) },
            { "MetalChrome", new Def("e2e6ec", false, 0.86f, 0.92f) },
            { "MetalPole", new Def("586069", false, 0.45f, 0.65f) },
            { "LampGlow", new Def("fff0bd", true, 0.5f, 0f, TexKind.None, 1f, 2.2f) },
            { "SignalBody", new Def("21252a", false, 0.3f, 0.4f) },
            { "SignalRed", new Def("ff3b30", true, 0.4f, 0f, TexKind.None, 1f, 2.4f) },
            { "SignalYellow", new Def("ffcc00", true, 0.4f, 0f, TexKind.None, 1f, 2.4f) },
            { "SignalGreen", new Def("34d058", true, 0.4f, 0f, TexKind.None, 1f, 2.4f) },

            // Nature
            { "TreeTrunk", new Def("6d4c2f", false, 0.1f, 0f, TexKind.Wood, 2f) },
            { "LeafA", new Def("3b944d", false, 0.14f) },
            { "LeafB", new Def("59b060", false, 0.14f) },
            { "Hedge", new Def("2d7340", false, 0.12f, 0f, TexKind.Grass, 3f) },
            { "PlanterSoil", new Def("523a28", false, 0.06f, 0f, TexKind.Stucco, 2f) },
            { "FlowerPink", new Def("f06292", false, 0.25f) },
            { "FlowerYellow", new Def("ffd54f", false, 0.25f) },
            { "BenchWood", new Def("8f5d34", false, 0.26f, 0f, TexKind.Wood, 2f) },
            { "BenchMetal", new Def("3a3f46", false, 0.5f, 0.7f) },
            { "WaterBlue", new Def("45a8eb", false, 0.92f, 0.1f) },

            // Vehicles & Rider
            { "TireDark", new Def("1b1e23", false, 0.12f) },
            { "HubSilver", new Def("cbd1d9", false, 0.72f, 0.85f) },
            { "ScooterTeal", new Def("24a394", false, 0.62f, 0.18f) },
            { "ScooterRed", new Def("de4540", false, 0.62f, 0.18f) },
            { "SeatBlack", new Def("23262b", false, 0.24f) },
            { "PlasticDark", new Def("31363d", false, 0.28f) },
            { "Headlight", new Def("fff8dc", true, 0.7f, 0f, TexKind.None, 1f, 2.3f) },
            { "Taillight", new Def("ff3b3b", true, 0.6f, 0f, TexKind.None, 1f, 2.2f) },
            { "IndicatorAmber", new Def("ffaa22", true, 0.6f, 0f, TexKind.None, 1f, 1.6f) },
            { "JacketOrange", new Def("f57627", false, 0.28f) },
            { "JacketWhite", new Def("f7f4ec", false, 0.35f) },
            { "PantsNavy", new Def("2a3c66", false, 0.18f) },
            { "SkinTan", new Def("cc8f60", false, 0.22f) },
            { "HelmetWhite", new Def("f5f5f2", false, 0.72f, 0.1f) },
            { "HelmetVisor", new Def("18262e", false, 0.92f, 0.2f) },
            { "BackpackOrange", new Def("eb621a", false, 0.32f) },
            { "FoodBagTrim", new Def("20242a", false, 0.3f) },
            { "ShoeDark", new Def("212429", false, 0.24f) },

            // Traffic & props
            { "AutoYellow", new Def("f5c542", false, 0.55f, 0.1f) },
            { "AutoGreen", new Def("2c733f", false, 0.55f, 0.1f) },
            { "AutoBlack", new Def("23262b", false, 0.28f) },
            { "CarWhite", new Def("f0f2f5", false, 0.64f, 0.15f) },
            { "CarBlue", new Def("386eb8", false, 0.64f, 0.18f) },
            { "CarRed", new Def("c9382b", false, 0.64f, 0.18f) },
            { "CarGray", new Def("8d9299", false, 0.60f, 0.22f) },
            { "GlassDark", new Def("19262e", false, 0.90f, 0.15f) },
            { "CanopyWhite", new Def("f7f4ec", false, 0.35f) },
            { "CanopyRed", new Def("c9382b", false, 0.42f) },
            { "PumpRed", new Def("d94540", false, 0.52f, 0.15f) },
            { "PumpGreen", new Def("3b945f", false, 0.52f, 0.15f) },
            { "PumpWhite", new Def("f7f4ec", false, 0.45f) },
            { "BrickRed", new Def("ad543e", false, 0.14f, 0f, TexKind.Brick, 3f) },
            { "TempleCream", new Def("f5e4c4", false, 0.18f, 0f, TexKind.Stucco, 2f) },
            { "TempleGold", new Def("e6ba4a", false, 0.65f, 0.7f) },
            { "FlagSaffron", new Def("ff8c1a", false, 0.2f) },
            { "ConcreteGray", new Def("a8acb3", false, 0.14f, 0f, TexKind.Stucco, 3f) },
            { "SkeletonSteel", new Def("7d838b", false, 0.55f, 0.75f) },
            { "BillboardWhite", new Def("faf8f2", false, 0.35f) },
            { "UmbrellaRed", new Def("de4f3c", false, 0.22f) },
            { "UmbrellaWhite", new Def("f7f4ec", false, 0.22f) },
            { "FruitOrange", new Def("f58c24", false, 0.35f) },
            { "FruitGreen", new Def("6cb359", false, 0.35f) },
            { "CrateWood", new Def("ad7e50", false, 0.2f, 0f, TexKind.Wood, 2f) },
            { "BusBlue", new Def("2257a8", false, 0.58f, 0.15f) },
            { "BusWhite", new Def("f7f4ec", false, 0.55f, 0.1f) },
            { "ShrineRed", new Def("c9382b", false, 0.25f) },
        };

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static readonly Dictionary<TexKind, Texture2D> TexCache = new Dictionary<TexKind, Texture2D>();
        static readonly Dictionary<TexKind, Texture2D> NormCache = new Dictionary<TexKind, Texture2D>();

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
                ApplyProperties(mat, def);
                AssetDatabase.CreateAsset(mat, path);
            }
            Cache[name] = mat;
            return mat;
        }

        static void ApplyProperties(Material mat, Def def)
        {
            mat.SetColor("_BaseColor", def.Color);
            mat.SetFloat("_Smoothness", def.Smoothness);
            mat.SetFloat("_Metallic", def.Metallic);

            if (def.Texture != TexKind.None)
            {
                var tex = GetTexture(def.Texture);
                if (tex != null)
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetTextureScale("_BaseMap", def.Tiling);
                }
                var norm = GetNormalMap(def.Texture);
                if (norm != null)
                {
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_BumpMap", norm);
                    mat.SetTextureScale("_BumpMap", def.Tiling);
                    mat.SetFloat("_BumpScale", def.Texture == TexKind.Asphalt ? 0.55f : 0.40f);
                }
            }

            if (def.Emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", def.Color * def.EmissionBoost);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }

        static Texture2D GetTexture(TexKind kind)
        {
            if (kind == TexKind.None) return null;
            if (TexCache.TryGetValue(kind, out var cached) && cached != null) return cached;

            if (!AssetDatabase.IsValidFolder(TextureFolder))
            {
                Directory.CreateDirectory(TextureFolder);
                AssetDatabase.Refresh();
            }

            string path = $"{TextureFolder}/Tex_{kind}.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
            {
                tex = GenerateTexture(kind, 128);
                byte[] png = tex.EncodeToPNG();
                File.WriteAllBytes(path, png);
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.anisoLevel = 2;
                    importer.mipmapEnabled = true;
                    importer.textureCompression = TextureImporterCompression.Compressed;
                    importer.SaveAndReimport();
                }
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            TexCache[kind] = tex;
            return tex;
        }

        static Texture2D GetNormalMap(TexKind kind)
        {
            if (kind == TexKind.None) return null;
            if (NormCache.TryGetValue(kind, out var cached) && cached != null) return cached;

            if (!AssetDatabase.IsValidFolder(TextureFolder))
            {
                Directory.CreateDirectory(TextureFolder);
                AssetDatabase.Refresh();
            }

            string path = $"{TextureFolder}/Norm_{kind}.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
            {
                var heightTex = GenerateTexture(kind, 128);
                var src = heightTex.GetPixels();
                int size = 128;
                var normTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
                var norms = new Color[size * size];
                float strength = kind == TexKind.Brick || kind == TexKind.Sidewalk ? 2.6f : 1.8f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float hL = src[y * size + ((x - 1 + size) % size)].r;
                        float hR = src[y * size + ((x + 1) % size)].r;
                        float hD = src[((y - 1 + size) % size) * size + x].r;
                        float hU = src[((y + 1) % size) * size + x].r;
                        Vector3 n = new Vector3((hL - hR) * strength, (hD - hU) * strength, 1f).normalized;
                        norms[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    }
                }
                normTex.SetPixels(norms);
                normTex.Apply();
                File.WriteAllBytes(path, normTex.EncodeToPNG());
                Object.DestroyImmediate(heightTex);
                Object.DestroyImmediate(normTex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.anisoLevel = 2;
                    importer.mipmapEnabled = true;
                    importer.textureCompression = TextureImporterCompression.Compressed;
                    importer.SaveAndReimport();
                }
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            NormCache[kind] = tex;
            return tex;
        }

        static Texture2D GenerateTexture(TexKind kind, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color[size * size];
            var rng = new System.Random((int)kind * 997 + 13);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float v = 1f;
                    float noise = (float)rng.NextDouble();

                    switch (kind)
                    {
                        case TexKind.Asphalt:
                            v = 0.90f + noise * 0.16f;
                            if (noise > 0.97f) v = 1.08f;
                            else if (noise < 0.03f) v = 0.80f;
                            break;

                        case TexKind.Sidewalk:
                            bool seam = (x % 32 == 0) || (y % 32 == 0);
                            v = seam ? 0.82f : (0.94f + noise * 0.08f);
                            break;

                        case TexKind.Grass:
                            float wave = Mathf.Sin(x * 0.15f) * Mathf.Cos(y * 0.15f) * 0.05f;
                            v = 0.93f + noise * 0.10f + wave;
                            break;

                        case TexKind.Stucco:
                            v = 0.95f + noise * 0.07f;
                            break;

                        case TexKind.Wood:
                            float grain = Mathf.Sin((y + Mathf.Sin(x * 0.08f) * 4f) * 0.35f) * 0.06f;
                            v = 0.94f + grain + noise * 0.05f;
                            break;

                        case TexKind.Brick:
                            int row = y / 16;
                            int offset = (row % 2) * 16;
                            bool mortar = (y % 16 <= 1) || ((x + offset) % 32 <= 1);
                            v = mortar ? 0.80f : (0.94f + noise * 0.09f);
                            break;
                    }

                    v = Mathf.Clamp(v, 0.72f, 1.12f);
                    pixels[y * size + x] = new Color(v, v, v, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        public static void EnsureAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }
            foreach (var key in Defs.Keys)
            {
                var mat = Get(key);
                if (mat != null)
                {
                    ApplyProperties(mat, Defs[key]);
                    EditorUtility.SetDirty(mat);
                }
            }
            AssetDatabase.SaveAssets();
        }

        public static void ClearCache()
        {
            Cache.Clear();
            TexCache.Clear();
            NormCache.Clear();
        }
    }
}
