using UnityEditor;
using UnityEngine;
using FoodDelivery.World;

namespace FoodDelivery.Editor
{
    /// <summary>
    /// Assembles the starter district from the deterministic CityLayout:
    /// roads, markings, sidewalks, 9 themed blocks, street furniture, signals,
    /// boundary walls and a fog-faded distant skyline.
    /// </summary>
    public static class CityBuilder
    {
        const int Env = 8;
        const int ZoneLayer = 11;

        static Material M(string name) => Palette.Get(name);

        public static CityRegistry Build(Transform root)
        {
            var layout = new CityLayout();
            layout.Build();
            var rng = new System.Random(42);
            var registry = root.gameObject.AddComponent<CityRegistry>();
            registry.restaurantNames.Add("Spice Garden");
            registry.restaurantNames.Add("Biryani House");
            registry.restaurantNames.Add("Dosa Corner");
            registry.restaurantNames.Add("Chai Point");

            BuildGround(root, layout);
            BuildRoads(root, layout);
            BuildSidewalks(root, layout);
            BuildBlocks(root, layout, registry, rng);
            BuildStreetFurniture(root, layout, rng);
            BuildBoundary(root, layout, rng);
            MissionWorldBuilder.BuildGatedEdges(root, layout, registry);

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root, false);
            spawn.position = new Vector3(layout.SpawnPosition.x, 0.05f, layout.SpawnPosition.y);
            spawn.rotation = Quaternion.Euler(0f, layout.SpawnYawDegrees, 0f);
            registry.spawnPoint = spawn;

            return registry;
        }

