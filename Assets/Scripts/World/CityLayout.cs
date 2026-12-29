using System.Collections.Generic;
using UnityEngine;

namespace FoodDelivery.World
{
    /// <summary>
    /// Deterministic, engine-agnostic description of the starter district.
    /// Shared by the editor city builder and by EditMode tests.
    /// Pure data only - no GameObjects here.
    /// </summary>
    public sealed class CityLayout
    {
        public const float BlockSize = 84f;
        public const float RoadWidth = 14f;
        public const float SidewalkWidth = 3.5f;
        public const int GridSize = 3; // 3x3 blocks
        public const float Cell = BlockSize + RoadWidth; // 98
        public const float Extent = GridSize * Cell + RoadWidth; // 308

        public enum BlockKind
        {
            ResidentialA,
            Commercial,
            PetrolStation,
            Park,
            Apartments,
            Garage,
            ResidentialB,
            MixedShops,
            ResidentialC
        }

        public struct Poi
        {
            public string Name;
            public BlockKind Kind;
            public Vector2 BlockCenter;
            public Rect BlockRect;
        }

        public readonly List<Poi> PointsOfInterest = new List<Poi>();
        public readonly List<Rect> RoadRects = new List<Rect>();
        public readonly List<Vector2> Intersections = new List<Vector2>();

        /// <summary>Block (row, col) center in world XZ. Row 0 is south.</summary>
        public static Vector2 BlockCenter(int row, int col)
        {
            float edge = RoadWidth;
            return new Vector2(
                edge + col * Cell + BlockSize * 0.5f,
                edge + row * Cell + BlockSize * 0.5f);
        }

        public static Rect BlockRect(int row, int col)
        {
            Vector2 c = BlockCenter(row, col);
            return new Rect(c.x - BlockSize * 0.5f, c.y - BlockSize * 0.5f, BlockSize, BlockSize);
        }

        public static BlockKind KindAt(int row, int col)
        {
            // row 0 (south): houses | restaurants | petrol
            // row 1 (mid):   park   | apartments  | garage
            // row 2 (north): houses | shops       | houses
            if (row == 0) return col == 0 ? BlockKind.ResidentialA : col == 1 ? BlockKind.Commercial : BlockKind.PetrolStation;
            if (row == 1) return col == 0 ? BlockKind.Park : col == 1 ? BlockKind.Apartments : BlockKind.Garage;
            return col == 0 ? BlockKind.ResidentialB : col == 1 ? BlockKind.MixedShops : BlockKind.ResidentialC;
        }

        public static string NameOf(BlockKind kind)
        {
            switch (kind)
            {
                case BlockKind.ResidentialA: return "Gandhi Nagar Homes";
                case BlockKind.Commercial: return "Food Street";
                case BlockKind.PetrolStation: return "Fuel Point";
                case BlockKind.Park: return "MG Park";
                case BlockKind.Apartments: return "Sunrise Apartments";
                case BlockKind.Garage: return "Shuu Garage";
                case BlockKind.ResidentialB: return "Temple Street";
                case BlockKind.MixedShops: return "Market Road";
                default: return "Lake View Homes";
            }
        }

        public void Build()
        {
            PointsOfInterest.Clear();
            RoadRects.Clear();
            Intersections.Clear();

            // Roads run along grid lines 0..GridSize (inclusive) on both axes.
            for (int i = 0; i <= GridSize; i++)
            {
                float center = i * Cell + RoadWidth * 0.5f;
                // Vertical road (along Z)
                RoadRects.Add(new Rect(center - RoadWidth * 0.5f, 0f, RoadWidth, Extent));
                // Horizontal road (along X)
                RoadRects.Add(new Rect(0f, center - RoadWidth * 0.5f, Extent, RoadWidth));
            }

            for (int ix = 0; ix <= GridSize; ix++)
                for (int iz = 0; iz <= GridSize; iz++)
                    Intersections.Add(new Vector2(ix * Cell + RoadWidth * 0.5f, iz * Cell + RoadWidth * 0.5f));

            for (int row = 0; row < GridSize; row++)
            {
                for (int col = 0; col < GridSize; col++)
                {
                    BlockKind kind = KindAt(row, col);
                    PointsOfInterest.Add(new Poi
                    {
                        Name = NameOf(kind),
                        Kind = kind,
                        BlockCenter = BlockCenter(row, col),
                        BlockRect = BlockRect(row, col)
                    });
                }
            }
        }

        /// <summary>Spawn point: on the road in front of the garage block (row 1, col 2).</summary>
        public Vector2 SpawnPosition
        {
            get
            {
                Vector2 garage = BlockCenter(1, 2);
                // Road west of the garage block, facing north.
                return new Vector2(garage.x - BlockSize * 0.5f - RoadWidth * 0.5f, garage.y - 10f);
            }
        }

        public float SpawnYawDegrees => 0f; // facing +Z (north)

        /// <summary>True if a world-space XZ rectangle overlaps any road (used by tests).</summary>
        public bool OverlapsRoad(Rect lot)
        {
            foreach (var road in RoadRects)
                if (road.Overlaps(lot)) return true;
            return false;
        }
    }
}
