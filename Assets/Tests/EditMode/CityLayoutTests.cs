using NUnit.Framework;
using UnityEngine;
using FoodDelivery.World;

namespace FoodDelivery.Tests
{
    public class CityLayoutTests
    {
        CityLayout layout;

        [SetUp]
        public void SetUp()
        {
            layout = new CityLayout();
            layout.Build();
        }

        [Test]
        public void Build_ProducesNinePointsOfInterest()
        {
            Assert.AreEqual(9, layout.PointsOfInterest.Count);
        }

        [Test]
        public void Build_ContainsAllRequiredServices()
        {
            var kinds = new System.Collections.Generic.HashSet<CityLayout.BlockKind>();
            foreach (var poi in layout.PointsOfInterest) kinds.Add(poi.Kind);
            Assert.IsTrue(kinds.Contains(CityLayout.BlockKind.Commercial), "Restaurant street missing");
            Assert.IsTrue(kinds.Contains(CityLayout.BlockKind.Garage), "Garage missing");
            Assert.IsTrue(kinds.Contains(CityLayout.BlockKind.PetrolStation), "Fuel station missing");
            Assert.IsTrue(kinds.Contains(CityLayout.BlockKind.Park), "Park missing");
            Assert.IsTrue(kinds.Contains(CityLayout.BlockKind.Apartments), "Apartments missing");
        }

        [Test]
        public void Build_IsDeterministic()
        {
            var other = new CityLayout();
            other.Build();
            Assert.AreEqual(layout.PointsOfInterest.Count, other.PointsOfInterest.Count);
            for (int i = 0; i < layout.PointsOfInterest.Count; i++)
            {
                Assert.AreEqual(layout.PointsOfInterest[i].BlockCenter, other.PointsOfInterest[i].BlockCenter);
                Assert.AreEqual(layout.PointsOfInterest[i].Name, other.PointsOfInterest[i].Name);
            }
        }

        [Test]
        public void Blocks_DoNotOverlapRoads()
        {
            for (int row = 0; row < CityLayout.GridSize; row++)
                for (int col = 0; col < CityLayout.GridSize; col++)
                    Assert.IsFalse(layout.OverlapsRoad(CityLayout.BlockRect(row, col)),
                        $"Block ({row},{col}) overlaps a road");
        }

        [Test]
        public void Blocks_StayInsideDistrict()
        {
            for (int row = 0; row < CityLayout.GridSize; row++)
            {
                for (int col = 0; col < CityLayout.GridSize; col++)
                {
                    var r = CityLayout.BlockRect(row, col);
                    Assert.GreaterOrEqual(r.xMin, 0f);
                    Assert.GreaterOrEqual(r.yMin, 0f);
                    Assert.LessOrEqual(r.xMax, CityLayout.Extent);
                    Assert.LessOrEqual(r.yMax, CityLayout.Extent);
                }
            }
        }

        [Test]
        public void Grid_HasSixteenIntersections()
        {
            Assert.AreEqual(16, layout.Intersections.Count);
            Assert.AreEqual(308f, CityLayout.Extent, 0.001f);
        }

        [Test]
        public void SpawnPoint_SitsOnARoad()
        {
            Vector2 spawn = layout.SpawnPosition;
            bool onRoad = false;
            foreach (var road in layout.RoadRects)
                if (road.Contains(spawn)) onRoad = true;
            Assert.IsTrue(onRoad, "Spawn must be on a road so the scooter starts on asphalt");
        }
    }
}