        static GameObject Place(GameObject go, Transform root, float x, float z, float yaw, float y = 0f)
        {
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        static GameObject StaticMesh(string name, MeshBuilder mb, Transform root, bool collider)
        {
            var go = ModelFactory.MeshObject(name, mb, Env, root);
            if (collider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            }
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
            return go;
        }

        static ServiceZone AddZone(Transform parent, Vector3 localCenter, Vector3 size, ServiceZone.ServiceKind kind, float rate)
        {
            var go = new GameObject(kind + "Zone");
            go.layer = ZoneLayer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
            col.isTrigger = true;
            var zone = go.AddComponent<ServiceZone>();
            zone.kind = kind;
            zone.ratePerSecond = rate;
            return zone;
        }

        // ---------------- Ground & roads ----------------

        static void BuildGround(Transform root, CityLayout layout)
        {
            var mb = new MeshBuilder();
            float c = CityLayout.Extent * 0.5f;
            float groundSize = CityLayout.Extent + 570f;
            mb.AddBox(new Vector3(c, -0.1f, c), new Vector3(groundSize, 0.2f, groundSize), M("Ground"));
            var go = StaticMesh("Ground", mb, root, false);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(groundSize, 0.2f, groundSize);
            col.center = new Vector3(c, -0.1f, c);
        }

        static void BuildRoads(Transform root, CityLayout layout)
        {
            float extent = CityLayout.Extent;
            float rw = CityLayout.RoadWidth;
            var asphalt = new MeshBuilder();
            var lines = new MeshBuilder();

            // Horizontal roads (full length) + vertical segments between them.
            for (int iz = 0; iz <= CityLayout.GridSize; iz++)
            {
                float z = iz * CityLayout.Cell + rw * 0.5f;
                asphalt.AddBox(new Vector3(extent * 0.5f, 0.01f, z), new Vector3(extent, 0.02f, rw), M("Asphalt"));
                // Edge lines
                lines.AddBox(new Vector3(extent * 0.5f, 0.03f, z - rw * 0.5f + 0.6f), new Vector3(extent, 0.02f, 0.18f), M("RoadLineWhite"));
                lines.AddBox(new Vector3(extent * 0.5f, 0.03f, z + rw * 0.5f - 0.6f), new Vector3(extent, 0.02f, 0.18f), M("RoadLineWhite"));
                // Dashed centre line, skipping intersections
                for (float x = 3f; x < extent - 3f; x += 6f)
                {
                    bool nearJunction = false;
                    for (int ix = 0; ix <= CityLayout.GridSize; ix++)
                        if (Mathf.Abs(x - (ix * CityLayout.Cell + rw * 0.5f)) < 10f) nearJunction = true;
                    if (!nearJunction)
                        lines.AddBox(new Vector3(x, 0.03f, z), new Vector3(3f, 0.02f, 0.2f), M("RoadLineYellow"));
                }
            }

            for (int ix = 0; ix <= CityLayout.GridSize; ix++)
            {
                float x = ix * CityLayout.Cell + rw * 0.5f;
                for (int iz = 0; iz < CityLayout.GridSize; iz++)
                {
                    float z0 = iz * CityLayout.Cell + rw;
                    asphalt.AddBox(new Vector3(x, 0.01f, z0 + CityLayout.BlockSize * 0.5f), new Vector3(rw, 0.02f, CityLayout.BlockSize), M("Asphalt"));
                    lines.AddBox(new Vector3(x - rw * 0.5f + 0.6f, 0.03f, z0 + CityLayout.BlockSize * 0.5f), new Vector3(0.18f, 0.02f, CityLayout.BlockSize), M("RoadLineWhite"));
                    lines.AddBox(new Vector3(x + rw * 0.5f - 0.6f, 0.03f, z0 + CityLayout.BlockSize * 0.5f), new Vector3(0.18f, 0.02f, CityLayout.BlockSize), M("RoadLineWhite"));
                    for (float z = z0 + 3f; z < z0 + CityLayout.BlockSize - 3f; z += 6f)
                        lines.AddBox(new Vector3(x, 0.03f, z), new Vector3(0.2f, 0.02f, 3f), M("RoadLineYellow"));
                }
            }

            // Zebra crossings & stop lines at every intersection approach.
            foreach (var j in layout.Intersections)
            {
                for (int s = -3; s <= 3; s++)
                {
                    lines.AddBox(new Vector3(j.x + s * 1.7f, 0.03f, j.y + 8.6f), new Vector3(0.7f, 0.02f, 3f), M("RoadLineWhite"));
                    lines.AddBox(new Vector3(j.x + s * 1.7f, 0.03f, j.y - 8.6f), new Vector3(0.7f, 0.02f, 3f), M("RoadLineWhite"));
                    lines.AddBox(new Vector3(j.x + 8.6f, 0.03f, j.y + s * 1.7f), new Vector3(3f, 0.02f, 0.7f), M("RoadLineWhite"));
                    lines.AddBox(new Vector3(j.x - 8.6f, 0.03f, j.y + s * 1.7f), new Vector3(3f, 0.02f, 0.7f), M("RoadLineWhite"));
                }
                // Stop lines behind zebra crossings
                lines.AddBox(new Vector3(j.x, 0.03f, j.y + 10.7f), new Vector3(rw - 1.6f, 0.02f, 0.35f), M("RoadLineWhite"));
                lines.AddBox(new Vector3(j.x, 0.03f, j.y - 10.7f), new Vector3(rw - 1.6f, 0.02f, 0.35f), M("RoadLineWhite"));
                lines.AddBox(new Vector3(j.x + 10.7f, 0.03f, j.y), new Vector3(0.35f, 0.02f, rw - 1.6f), M("RoadLineWhite"));
                lines.AddBox(new Vector3(j.x - 10.7f, 0.03f, j.y), new Vector3(0.35f, 0.02f, rw - 1.6f), M("RoadLineWhite"));
            }

            StaticMesh("Roads", asphalt, root, true);
            StaticMesh("RoadMarkings", lines, root, false);
        }

        static void BuildSidewalks(Transform root, CityLayout layout)
        {
            var mb = new MeshBuilder();
            var curbs = new MeshBuilder();
            float sw = CityLayout.SidewalkWidth;
            float bs = CityLayout.BlockSize;
            for (int row = 0; row < CityLayout.GridSize; row++)
            {
                for (int col = 0; col < CityLayout.GridSize; col++)
                {
                    var r = CityLayout.BlockRect(row, col);
                    float cx = r.center.x, cz = r.center.y;
                    mb.AddBox(new Vector3(cx, 0.075f, r.yMax - sw * 0.5f), new Vector3(bs, 0.15f, sw), M("Sidewalk"));
                    mb.AddBox(new Vector3(cx, 0.075f, r.yMin + sw * 0.5f), new Vector3(bs, 0.15f, sw), M("Sidewalk"));
                    mb.AddBox(new Vector3(r.xMax - sw * 0.5f, 0.075f, cz), new Vector3(sw, 0.15f, bs - sw * 2f), M("Sidewalk"));
                    mb.AddBox(new Vector3(r.xMin + sw * 0.5f, 0.075f, cz), new Vector3(sw, 0.15f, bs - sw * 2f), M("Sidewalk"));

                    // Outer curbstone edges
                    curbs.AddBox(new Vector3(cx, 0.09f, r.yMax - 0.18f), new Vector3(bs, 0.18f, 0.36f), M("Curb"));
                    curbs.AddBox(new Vector3(cx, 0.09f, r.yMin + 0.18f), new Vector3(bs, 0.18f, 0.36f), M("Curb"));
                    curbs.AddBox(new Vector3(r.xMax - 0.18f, 0.09f, cz), new Vector3(0.36f, 0.18f, bs - 0.72f), M("Curb"));
                    curbs.AddBox(new Vector3(r.xMin + 0.18f, 0.09f, cz), new Vector3(0.36f, 0.18f, bs - 0.72f), M("Curb"));
                }
            }
            StaticMesh("Sidewalks", mb, root, true);
            StaticMesh("Curbs", curbs, root, false);
        }

        // ---------------- Blocks ----------------

        static readonly string[] HouseWalls = { "WallCream", "WallPeach", "WallTeal", "WallMustard", "WallPink", "WallBlue", "WallLavender" };

        static GameObject RandomHouse(Transform root, System.Random rng, float x, float z, float yaw, CityRegistry registry)
        {
            float w = 8.5f + (float)rng.NextDouble() * 2.5f;
            float d = 8f + (float)rng.NextDouble() * 2f;
            int floors = rng.Next(1, 3);
            string wall = HouseWalls[rng.Next(HouseWalls.Length)];
            bool sloped = rng.NextDouble() < 0.4;
            bool tank = rng.NextDouble() < 0.7;
            var house = PropFactory.House(w, d, floors, wall, sloped, tank);
            Place(house, root, x, z, yaw);
            registry.customerHouses.Add(house.transform);
            return house;
        }

        static void BuildBlocks(Transform root, CityLayout layout, CityRegistry registry, System.Random rng)
        {
            for (int row = 0; row < CityLayout.GridSize; row++)
            {
                for (int col = 0; col < CityLayout.GridSize; col++)
                {
                    Vector2 c = CityLayout.BlockCenter(row, col);
                    switch (CityLayout.KindAt(row, col))
                    {
                        case CityLayout.BlockKind.ResidentialA:
                        case CityLayout.BlockKind.ResidentialC:
                            BuildResidential(root, c, rng, registry, CityLayout.KindAt(row, col) == CityLayout.BlockKind.ResidentialC);
                            break;
                        case CityLayout.BlockKind.Commercial:
                            BuildCommercial(root, c, registry);
                            break;
                        case CityLayout.BlockKind.PetrolStation:
                            BuildPetrol(root, c, registry);
                            break;
                        case CityLayout.BlockKind.Park:
                            BuildPark(root, c, rng, registry);
                            break;
                        case CityLayout.BlockKind.Apartments:
                            BuildApartments(root, c, registry);
                            break;
                        case CityLayout.BlockKind.Garage:
                            BuildGarageBlock(root, c, registry);
                            break;
                        case CityLayout.BlockKind.ResidentialB:
                            BuildTempleStreet(root, c, rng, registry);
                            break;
                        case CityLayout.BlockKind.MixedShops:
                            BuildMarket(root, c, registry);
                            break;
                    }
                }
            }
        }

        static void BuildResidential(Transform root, Vector2 c, System.Random rng, CityRegistry registry, bool construction)
        {
            float[] xs = { c.x - 26f, c.x, c.x + 26f };
            foreach (float x in xs)
            {
                RandomHouse(root, rng, x, c.y - 29f, 180f, registry);
                if (!(construction && x > c.x + 20f))
                    RandomHouse(root, rng, x, c.y + 29f, 0f, registry);
            }
            if (construction)
                Place(PropFactory.UnderConstruction(), root, c.x + 26f, c.y + 26f, 0f);
            for (int i = 0; i < 4; i++)
                Place(rng.NextDouble() < 0.5 ? PropFactory.TreeA() : PropFactory.TreeB(),
                    root, c.x - 30f + i * 20f, c.y + (i % 2 == 0 ? -8f : 8f), 0f);
        }

        static void BuildCommercial(Transform root, Vector2 c, CityRegistry registry)
        {
            var shops = new (string name, string wall, string sign, string awn)[]
            {
                ("Spice Garden", "WallCream", "SignGreen", "AwningGreen"),
                ("Biryani House", "WallPeach", "SignRed", "AwningRed"),
                ("Dosa Corner", "WallMustard", "SignYellow", "AwningRed"),
                ("Sweet Mart", "WallWhite", "SignOrange", "AwningGreen"),
            };
            for (int i = 0; i < shops.Length; i++)
            {
                var s = shops[i];
                var shop = PropFactory.ShopUnit(s.wall, s.sign, s.name, s.awn);
                Place(shop, root, c.x - 9f + i * 6f, c.y + 32f, 0f);
                if (i < 3) registry.restaurants.Add(shop.transform); // first three are food restaurants
            }
            Place(PropFactory.Warehouse(18f, 12f), root, c.x, c.y - 26f, 0f);
            Place(PropFactory.Car("CarWhite"), root, c.x - 18f, c.y + 2f, 90f);
            Place(PropFactory.Car("CarBlue"), root, c.x - 8f, c.y + 2f, 90f);
            Place(PropFactory.AutoRickshaw(), root, c.x + 8f, c.y + 2f, 90f);
            Place(PropFactory.ScooterProp("ScooterRed"), root, c.x + 16f, c.y + 2f, 90f);
            Place(PropFactory.Bench(), root, c.x - 6f, c.y + 38f, 0f);
            Place(PropFactory.Bench(), root, c.x + 6f, c.y + 38f, 0f);
            Place(PropFactory.Billboard("SHUU EATS", "Fast Delivery Across The City"), root, c.x + 30f, c.y + 38f, 0f);
            Place(PropFactory.Bin(), root, c.x + 20f, c.y + 38f, 0f);
        }

        static void BuildPetrol(Transform root, Vector2 c, CityRegistry registry)
        {
            var station = PropFactory.PetrolStation();
            Place(station, root, c.x + 5f, c.y, -90f);
            AddZone(station.transform, new Vector3(0f, 2f, 0f), new Vector3(12f, 4f, 8f), ServiceZone.ServiceKind.Fuel, 1.2f);
            registry.fuelStation = station.transform;
            Place(PropFactory.AutoRickshaw(), root, c.x - 22f, c.y + 24f, 90f);
            Place(PropFactory.UtilityBox(), root, c.x - 24f, c.y - 20f, 90f);
            Place(PropFactory.TreeA(), root, c.x + 26f, c.y + 30f, 0f);
            Place(PropFactory.TreeB(), root, c.x + 26f, c.y - 30f, 0f);
        }

        static void BuildPark(Transform root, Vector2 c, System.Random rng, CityRegistry registry)
        {
            var mb = new MeshBuilder();
            mb.AddBox(new Vector3(c.x, 0.16f, c.y), new Vector3(70f, 0.04f, 3f), M("PathStone"));
            mb.AddBox(new Vector3(c.x, 0.16f, c.y), new Vector3(3f, 0.04f, 70f), M("PathStone"));
            StaticMesh("ParkPaths", mb, root, false);

            registry.park = Place(PropFactory.Fountain(), root, c.x, c.y, 0f).transform;
            Place(PropFactory.Gazebo(), root, c.x + 20f, c.y + 18f, 0f);
            Place(PropFactory.Bench(), root, c.x - 8f, c.y + 6f, 90f);
            Place(PropFactory.Bench(), root, c.x + 8f, c.y - 6f, -90f);
            Place(PropFactory.Bench(), root, c.x - 6f, c.y - 14f, 0f);
            for (int i = 0; i < 12; i++)
            {
                float x = c.x - 32f + (float)rng.NextDouble() * 64f;
                float z = c.y - 32f + (float)rng.NextDouble() * 64f;
                if (Mathf.Abs(x - c.x) < 6f || Mathf.Abs(z - c.y) < 6f) continue;
                Place(rng.NextDouble() < 0.6 ? PropFactory.TreeA() : PropFactory.TreeB(), root, x, z, (float)rng.NextDouble() * 360f);
            }
            Place(PropFactory.Hedge(70f), root, c.x, c.y - 38f, 0f);
            Place(PropFactory.Hedge(70f), root, c.x, c.y + 38f, 0f);
            Place(PropFactory.Hedge(70f), root, c.x - 38f, c.y, 90f);
            Place(PropFactory.Hedge(70f), root, c.x + 38f, c.y, 90f);
            Place(PropFactory.Bin(), root, c.x + 5f, c.y + 5f, 0f);
        }

        static void BuildApartments(Transform root, Vector2 c, CityRegistry registry)
        {
            var a = Place(PropFactory.Apartment(16f, 12f, 5, "WallPeach", "SUNRISE A"), root, c.x - 19f, c.y + 24f, 0f);
            var b = Place(PropFactory.Apartment(16f, 12f, 5, "WallTeal", "SUNRISE B"), root, c.x + 19f, c.y + 24f, 0f);
            var d = Place(PropFactory.Apartment(16f, 12f, 4, "WallCream", "SUNRISE C"), root, c.x, c.y - 24f, 180f);
            registry.customerHouses.Add(a.transform);
            registry.customerHouses.Add(b.transform);
            registry.customerHouses.Add(d.transform);
            Place(PropFactory.TreeA(), root, c.x - 8f, c.y, 0f);
            Place(PropFactory.TreeB(), root, c.x + 8f, c.y, 0f);
            Place(PropFactory.Bench(), root, c.x, c.y + 5f, 180f);
            Place(PropFactory.Car("CarRed"), root, c.x + 34f, c.y - 10f, 90f);
            Place(PropFactory.Car("CarGray"), root, c.x + 34f, c.y + 4f, 90f);
            Place(PropFactory.ScooterProp("ScooterTeal"), root, c.x + 34f, c.y + 14f, 90f);
        }

        static void BuildGarageBlock(Transform root, Vector2 c, CityRegistry registry)
        {
            var garage = PropFactory.Garage();
            Place(garage, root, c.x + 8f, c.y, -90f);
            AddZone(garage.transform, new Vector3(0f, 1.5f, 8f), new Vector3(7f, 3f, 6f), ServiceZone.ServiceKind.Repair, 12f);
            registry.garage = garage.transform;
            Place(PropFactory.ScooterProp("ScooterRed"), root, c.x - 12f, c.y - 14f, -90f);
            Place(PropFactory.ScooterProp("ScooterTeal"), root, c.x - 12f, c.y - 8f, -90f);
            Place(PropFactory.ScooterProp("ScooterRed"), root, c.x - 12f, c.y + 12f, -90f);
            Place(PropFactory.Billboard("SHUU GARAGE", "Repairs And Upgrades"), root, c.x - 24f, c.y + 26f, -90f);
            Place(PropFactory.UtilityBox(), root, c.x - 24f, c.y - 26f, -90f);
            Place(PropFactory.Bin(), root, c.x - 16f, c.y + 20f, 0f);
            Place(PropFactory.TreeA(), root, c.x + 26f, c.y + 30f, 0f);
        }

        static void BuildTempleStreet(Transform root, Vector2 c, System.Random rng, CityRegistry registry)
        {
            Place(PropFactory.Temple(), root, c.x, c.y + 16f, 0f);
            RandomHouse(root, rng, c.x - 26f, c.y - 27f, 180f, registry);
            RandomHouse(root, rng, c.x + 26f, c.y - 27f, 180f, registry);
            RandomHouse(root, rng, c.x - 26f, c.y + 27f, 0f, registry);
            RandomHouse(root, rng, c.x + 26f, c.y + 27f, 0f, registry);
            Place(PropFactory.TreeA(), root, c.x - 12f, c.y + 16f, 0f);
            Place(PropFactory.TreeB(), root, c.x + 12f, c.y + 16f, 0f);
            Place(PropFactory.FruitCart(), root, c.x + 14f, c.y - 34f, 0f);
        }

        static void BuildMarket(Transform root, Vector2 c, CityRegistry registry)
        {
            var shops = new (string name, string wall, string sign, string awn)[]
            {
                ("Kirana Store", "WallTeal", "SignBlue", "AwningRed"),
                ("MedPlus", "WallWhite", "SignGreen", "AwningGreen"),
                ("Electro World", "WallBlue", "SignBlue", "AwningRed"),
                ("Chai Point", "WallMustard", "SignOrange", "AwningGreen"),
            };
            for (int i = 0; i < shops.Length; i++)
            {
                var s = shops[i];
                var shop = PropFactory.ShopUnit(s.wall, s.sign, s.name, s.awn);
                Place(shop, root, c.x - 9f + i * 6f, c.y - 32f, 180f);
                if (s.name == "Chai Point") registry.restaurants.Add(shop.transform);
            }
            Place(PropFactory.BusStop(), root, c.x + 18f, c.y - 40f, 180f);
            Place(PropFactory.Bus(), root, c.x + 16f, c.y - 49f, 90f);
            Place(PropFactory.FruitCart(), root, c.x - 16f, c.y - 40f, 0f);
            RandomHouse(root, new System.Random(7), c.x - 16f, c.y + 28f, 0f, registry);
            RandomHouse(root, new System.Random(8), c.x + 16f, c.y + 28f, 0f, registry);
            Place(PropFactory.TreeB(), root, c.x, c.y + 10f, 0f);
        }

        // ---------------- Street furniture ----------------

        static void BuildStreetFurniture(Transform root, CityLayout layout, System.Random rng)
        {
            float extent = CityLayout.Extent;
            float rw = CityLayout.RoadWidth;

            // Streetlights along horizontal roads.
            for (int iz = 0; iz <= CityLayout.GridSize; iz++)
            {
                float z = iz * CityLayout.Cell + rw * 0.5f;
                int side = 0;
                for (float x = 25f; x < extent - 10f; x += 45f)
                {
                    bool south = side % 2 == 0;
                    Place(PropFactory.Streetlight(), root, x, z + (south ? -8.3f : 8.3f), south ? 0f : 180f);
                    side++;
                }
            }
            // Streetlights along vertical roads.
            for (int ix = 0; ix <= CityLayout.GridSize; ix++)
            {
                float x = ix * CityLayout.Cell + rw * 0.5f;
                int side = 0;
                for (float z = 40f; z < extent - 10f; z += 45f)
                {
                    bool west = side % 2 == 0;
                    Place(PropFactory.Streetlight(), root, x + (west ? -8.3f : 8.3f), z, west ? 90f : -90f);
                    side++;
                }
            }

            // Traffic signals & road signs at central intersections.
            for (int ix = 1; ix <= 2; ix++)
            {
                for (int iz = 1; iz <= 2; iz++)
                {
                    float cx = ix * CityLayout.Cell + rw * 0.5f;
                    float cz = iz * CityLayout.Cell + rw * 0.5f;
                    var a = Place(PropFactory.TrafficLightPole(), root, cx - 8.5f, cz + 8.5f, 180f);
                    var b = Place(PropFactory.TrafficLightPole(), root, cx + 8.5f, cz - 8.5f, -90f);
                    b.GetComponent<TrafficLightController>().phaseOffset = 9f;

                    Place(PropFactory.TrafficSign("40", "SignBlue"), root, cx - 9.2f, cz - 11.5f, 0f);
                    Place(PropFactory.TrafficSign("STOP", "SignRed"), root, cx + 9.2f, cz + 11.5f, 180f);
                }
            }

            // Sidewalk trees, planter boxes, bins, manholes, speed breakers.
            for (int row = 0; row < CityLayout.GridSize; row++)
            {
                for (int col = 0; col < CityLayout.GridSize; col++)
                {
                    var r = CityLayout.BlockRect(row, col);
                    float[] fr = { 0.22f, 0.78f };
                    foreach (float f in fr)
                    {
                        float x = r.xMin + f * r.width;
                        double pick = rng.NextDouble();
                        var treeA = pick < 0.38 ? PropFactory.TreeA() : (pick < 0.72 ? PropFactory.TreeB() : PropFactory.TreeC());
                        Place(treeA, root, x, r.yMin + 1.8f, 0f);
                        double pick2 = rng.NextDouble();
                        var treeB = pick2 < 0.38 ? PropFactory.TreeA() : (pick2 < 0.72 ? PropFactory.TreeB() : PropFactory.TreeC());
                        Place(treeB, root, x, r.yMax - 1.8f, 0f);
                    }
                    if (rng.NextDouble() < 0.6)
                        Place(PropFactory.Bin(), root, r.xMin + 1.8f, r.center.y, 0f);
                    if (rng.NextDouble() < 0.75)
                        Place(PropFactory.PlanterBox(), root, r.center.x, r.yMin + 1.4f, 0f);
                }
            }

            for (int i = 0; i < 10; i++)
            {
                float x = 20f + (float)rng.NextDouble() * (extent - 40f);
                float z = 20f + (float)rng.NextDouble() * (extent - 40f);
                Place(PropFactory.Manhole(), root, x, z, 0f, 0.02f);
            }

            Place(PropFactory.SpeedBreaker(12f), root, 56f, 105f, 0f);
            Place(PropFactory.SpeedBreaker(12f), root, 203f, 154f, 90f);
            Place(PropFactory.SpeedBreaker(12f), root, 154f, 203f, 0f);
            Place(PropFactory.UtilityBox(), root, 112f + 1.8f, 60f, 90f);
            Place(PropFactory.UtilityBox(), root, 196f - 1.8f, 240f, -90f);

            // Electric utility poles along main avenues
            for (int iz = 0; iz <= CityLayout.GridSize; iz++)
            {
                float z = iz * CityLayout.Cell + rw * 0.5f;
                for (float x = 45f; x < extent - 20f; x += 65f)
                    Place(PropFactory.UtilityPole(), root, x, z + 9.4f, 0f);
            }
        }

        // ---------------- Boundary & skyline ----------------

        static void BuildBoundary(Transform root, CityLayout layout, System.Random rng)
        {
            float extent = CityLayout.Extent;

            // South and west edges stay closed. North and east edges are built as
            // segmented walls with gate openings by MissionWorldBuilder.
            AddWall(root, new Vector3(extent * 0.5f, 4f, -1.5f), new Vector3(extent + 4f, 8f, 1f));
            AddWall(root, new Vector3(-1.5f, 4f, extent * 0.5f), new Vector3(1f, 8f, extent + 4f));

            // Hedges between road openings on each edge.
            float[] centers = { 56f, 154f, 252f };
            foreach (float c in centers)
            {
                Place(PropFactory.Hedge(80f), root, c, -0.5f, 0f);
                Place(PropFactory.Hedge(80f), root, c, extent + 0.5f, 0f);
                Place(PropFactory.Hedge(80f), root, -0.5f, c, 90f);
                Place(PropFactory.Hedge(80f), root, extent + 0.5f, c, 90f);
            }

            // Distant low-detail skyline, faded by fog (no colliders).
            string[] muted = { "WallBlue", "ConcreteGray", "Parapet", "WallLavender", "RoofSlab" };
            Vector2 mid = new Vector2(extent * 0.5f, extent * 0.5f);
            for (int i = 0; i < 36; i++)
            {
                float angle = i * 2f * Mathf.PI / 36f + (float)rng.NextDouble() * 0.1f;
                float radius = 200f + (float)rng.NextDouble() * 70f;
                float w = 12f + (float)rng.NextDouble() * 14f;
                float h = 10f + (float)rng.NextDouble() * 35f;
                float d = 12f + (float)rng.NextDouble() * 14f;
                var mb = new MeshBuilder();
                mb.AddBox(new Vector3(0f, h * 0.5f - 0.5f, 0f), new Vector3(w, h, d), M(muted[rng.Next(muted.Length)]));
                var go = ModelFactory.MeshObject("Skyline", mb, Env, root);
                go.transform.localPosition = new Vector3(mid.x + Mathf.Cos(angle) * radius, 0f, mid.y + Mathf.Sin(angle) * radius);
                go.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            }
        }

        static void AddWall(Transform root, Vector3 center, Vector3 size)
        {
            var go = new GameObject("BoundaryWall");
            go.layer = Env;
            go.transform.SetParent(root, false);
            go.transform.localPosition = center;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
        }
    }
}
