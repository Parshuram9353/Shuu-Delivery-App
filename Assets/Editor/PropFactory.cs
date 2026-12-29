using UnityEditor;
using UnityEngine;
using FoodDelivery.World;

namespace FoodDelivery.Editor
{
    /// <summary>
    /// Original low-poly buildings, vehicles and street props for the Indian city.
    /// Everything is generated from code (no external assets) and marked static so
    /// Unity merges draw calls via static batching.
    /// </summary>
    public static class PropFactory
    {
        const int Env = 8;

        static Material M(string name) => Palette.Get(name);

        static GameObject Finish(string name, MeshBuilder mb, Vector3 colliderSize, Vector3 colliderCenter, bool capsule = false)
        {
            var go = ModelFactory.MeshObject(name, mb, Env);
            if (colliderSize != Vector3.zero)
            {
                if (capsule)
                {
                    var cap = go.AddComponent<CapsuleCollider>();
                    cap.radius = colliderSize.x;
                    cap.height = colliderSize.y;
                    cap.center = colliderCenter;
                }
                else
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.size = colliderSize;
                    box.center = colliderCenter;
                }
            }
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
            return go;
        }

        /// <summary>
        /// 3D sign text. 'facing' is the LOCAL direction a reader stands in.
        /// TextMesh native normal is -Z, so we rotate -Z onto 'facing'.
        /// </summary>
        public static TextMesh SignText(Transform parent, string text, Vector3 localPos, Vector3 facing, float charSize, Color color)
        {
            var go = new GameObject("SignText");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.back, facing.normalized);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.fontSize = 64;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
            return tm;
        }

        static void Windows(MeshBuilder mb, float w, float d, int floors, float floorHeight, bool front, bool back, bool sides)
        {
            for (int f = 0; f < floors; f++)
            {
                float y = f * floorHeight + floorHeight * 0.55f;
                if (front || back)
                {
                    float z = d * 0.5f;
                    int count = Mathf.Max(1, Mathf.FloorToInt(w / 3.2f));
                    for (int i = 0; i < count; i++)
                    {
                        float x = -w * 0.5f + (i + 0.5f) * (w / count);
                        if (front) Window(mb, new Vector3(x, y, z + 0.03f), 0f);
                        if (back) Window(mb, new Vector3(x, y, -z - 0.03f), 180f);
                    }
                }
                if (sides)
                {
                    Window(mb, new Vector3(w * 0.5f + 0.03f, y, 0f), 90f);
                    Window(mb, new Vector3(-w * 0.5f - 0.03f, y, 0f), -90f);
                }
            }
        }

        static void Window(MeshBuilder mb, Vector3 pos, float yaw, bool warmGlow = false)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            mb.AddBox(pos, new Vector3(1.3f, 1.5f, 0.06f), rot, M("WindowFrame"));
            mb.AddBox(pos + rot * new Vector3(0f, 0f, 0.02f), new Vector3(1.05f, 1.25f, 0.06f), rot, M(warmGlow ? "WindowGlowWarm" : "WindowGlass"));
            // Window sill
            mb.AddBox(pos + rot * new Vector3(0f, -0.78f, 0.08f), new Vector3(1.42f, 0.08f, 0.16f), rot, M("Parapet"));
        }

        // ---------------- Buildings ----------------

        public static GameObject House(float w, float d, int floors, string wall, bool slopedRoof, bool waterTank)
        {
            var mb = new MeshBuilder();
            float h = floors * 3f;
            mb.AddBox(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), M(wall));
            Windows(mb, w, d, floors, 3f, true, true, true);

            // Door + porch awning + pillars + step + flower planter
            mb.AddBox(new Vector3(0f, 1.1f, d * 0.5f + 0.04f), new Vector3(1.0f, 2.2f, 0.08f), M("DoorWood"));
            mb.AddBox(new Vector3(0f, 2.5f, d * 0.5f + 0.42f), new Vector3(1.9f, 0.09f, 0.85f), Quaternion.Euler(12f, 0f, 0f), M("AwningRed"));
            mb.AddBox(new Vector3(-0.78f, 1.25f, d * 0.5f + 0.72f), new Vector3(0.12f, 2.3f, 0.12f), M("Parapet"));
            mb.AddBox(new Vector3(0.78f, 1.25f, d * 0.5f + 0.72f), new Vector3(0.12f, 2.3f, 0.12f), M("Parapet"));
            mb.AddBox(new Vector3(0f, 0.08f, d * 0.5f + 0.45f), new Vector3(1.8f, 0.16f, 0.9f), M("ConcreteGray"));

            // Front flower planter
            mb.AddBox(new Vector3(-2.1f, 0.22f, d * 0.5f + 0.35f), new Vector3(1.2f, 0.44f, 0.5f), M("BrickRed"));
            mb.AddBox(new Vector3(-2.1f, 0.46f, d * 0.5f + 0.35f), new Vector3(1.05f, 0.12f, 0.38f), M("Hedge"));
            mb.AddBox(new Vector3(-2.3f, 0.56f, d * 0.5f + 0.35f), new Vector3(0.22f, 0.12f, 0.22f), M("FlowerPink"));
            mb.AddBox(new Vector3(-1.9f, 0.56f, d * 0.5f + 0.35f), new Vector3(0.22f, 0.12f, 0.22f), M("FlowerYellow"));

            float top = h;
            if (slopedRoof)
            {
                mb.AddPrism(new Vector3(0f, top, 0f), w + 0.5f, d + 0.5f, 1.6f, M("BrickRed"));
            }
            else
            {
                mb.AddBox(new Vector3(0f, top + 0.08f, 0f), new Vector3(w + 0.3f, 0.16f, d + 0.3f), M("RoofSlab"));
                mb.AddBox(new Vector3(0f, top + 0.35f, d * 0.5f), new Vector3(w + 0.3f, 0.4f, 0.15f), M("Parapet"));
                mb.AddBox(new Vector3(0f, top + 0.35f, -d * 0.5f), new Vector3(w + 0.3f, 0.4f, 0.15f), M("Parapet"));
                mb.AddBox(new Vector3(w * 0.5f, top + 0.35f, 0f), new Vector3(0.15f, 0.4f, d), M("Parapet"));
                mb.AddBox(new Vector3(-w * 0.5f, top + 0.35f, 0f), new Vector3(0.15f, 0.4f, d), M("Parapet"));
                if (waterTank)
                {
                    mb.AddCylinder(new Vector3(w * 0.25f, top + 0.55f, -d * 0.2f), 0.5f, 0.5f, 0.8f, 10, M("PlasticDark"));
                    mb.AddCylinder(new Vector3(w * 0.25f, top + 0.98f, -d * 0.2f), 0.52f, 0.52f, 0.06f, 10, M("SeatBlack"));
                }
                mb.AddBox(new Vector3(-w * 0.28f, top + 0.35f, d * 0.22f), new Vector3(0.7f, 0.5f, 0.35f), M("MetalSilver")); // AC unit
            }

            return Finish("House", mb, new Vector3(w, h, d), new Vector3(0f, h * 0.5f, 0f));
        }

        public static GameObject Apartment(float w, float d, int floors, string wall, string name)
        {
            var mb = new MeshBuilder();
            float h = floors * 3f;
            mb.AddBox(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), M(wall));
            Windows(mb, w, d, floors, 3f, false, true, true);

            // Balconies on the front
            for (int f = 0; f < floors; f++)
            {
                float y = f * 3f + 0.1f;
                foreach (float bx in new[] { -w * 0.25f, w * 0.25f })
                {
                    float z = d * 0.5f + 0.6f;
                    mb.AddBox(new Vector3(bx, y, z), new Vector3(3f, 0.15f, 1.2f), M("RoofSlab"));
                    mb.AddBox(new Vector3(bx, y + 0.9f, z + 0.55f), new Vector3(3f, 0.08f, 0.06f), M("MetalPole"));
                    for (int b = -1; b <= 1; b++)
                        mb.AddBox(new Vector3(bx + b * 1.2f, y + 0.45f, z + 0.55f), new Vector3(0.06f, 0.9f, 0.06f), M("MetalPole"));
                    mb.AddBox(new Vector3(bx, y + 1.4f, d * 0.5f + 0.03f), new Vector3(1.6f, 2.0f, 0.06f), M("WindowGlass")); // balcony door
                }
            }

            // Entrance
            mb.AddBox(new Vector3(0f, 1.2f, d * 0.5f + 0.04f), new Vector3(1.6f, 2.4f, 0.08f), M("DoorDark"));
            mb.AddBox(new Vector3(0f, 2.7f, d * 0.5f + 0.5f), new Vector3(2.6f, 0.1f, 1.0f), M("AwningGreen"));

            // Roof
            mb.AddBox(new Vector3(0f, h + 0.08f, 0f), new Vector3(w + 0.3f, 0.16f, d + 0.3f), M("RoofSlab"));
            mb.AddBox(new Vector3(-w * 0.25f, h + 0.6f, -d * 0.2f), new Vector3(1.1f, 0.9f, 1.1f), M("PlasticDark"));
            mb.AddBox(new Vector3(w * 0.25f, h + 0.6f, -d * 0.2f), new Vector3(1.1f, 0.9f, 1.1f), M("PlasticDark"));
            mb.AddBox(new Vector3(0f, h + 1.1f, d * 0.2f), new Vector3(3f, 2.2f, 3f), M(wall)); // stair cabin

            var go = Finish("Apartment", mb, new Vector3(w, h, d), new Vector3(0f, h * 0.5f, 0f));
            mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, h - 0.8f, d * 0.5f + 0.12f), new Vector3(7f, 1.0f, 0.2f), M("SignBlue"));
            var board = ModelFactory.MeshObject("ApartmentBoard", mb, Env, go.transform);
            GameObjectUtility.SetStaticEditorFlags(board, StaticEditorFlags.BatchingStatic);
            SignText(go.transform, name, new Vector3(0f, h - 0.8f, d * 0.5f + 0.24f), Vector3.forward, 0.11f, Color.white);
            return go;
        }

        /// <summary>Ground-floor shop/restaurant with branded sign, striped awning, warm storefront, outdoor table and menu standee.</summary>
        public static GameObject ShopUnit(string wall, string signColor, string shopName, string awningColor)
        {
            float w = 5f, d = 8f;
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 4.5f, 0f), new Vector3(w, 9f, d), M(wall));
            Windows(mb, w, d, 2, 3f, false, true, false);
            // Upper-floor front windows (above the shop signage)
            Window(mb, new Vector3(-1.2f, 5.4f, d * 0.5f + 0.03f), 0f);
            Window(mb, new Vector3(1.2f, 5.4f, d * 0.5f + 0.03f), 0f, true);
            Window(mb, new Vector3(-1.2f, 8.0f, d * 0.5f + 0.03f), 0f);
            Window(mb, new Vector3(1.2f, 8.0f, d * 0.5f + 0.03f), 0f);

            // Storefront frame + warm interior glow + door
            mb.AddBox(new Vector3(-0.3f, 1.4f, d * 0.5f + 0.02f), new Vector3(3.2f, 2.4f, 0.06f), M("WindowFrame"));
            mb.AddBox(new Vector3(-0.3f, 1.4f, d * 0.5f + 0.04f), new Vector3(2.9f, 2.1f, 0.06f), M("WindowGlowWarm"));
            mb.AddBox(new Vector3(1.6f, 1.1f, d * 0.5f + 0.06f), new Vector3(0.95f, 2.2f, 0.08f), M("DoorWood"));
            mb.AddBox(new Vector3(0f, 3.1f, d * 0.5f + 0.13f), new Vector3(4.6f, 0.9f, 0.26f), M(signColor));

            // Striped awning
            for (int i = 0; i < 5; i++)
            {
                float x = -2.2f + i * 1.1f;
                string c = i % 2 == 0 ? awningColor : "AwningWhite";
                mb.AddBox(new Vector3(x, 2.55f, d * 0.5f + 0.7f), new Vector3(1.05f, 0.06f, 1.4f), Quaternion.Euler(15f, 0f, 0f), M(c));
            }

            // Outdoor cafe table + two stools + menu standee
            float tz = d * 0.5f + 1.45f;
            mb.AddCylinder(new Vector3(-1.3f, 0.38f, tz), 0.05f, 0.05f, 0.72f, 6, M("BenchMetal"));
            mb.AddCylinder(new Vector3(-1.3f, 0.75f, tz), 0.42f, 0.42f, 0.06f, 10, M("BenchWood"));
            mb.AddCylinder(new Vector3(-1.85f, 0.24f, tz), 0.18f, 0.18f, 0.46f, 8, M("BenchWood"));
            mb.AddCylinder(new Vector3(-0.75f, 0.24f, tz), 0.18f, 0.18f, 0.46f, 8, M("BenchWood"));
            // Menu A-frame standee
            mb.AddBox(new Vector3(1.7f, 0.52f, tz - 0.15f), new Vector3(0.55f, 0.95f, 0.08f), Quaternion.Euler(-10f, 0f, 0f), M("MetalDark"));
            mb.AddBox(new Vector3(1.7f, 0.54f, tz - 0.10f), new Vector3(0.45f, 0.72f, 0.02f), Quaternion.Euler(-10f, 0f, 0f), M(signColor));

            var go = Finish("Shop_" + shopName.Replace(" ", ""), mb, new Vector3(w, 9f, d), new Vector3(0f, 4.5f, 0f));
            SignText(go.transform, shopName, new Vector3(0f, 3.1f, d * 0.5f + 0.28f), Vector3.forward, 0.075f, Color.white);
            return go;
        }

        public static GameObject Temple()
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 2f, 0f), new Vector3(6f, 4f, 6f), M("TempleCream"));
            mb.AddBox(new Vector3(0f, 1.1f, 3.04f), new Vector3(1.4f, 2.2f, 0.1f), M("DoorWood"));
            // Gopuram tiers
            float y = 4f;
            float size = 5f;
            for (int i = 0; i < 4; i++)
            {
                string c = i % 2 == 0 ? "TempleCream" : "TempleGold";
                mb.AddBox(new Vector3(0f, y + 0.8f, 0f), new Vector3(size, 1.6f, size), M(c));
                mb.AddBox(new Vector3(0f, y + 0.8f, size * 0.5f + 0.02f), new Vector3(size * 0.4f, 0.9f, 0.06f), M("ShrineRed"));
                y += 1.6f;
                size -= 0.9f;
            }
            mb.AddSphere(new Vector3(0f, y + 0.3f, 0f), 0.5f, 5, 8, M("TempleGold"));
            mb.AddCylinder(new Vector3(0f, y + 1.1f, 0f), 0.03f, 0.03f, 1.4f, 6, M("MetalPole"));
            mb.AddQuad(new Vector3(0.35f, y + 1.5f, 0f), Vector3.forward, Vector3.up, 0.7f, 0.4f, M("FlagSaffron"), true);
            // Steps
            for (int i = 0; i < 3; i++)
                mb.AddBox(new Vector3(0f, 0.1f + i * 0.18f, 3.6f + i * 0.4f), new Vector3(3f - i * 0.4f, 0.2f, 0.5f), M("ConcreteGray"));

            return Finish("Temple", mb, new Vector3(6f, 4f, 6f), new Vector3(0f, 2f, 0f));
        }

        public static GameObject PetrolStation()
        {
            var mb = new MeshBuilder();
            // Canopy
            mb.AddBox(new Vector3(0f, 5f, 0f), new Vector3(14f, 0.4f, 10f), M("CanopyWhite"));
            mb.AddBox(new Vector3(0f, 4.7f, 5f), new Vector3(14f, 0.5f, 0.2f), M("CanopyRed"));
            mb.AddBox(new Vector3(0f, 4.7f, -5f), new Vector3(14f, 0.5f, 0.2f), M("CanopyRed"));
            foreach (var p in new[] { new Vector2(-6f, -4f), new Vector2(6f, -4f), new Vector2(-6f, 4f), new Vector2(6f, 4f) })
                mb.AddBox(new Vector3(p.x, 2.5f, p.y), new Vector3(0.35f, 5f, 0.35f), M("MetalPole"));
            // Pumps
            foreach (float px in new[] { -2.5f, 2.5f })
            {
                mb.AddBox(new Vector3(px, 0.9f, 0f), new Vector3(0.6f, 1.8f, 0.45f), M("PumpRed"));
                mb.AddBox(new Vector3(px, 1.5f, 0.24f), new Vector3(0.4f, 0.35f, 0.03f), M("PumpWhite"));
                mb.AddCylinder(new Vector3(px + 0.35f, 1.0f, 0f), 0.03f, 0.03f, 0.7f, 6, M("SeatBlack"));
                mb.AddBox(new Vector3(px, 0.05f, 0f), new Vector3(1.2f, 0.1f, 1.2f), M("ConcreteGray"));
            }
            // Price sign
            mb.AddCylinder(new Vector3(-7.5f, 2.5f, 5.5f), 0.1f, 0.1f, 5f, 8, M("MetalPole"));
            mb.AddBox(new Vector3(-7.5f, 4.6f, 5.5f), new Vector3(2.6f, 1.6f, 0.25f), M("SignGreen"));
            // Small shop
            mb.AddBox(new Vector3(0f, 1.5f, -8f), new Vector3(6f, 3f, 4f), M("CanopyWhite"));
            mb.AddBox(new Vector3(0f, 1.2f, -5.96f), new Vector3(3f, 2f, 0.08f), M("GlassDark"));
            mb.AddBox(new Vector3(0f, 3.15f, -8f), new Vector3(6.4f, 0.3f, 4.4f), M("CanopyRed"));

            var go = Finish("PetrolStation", mb, new Vector3(6f, 3f, 4f), new Vector3(0f, 1.5f, -8f));
            SignText(go.transform, "FUEL POINT", new Vector3(-7.5f, 4.85f, 5.64f), Vector3.forward, 0.12f, Color.white);
            SignText(go.transform, "Petrol  96.5", new Vector3(-7.5f, 4.35f, 5.64f), Vector3.forward, 0.09f, new Color(1f, 0.9f, 0.4f));
            return go;
        }

        public static GameObject Garage()
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 2.5f, 0f), new Vector3(14f, 5f, 10f), M("WallMustard"));
            // Open service bay (dark recess) + half-open shutter
            mb.AddBox(new Vector3(0f, 1.9f, 5.0f), new Vector3(6f, 3.8f, 0.6f), M("DoorDark"));
            mb.AddBox(new Vector3(0f, 3.4f, 5.32f), new Vector3(6f, 1.0f, 0.12f), M("MetalSilver"));
            mb.AddBox(new Vector3(-5f, 1.1f, 5.04f), new Vector3(1.2f, 2.2f, 0.1f), M("DoorWood"));
            // Sign
            mb.AddBox(new Vector3(0f, 4.5f, 5.15f), new Vector3(9f, 1.1f, 0.3f), M("SignOrange"));
            // Roof
            mb.AddBox(new Vector3(0f, 5.1f, 0f), new Vector3(14.4f, 0.2f, 10.4f), M("RoofSlab"));
            mb.AddCylinder(new Vector3(4f, 5.6f, -2f), 0.5f, 0.5f, 0.8f, 10, M("PlasticDark"));
            // Tool board + workbench outside
            mb.AddBox(new Vector3(5.5f, 1.0f, 5.6f), new Vector3(2.4f, 0.9f, 0.6f), M("BenchWood"));
            mb.AddBox(new Vector3(5.5f, 2.2f, 5.1f), new Vector3(2.4f, 1.4f, 0.1f), M("MetalPole"));
            // Oil drums & spare tires
            mb.AddCylinder(new Vector3(-6.2f, 0.45f, 5.6f), 0.32f, 0.32f, 0.9f, 10, M("SignRed"));
            mb.AddCylinder(new Vector3(-5.5f, 0.45f, 5.8f), 0.32f, 0.32f, 0.9f, 10, M("SignBlue"));
            mb.AddCylinder(new Vector3(3.8f, 0.15f, 5.7f), 0.32f, 0.32f, 0.25f, 10, M("TireDark"));
            mb.AddCylinder(new Vector3(3.8f, 0.40f, 5.7f), 0.32f, 0.32f, 0.25f, 10, M("TireDark"));
            // Service bay highlight frame
            mb.AddBox(new Vector3(-3.1f, 1.9f, 5.1f), new Vector3(0.22f, 3.8f, 0.22f), M("SignOrange"));
            mb.AddBox(new Vector3(3.1f, 1.9f, 5.1f), new Vector3(0.22f, 3.8f, 0.22f), M("SignOrange"));

            var go = Finish("Garage", mb, new Vector3(14f, 5f, 10f), new Vector3(0f, 2.5f, 0f));
            SignText(go.transform, "SHUU GARAGE", new Vector3(0f, 4.5f, 5.32f), Vector3.forward, 0.13f, Color.white);
            return go;
        }

        public static GameObject Warehouse(float w, float d)
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 3f, 0f), new Vector3(w, 6f, d), M("WallBlue"));
            // Loading dock platform + corrugated shutter door
            mb.AddBox(new Vector3(0f, 0.3f, d * 0.5f + 0.9f), new Vector3(7.6f, 0.6f, 1.8f), M("ConcreteGray"));
            mb.AddBox(new Vector3(0f, 2.5f, d * 0.5f + 0.04f), new Vector3(5.4f, 4.0f, 0.12f), M("MetalSilver"));
            for (int r = 0; r < 6; r++)
                mb.AddBox(new Vector3(0f, 1.0f + r * 0.6f, d * 0.5f + 0.11f), new Vector3(5.2f, 0.08f, 0.04f), M("MetalDark"));
            // Safety bollards
            mb.AddCylinder(new Vector3(-3.6f, 0.7f, d * 0.5f + 1.6f), 0.12f, 0.12f, 0.8f, 8, M("SignYellow"));
            mb.AddCylinder(new Vector3(3.6f, 0.7f, d * 0.5f + 1.6f), 0.12f, 0.12f, 0.8f, 8, M("SignYellow"));
            // Signboard + canopy
            mb.AddBox(new Vector3(0f, 4.9f, d * 0.5f + 0.14f), new Vector3(8.5f, 0.95f, 0.2f), M("SignOrange"));
            mb.AddBox(new Vector3(0f, 4.3f, d * 0.5f + 0.9f), new Vector3(6.8f, 0.12f, 1.8f), M("MetalDark"));
            // Stacked delivery crates & pallets outside
            mb.AddBox(new Vector3(-5.8f, 0.45f, d * 0.5f + 0.8f), new Vector3(1.1f, 0.9f, 1.1f), M("CrateWood"));
            mb.AddBox(new Vector3(-4.5f, 0.40f, d * 0.5f + 0.9f), new Vector3(1.0f, 0.8f, 1.0f), M("CrateWood"));
            mb.AddBox(new Vector3(-5.6f, 1.25f, d * 0.5f + 0.8f), new Vector3(0.85f, 0.7f, 0.85f), M("BackpackOrange"));
            mb.AddBox(new Vector3(5.4f, 0.45f, d * 0.5f + 0.8f), new Vector3(1.2f, 0.9f, 1.0f), M("CrateWood"));
            // Pitched roof + vents
            mb.AddPrism(new Vector3(0f, 6f, 0f), w + 0.4f, d + 0.4f, 1.4f, M("RoofSlab"));
            mb.AddCylinder(new Vector3(-w * 0.25f, 7.2f, 0f), 0.45f, 0.45f, 0.6f, 8, M("MetalSilver"));
            mb.AddCylinder(new Vector3(w * 0.25f, 7.2f, 0f), 0.45f, 0.45f, 0.6f, 8, M("MetalSilver"));

            var go = Finish("Warehouse", mb, new Vector3(w, 6f, d), new Vector3(0f, 3f, 0f));
            SignText(go.transform, "SHUU HUB", new Vector3(0f, 4.9f, d * 0.5f + 0.26f), Vector3.forward, 0.12f, Color.white);
            return go;
        }

        public static GameObject UnderConstruction()
        {
            var mb = new MeshBuilder();
            for (int ix = 0; ix < 3; ix++)
                for (int iz = 0; iz < 2; iz++)
                    mb.AddBox(new Vector3(-6f + ix * 6f, 4.5f, -3f + iz * 6f), new Vector3(0.4f, 9f, 0.4f), M("SkeletonSteel"));
            for (int f = 0; f < 3; f++)
                mb.AddBox(new Vector3(0f, 3f + f * 3f, 0f), new Vector3(13f, 0.25f, 7f), M("ConcreteGray"));
            // Tower crane arm
            mb.AddBox(new Vector3(8f, 6f, 0f), new Vector3(0.5f, 12f, 0.5f), M("SignYellow"));
            mb.AddBox(new Vector3(4f, 12f, 0f), new Vector3(12f, 0.4f, 0.4f), M("SignYellow"));
            mb.AddCylinder(new Vector3(-1f, 10f, 0f), 0.02f, 0.02f, 4f, 4, M("MetalDark"));
            return Finish("UnderConstruction", mb, new Vector3(13f, 9f, 7f), new Vector3(0f, 4.5f, 0f));
        }

        // ---------------- Vehicles (parked props) ----------------

        public static GameObject AutoRickshaw()
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 0.65f, 0f), new Vector3(1.2f, 0.7f, 2.2f), M("AutoGreen"));
            mb.AddBox(new Vector3(0f, 1.75f, -0.1f), new Vector3(1.25f, 0.12f, 1.9f), M("AutoYellow"));
            mb.AddBox(new Vector3(0f, 1.3f, -0.6f), new Vector3(1.2f, 0.8f, 0.9f), M("AutoBlack"));
            mb.AddBox(new Vector3(0f, 1.0f, 1.0f), new Vector3(1.1f, 0.6f, 0.3f), M("AutoYellow"));
            mb.AddQuad(new Vector3(0f, 1.35f, 0.95f), new Vector3(0f, 0.3f, 1f), Vector3.up, 1.0f, 0.6f, M("GlassDark"), true);
            mb.AddBox(new Vector3(0f, 0.95f, 1.16f), new Vector3(0.2f, 0.15f, 0.05f), M("Headlight"));
            mb.AddCylinder(new Vector3(0f, 0.3f, 0.95f), 0.3f, 0.3f, 0.1f, 10, Quaternion.Euler(0f, 0f, 90f), M("TireDark"));
            mb.AddCylinder(new Vector3(-0.6f, 0.3f, -0.7f), 0.3f, 0.3f, 0.1f, 10, Quaternion.Euler(0f, 0f, 90f), M("TireDark"));
            mb.AddCylinder(new Vector3(0.6f, 0.3f, -0.7f), 0.3f, 0.3f, 0.1f, 10, Quaternion.Euler(0f, 0f, 90f), M("TireDark"));
            mb.AddCylinder(new Vector3(0f, 1.15f, 0.85f), 0.025f, 0.025f, 0.5f, 6, Quaternion.Euler(0f, 0f, 90f), M("MetalDark"));
            return Finish("AutoRickshaw", mb, new Vector3(1.3f, 1.8f, 2.4f), new Vector3(0f, 0.9f, 0f));
        }

        public static GameObject Car(string color)
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 0.55f, 0f), new Vector3(1.7f, 0.55f, 3.9f), M(color));
            mb.AddBox(new Vector3(0f, 1.05f, -0.2f), new Vector3(1.55f, 0.5f, 2.0f), M(color));
            mb.AddQuad(new Vector3(0f, 1.05f, 0.85f), new Vector3(0f, 0.35f, 1f), Vector3.up, 1.4f, 0.55f, M("GlassDark"), true);
            mb.AddQuad(new Vector3(0f, 1.05f, -1.25f), new Vector3(0f, 0.35f, -1f), Vector3.up, 1.4f, 0.55f, M("GlassDark"), true);
            mb.AddBox(new Vector3(-0.78f, 1.05f, -0.2f), new Vector3(0.02f, 0.4f, 1.8f), M("GlassDark"));
            mb.AddBox(new Vector3(0.78f, 1.05f, -0.2f), new Vector3(0.02f, 0.4f, 1.8f), M("GlassDark"));
            foreach (var p in new[] { new Vector2(-0.8f, 1.25f), new Vector2(0.8f, 1.25f), new Vector2(-0.8f, -1.25f), new Vector2(0.8f, -1.25f) })
                mb.AddCylinder(new Vector3(p.x, 0.32f, p.y), 0.32f, 0.32f, 0.18f, 10, Quaternion.Euler(0f, 0f, 90f), M("TireDark"));
            mb.AddBox(new Vector3(-0.55f, 0.6f, 1.96f), new Vector3(0.3f, 0.15f, 0.05f), M("Headlight"));
            mb.AddBox(new Vector3(0.55f, 0.6f, 1.96f), new Vector3(0.3f, 0.15f, 0.05f), M("Headlight"));
            mb.AddBox(new Vector3(-0.55f, 0.6f, -1.96f), new Vector3(0.3f, 0.15f, 0.05f), M("Taillight"));
            mb.AddBox(new Vector3(0.55f, 0.6f, -1.96f), new Vector3(0.3f, 0.15f, 0.05f), M("Taillight"));
            return Finish("Car", mb, new Vector3(1.8f, 1.5f, 4.0f), new Vector3(0f, 0.75f, 0f));
        }

        public static GameObject Bus()
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 1.6f, 0f), new Vector3(2.4f, 2.6f, 9f), M("BusBlue"));
            mb.AddBox(new Vector3(0f, 1.0f, 0f), new Vector3(2.42f, 0.4f, 9.02f), M("BusWhite"));
            mb.AddBox(new Vector3(-1.21f, 2.2f, 0f), new Vector3(0.02f, 0.9f, 8f), M("GlassDark"));
            mb.AddBox(new Vector3(1.21f, 2.2f, 0f), new Vector3(0.02f, 0.9f, 8f), M("GlassDark"));
            mb.AddQuad(new Vector3(0f, 2.2f, 4.51f), Vector3.forward, Vector3.up, 2.0f, 1.0f, M("GlassDark"), true);
            mb.AddBox(new Vector3(0f, 2.9f, 4.4f), new Vector3(2.0f, 0.4f, 0.1f), M("SignYellow"));
            foreach (float z in new[] { 3f, -1.5f, -3f })
            {
                mb.AddCylinder(new Vector3(-1.1f, 0.45f, z), 0.45f, 0.45f, 0.25f, 10, Quaternion.Euler(0f, 0f, 90f), M("TireDark"));
                mb.AddCylinder(new Vector3(1.1f, 0.45f, z), 0.45f, 0.45f, 0.25f, 10, Quaternion.Euler(0f, 0f, 90f), M("TireDark"));
            }
            var go = Finish("Bus", mb, new Vector3(2.5f, 3.2f, 9.2f), new Vector3(0f, 1.6f, 0f));
            SignText(go.transform, "401 MARKET", new Vector3(0f, 2.9f, 4.46f), Vector3.forward, 0.07f, Color.black);
            return go;
        }

        public static GameObject ScooterProp(string color)
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 0.3f, 0.1f), new Vector3(0.42f, 0.06f, 0.55f), M(color));
            mb.AddBox(new Vector3(0f, 0.55f, 0.62f), new Vector3(0.4f, 0.55f, 0.1f), Quaternion.Euler(-12f, 0f, 0f), M(color));
            mb.AddBox(new Vector3(0f, 0.5f, -0.45f), new Vector3(0.36f, 0.3f, 0.62f), M(color));
            mb.AddBox(new Vector3(0f, 0.74f, -0.28f), new Vector3(0.32f, 0.1f, 0.55f), M("SeatBlack"));
            mb.AddCylinder(new Vector3(0f, 1.0f, 0.5f), 0.03f, 0.03f, 0.5f, 6, Quaternion.Euler(0f, 0f, 90f), M("MetalSilver"));
            mb.AddCylinder(new Vector3(0f, 0.28f, 0.66f), 0.28f, 0.28f, 0.1f, 10, Quaternion.Euler(0f, 0f, 90f), M("TireDark"));
            mb.AddCylinder(new Vector3(0f, 0.28f, -0.66f), 0.28f, 0.28f, 0.1f, 10, Quaternion.Euler(0f, 0f, 90f), M("TireDark"));
            return Finish("ScooterProp", mb, new Vector3(0.6f, 1.1f, 1.7f), new Vector3(0f, 0.55f, 0f));
        }

        // ---------------- Street props ----------------

        public static GameObject TreeA()
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.55f, 0.62f, 0.24f, 8, M("Curb"));
            mb.AddCylinder(new Vector3(0f, 0.22f, 0f), 0.46f, 0.46f, 0.08f, 8, M("PlanterSoil"));
            mb.AddCylinder(new Vector3(0f, 0.9f, 0f), 0.16f, 0.24f, 1.7f, 7, M("TreeTrunk"));
            mb.AddSphere(new Vector3(0f, 2.4f, 0f), 1.35f, 5, 8, M("LeafA"));
            mb.AddSphere(new Vector3(0.75f, 2.1f, 0.35f), 0.95f, 4, 6, M("LeafB"));
            mb.AddSphere(new Vector3(-0.65f, 2.2f, -0.45f), 0.9f, 4, 6, M("LeafA"));
            mb.AddSphere(new Vector3(0.1f, 3.05f, -0.25f), 0.85f, 4, 6, M("LeafB"));
            return Finish("TreeA", mb, new Vector3(0.3f, 2.2f, 0f), new Vector3(0f, 1.1f, 0f), true);
        }

        public static GameObject TreeB()
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.5f, 0.56f, 0.24f, 8, M("Curb"));
            mb.AddCylinder(new Vector3(0f, 0.8f, 0f), 0.14f, 0.21f, 1.5f, 7, M("TreeTrunk"));
            mb.AddCylinder(new Vector3(0f, 2.2f, 0f), 0.06f, 1.45f, 2.5f, 8, M("LeafB"));
            mb.AddCylinder(new Vector3(0f, 3.4f, 0f), 0.04f, 1.05f, 1.8f, 8, M("LeafA"));
            mb.AddCylinder(new Vector3(0f, 4.3f, 0f), 0.02f, 0.65f, 1.2f, 7, M("LeafB"));
            return Finish("TreeB", mb, new Vector3(0.28f, 2.0f, 0f), new Vector3(0f, 1.0f, 0f), true);
        }

        public static GameObject TreeC()
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.52f, 0.58f, 0.24f, 8, M("Curb"));
            mb.AddCylinder(new Vector3(0f, 1.6f, 0f), 0.12f, 0.20f, 3.1f, 7, M("TreeTrunk"));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                mb.AddBox(new Vector3(0f, 3.15f, 0f) + dir * 0.85f, new Vector3(1.5f, 0.14f, 0.55f),
                    Quaternion.Euler(0f, -a * Mathf.Rad2Deg, -14f), M(i % 2 == 0 ? "LeafA" : "LeafB"));
            }
            mb.AddSphere(new Vector3(0f, 3.25f, 0f), 0.45f, 4, 6, M("LeafB"));
            return Finish("TreeC", mb, new Vector3(0.28f, 3.1f, 0f), new Vector3(0f, 1.55f, 0f), true);
        }

        public static GameObject PlanterBox()
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 0.28f, 0f), new Vector3(1.6f, 0.56f, 0.7f), M("BrickRed"));
            mb.AddBox(new Vector3(0f, 0.58f, 0f), new Vector3(1.42f, 0.12f, 0.52f), M("Hedge"));
            mb.AddBox(new Vector3(-0.4f, 0.70f, 0f), new Vector3(0.28f, 0.14f, 0.28f), M("FlowerPink"));
            mb.AddBox(new Vector3(0f, 0.72f, 0.05f), new Vector3(0.28f, 0.16f, 0.28f), M("FlowerYellow"));
            mb.AddBox(new Vector3(0.42f, 0.70f, -0.05f), new Vector3(0.28f, 0.14f, 0.28f), M("FlowerPink"));
            return Finish("PlanterBox", mb, new Vector3(1.6f, 0.7f, 0.7f), new Vector3(0f, 0.35f, 0f));
        }

        public static GameObject TrafficSign(string label, string bgMat)
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(new Vector3(0f, 1.4f, 0f), 0.045f, 0.055f, 2.8f, 6, M("MetalPole"));
            mb.AddBox(new Vector3(0f, 2.75f, 0.05f), new Vector3(0.75f, 0.75f, 0.06f), M(bgMat));
            mb.AddBox(new Vector3(0f, 2.75f, 0.02f), new Vector3(0.82f, 0.82f, 0.04f), M("SignWhite"));
            var go = Finish("TrafficSign_" + label.Replace(" ", ""), mb, new Vector3(0.15f, 2.8f, 0.15f), new Vector3(0f, 1.4f, 0f));
            SignText(go.transform, label, new Vector3(0f, 2.75f, 0.09f), Vector3.forward, 0.08f, Color.white);
            return go;
        }

        public static GameObject Streetlight()
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(new Vector3(0f, 0.2f, 0f), 0.16f, 0.20f, 0.4f, 8, M("MetalDark"));
            mb.AddCylinder(new Vector3(0f, 3.0f, 0f), 0.075f, 0.11f, 6f, 8, M("MetalPole"));
            mb.AddBox(new Vector3(0f, 5.95f, 0.65f), new Vector3(0.08f, 0.08f, 1.4f), Quaternion.Euler(-8f, 0f, 0f), M("MetalPole"));
            mb.AddBox(new Vector3(0f, 6.08f, 1.25f), new Vector3(0.56f, 0.10f, 0.36f), M("MetalDark"));
            mb.AddBox(new Vector3(0f, 5.98f, 1.25f), new Vector3(0.48f, 0.08f, 0.28f), M("LampGlow"));
            return Finish("Streetlight", mb, new Vector3(0.2f, 6f, 0.2f), new Vector3(0f, 3f, 0f));
        }

        public static GameObject TrafficLightPole()
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(new Vector3(0f, 2.25f, 0f), 0.09f, 0.12f, 4.5f, 8, M("MetalPole"));
            mb.AddBox(new Vector3(0f, 4.4f, 0.7f), new Vector3(0.08f, 0.08f, 1.5f), M("MetalPole"));
            mb.AddBox(new Vector3(0f, 3.9f, 1.4f), new Vector3(0.35f, 1.0f, 0.3f), M("SignalBody"));
            // Dim lenses
            mb.AddCylinder(new Vector3(0f, 4.2f, 1.56f), 0.11f, 0.11f, 0.04f, 10, Quaternion.Euler(90f, 0f, 0f), M("SignalRed"));
            mb.AddCylinder(new Vector3(0f, 3.9f, 1.56f), 0.11f, 0.11f, 0.04f, 10, Quaternion.Euler(90f, 0f, 0f), M("SignalYellow"));
            mb.AddCylinder(new Vector3(0f, 3.6f, 1.56f), 0.11f, 0.11f, 0.04f, 10, Quaternion.Euler(90f, 0f, 0f), M("SignalGreen"));

            var go = Finish("TrafficLight", mb, new Vector3(0.25f, 4.5f, 0.25f), new Vector3(0f, 2.25f, 0f));

            // Bright glow spheres toggled by the controller (kept out of static batching).
            var controller = go.AddComponent<TrafficLightController>();
            controller.redGlow = Glow(go.transform, new Vector3(0f, 4.2f, 1.6f), "SignalRed");
            controller.yellowGlow = Glow(go.transform, new Vector3(0f, 3.9f, 1.6f), "SignalYellow");
            controller.greenGlow = Glow(go.transform, new Vector3(0f, 3.6f, 1.6f), "SignalGreen");
            return go;
        }

        static GameObject Glow(Transform parent, Vector3 pos, string mat)
        {
            var mb = new MeshBuilder();
            mb.AddSphere(Vector3.zero, 0.13f, 4, 6, M(mat));
            var go = ModelFactory.MeshObject("Glow", mb, Env, parent);
            go.transform.localPosition = pos;
            go.SetActive(false);
            return go;
        }

        public static GameObject Bench()
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.08f, 0.5f), M("BenchWood"));
            mb.AddBox(new Vector3(0f, 0.75f, -0.22f), new Vector3(1.8f, 0.5f, 0.07f), Quaternion.Euler(-10f, 0f, 0f), M("BenchWood"));
            mb.AddBox(new Vector3(-0.75f, 0.22f, 0f), new Vector3(0.08f, 0.45f, 0.45f), M("BenchMetal"));
            mb.AddBox(new Vector3(0.75f, 0.22f, 0f), new Vector3(0.08f, 0.45f, 0.45f), M("BenchMetal"));
            return Finish("Bench", mb, new Vector3(1.8f, 1f, 0.5f), new Vector3(0f, 0.5f, 0f));
        }

        public static GameObject Bin()
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(new Vector3(0f, 0.4f, 0f), 0.28f, 0.32f, 0.8f, 9, M("MetalDark"));
            mb.AddCylinder(new Vector3(0f, 0.82f, 0f), 0.3f, 0.3f, 0.05f, 9, M("SignGreen"));
            return Finish("Bin", mb, new Vector3(0.6f, 0.85f, 0.6f), new Vector3(0f, 0.42f, 0f));
        }

        public static GameObject FruitCart()
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 0.8f, 0f), new Vector3(1.5f, 0.15f, 1.0f), M("CrateWood"));
            mb.AddBox(new Vector3(0f, 0.55f, 0f), new Vector3(1.3f, 0.4f, 0.85f), M("CrateWood"));
            mb.AddCylinder(new Vector3(-0.6f, 0.3f, 0.45f), 0.3f, 0.3f, 0.08f, 8, Quaternion.Euler(0f, 0f, 90f), M("TireDark"));
            mb.AddCylinder(new Vector3(0.6f, 0.3f, 0.45f), 0.3f, 0.3f, 0.08f, 8, Quaternion.Euler(0f, 0f, 90f), M("TireDark"));
            mb.AddBox(new Vector3(-0.4f, 0.95f, 0f), new Vector3(0.5f, 0.15f, 0.7f), M("FruitOrange"));
            mb.AddBox(new Vector3(0.3f, 0.95f, 0f), new Vector3(0.5f, 0.15f, 0.7f), M("FruitGreen"));
            mb.AddCylinder(new Vector3(0f, 1.6f, 0f), 0.03f, 0.03f, 1.6f, 6, M("MetalPole"));
            mb.AddPyramid(new Vector3(0f, 2.3f, 0f), 2.0f, 1.6f, 0.5f, M("UmbrellaRed"));
            return Finish("FruitCart", mb, new Vector3(1.6f, 1.2f, 1.1f), new Vector3(0f, 0.6f, 0f));
        }

        public static GameObject BusStop()
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 2.6f, 0f), new Vector3(3.2f, 0.12f, 1.5f), M("AwningGreen"));
            mb.AddBox(new Vector3(-1.5f, 1.3f, -0.6f), new Vector3(0.1f, 2.6f, 0.1f), M("MetalPole"));
            mb.AddBox(new Vector3(1.5f, 1.3f, -0.6f), new Vector3(0.1f, 2.6f, 0.1f), M("MetalPole"));
            mb.AddBox(new Vector3(0f, 1.5f, -0.7f), new Vector3(3.0f, 1.8f, 0.05f), M("GlassDark"));
            mb.AddBox(new Vector3(0f, 0.5f, -0.3f), new Vector3(2.6f, 0.08f, 0.4f), M("BenchWood"));
            mb.AddBox(new Vector3(1.8f, 2.9f, 0f), new Vector3(0.7f, 0.5f, 0.08f), M("SignBlue"));
            var go = Finish("BusStop", mb, new Vector3(3.2f, 2.7f, 1.5f), new Vector3(0f, 1.35f, 0f));
            SignText(go.transform, "BUS STOP", new Vector3(1.8f, 2.9f, 0.05f), Vector3.forward, 0.05f, Color.white);
            return go;
        }

        public static GameObject Billboard(string line1, string line2)
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(new Vector3(-2.5f, 2.5f, 0f), 0.12f, 0.14f, 5f, 8, M("MetalPole"));
            mb.AddCylinder(new Vector3(2.5f, 2.5f, 0f), 0.12f, 0.14f, 5f, 8, M("MetalPole"));
            mb.AddBox(new Vector3(0f, 5.5f, 0f), new Vector3(6.4f, 3.2f, 0.2f), M("MetalDark"));
            mb.AddBox(new Vector3(0f, 5.5f, 0.11f), new Vector3(6.0f, 2.8f, 0.02f), M("BillboardWhite"));
            var go = Finish("Billboard", mb, new Vector3(6.4f, 7f, 0.4f), new Vector3(0f, 3.5f, 0f));
            SignText(go.transform, line1, new Vector3(0f, 6.1f, 0.14f), Vector3.forward, 0.2f, new Color(0.9f, 0.4f, 0.1f));
            SignText(go.transform, line2, new Vector3(0f, 5.0f, 0.14f), Vector3.forward, 0.13f, new Color(0.15f, 0.2f, 0.3f));
            return go;
        }

        public static GameObject Hedge(float width)
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 0.5f, 0f), new Vector3(width, 1f, 0.8f), M("Hedge"));
            return Finish("Hedge", mb, new Vector3(width, 1f, 0.8f), new Vector3(0f, 0.5f, 0f));
        }

        public static GameObject SpeedBreaker(float width)
        {
            var mb = new MeshBuilder();
            for (int i = 0; i < Mathf.CeilToInt(width / 0.8f); i++)
            {
                float x = -width * 0.5f + 0.4f + i * 0.8f;
                mb.AddBox(new Vector3(x, 0.05f, 0f), new Vector3(0.78f, 0.1f, 0.45f), M(i % 2 == 0 ? "RoadLineYellow" : "SeatBlack"));
            }
            return Finish("SpeedBreaker", mb, new Vector3(width, 0.1f, 0.45f), new Vector3(0f, 0.05f, 0f));
        }

        public static GameObject Manhole()
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(new Vector3(0f, 0.015f, 0f), 0.4f, 0.4f, 0.03f, 10, M("MetalDark"));
            return Finish("Manhole", mb, Vector3.zero, Vector3.zero);
        }

        public static GameObject UtilityBox()
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 0.6f, 0f), new Vector3(0.8f, 1.2f, 0.5f), M("MetalPole"));
            mb.AddQuad(new Vector3(0f, 0.8f, 0.26f), Vector3.forward, Vector3.up, 0.5f, 0.4f, M("SignYellow"));
            return Finish("UtilityBox", mb, new Vector3(0.8f, 1.2f, 0.5f), new Vector3(0f, 0.6f, 0f));
        }

        public static GameObject UtilityPole()
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(new Vector3(0f, 3.6f, 0f), 0.10f, 0.14f, 7.2f, 8, M("ConcreteGray"));
            mb.AddBox(new Vector3(0f, 6.9f, 0f), new Vector3(1.6f, 0.08f, 0.08f), M("MetalDark"));
            mb.AddBox(new Vector3(0f, 6.4f, 0f), new Vector3(1.4f, 0.08f, 0.08f), M("MetalDark"));
            mb.AddBox(new Vector3(0f, 5.2f, 0.18f), new Vector3(0.32f, 0.48f, 0.24f), M("MetalPole")); // transformer/junction box
            return Finish("UtilityPole", mb, new Vector3(0.28f, 7.2f, 0.28f), new Vector3(0f, 3.6f, 0f));
        }

        public static GameObject Fountain()
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(new Vector3(0f, 0.25f, 0f), 2.6f, 2.8f, 0.5f, 12, M("PathStone"));
            mb.AddCylinder(new Vector3(0f, 0.48f, 0f), 2.4f, 2.4f, 0.06f, 12, M("WaterBlue"));
            mb.AddCylinder(new Vector3(0f, 0.9f, 0f), 0.25f, 0.35f, 1.0f, 8, M("PathStone"));
            mb.AddCylinder(new Vector3(0f, 1.45f, 0f), 0.8f, 0.6f, 0.2f, 10, M("PathStone"));
            mb.AddCylinder(new Vector3(0f, 1.56f, 0f), 0.7f, 0.7f, 0.04f, 10, M("WaterBlue"));
            return Finish("Fountain", mb, new Vector3(5.6f, 1.6f, 5.6f), new Vector3(0f, 0.8f, 0f));
        }

        public static GameObject Gazebo()
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(0f, 0.1f, 0f), new Vector3(4f, 0.2f, 4f), M("PathStone"));
            foreach (var p in new[] { new Vector2(-1.7f, -1.7f), new Vector2(1.7f, -1.7f), new Vector2(-1.7f, 1.7f), new Vector2(1.7f, 1.7f) })
                mb.AddBox(new Vector3(p.x, 1.4f, p.y), new Vector3(0.2f, 2.6f, 0.2f), M("BenchWood"));
            mb.AddPyramid(new Vector3(0f, 2.7f, 0f), 4.6f, 4.6f, 1.4f, M("AwningRed"));
            return Finish("Gazebo", mb, new Vector3(4f, 3f, 4f), new Vector3(0f, 1.5f, 0f));
        }
    }
}
