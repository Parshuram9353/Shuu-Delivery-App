using System.Linq;
using NUnit.Framework;
using FoodDelivery.Missions;
using FoodDelivery.World;

namespace FoodDelivery.Tests
{
    public class MissionCatalogTests
    {
        [Test]
        public void Catalog_Has_AtLeast_Ten_Orders()
        {
            Assert.GreaterOrEqual(MissionCatalog.SampleOrders().Count, 10);
        }

        [Test]
        public void Orders_Reference_Valid_Registry_Indices()
        {
            // City builder registers exactly 4 restaurants and at least 12 customer anchors.
            int restaurants = 4;
            int houses = 12;
            foreach (var order in MissionCatalog.SampleOrders())
            {
                Assert.GreaterOrEqual(order.RestaurantIndex, 0);
                Assert.GreaterOrEqual(order.HouseIndex, 0);
                Assert.Less(order.RestaurantIndex, restaurants);
                Assert.Less(order.HouseIndex, houses);
                Assert.Greater(order.BaseReward, 0);
                Assert.IsFalse(string.IsNullOrEmpty(order.FoodName));
            }
        }

        [Test]
        public void Orders_Use_More_Than_One_Restaurant_And_House()
        {
            var orders = MissionCatalog.SampleOrders();
            Assert.GreaterOrEqual(orders.Select(o => o.RestaurantIndex).Distinct().Count(), 3);
            Assert.GreaterOrEqual(orders.Select(o => o.HouseIndex).Distinct().Count(), 8);
        }

        [Test]
        public void TimeLimit_Scales_With_Route_And_Has_Floor()
        {
            Assert.GreaterOrEqual(MissionCatalog.TimeLimitFor(30f), 70f);
            Assert.Greater(MissionCatalog.TimeLimitFor(500f), MissionCatalog.TimeLimitFor(100f));
            // 300 m route: ~25 + 300/9*1.7 ~ 82 s.
            Assert.AreEqual(82f, MissionCatalog.TimeLimitFor(300f), 1f);
        }

        [Test]
        public void Xp_Scales_With_Route_And_Reward()
        {
            Assert.Greater(MissionCatalog.XpFor(400f, 100), MissionCatalog.XpFor(100f, 50));
        }

        [Test]
        public void Traffic_Circuits_Cover_Every_Block_And_Stay_On_Roads()
        {
            var layout = new CityLayout();
            layout.Build();
            var circuits = FoodDelivery.World.TrafficAI.BlockCircuits(layout);

            Assert.AreEqual(CityLayout.GridSize * CityLayout.GridSize, circuits.Count);
            foreach (var path in circuits)
            {
                Assert.AreEqual(4, path.Length);
                foreach (var p in path)
                {
                    // Every waypoint lies on some road rectangle of the grid.
                    bool onRoad = layout.RoadRects.Any(r => r.Contains(new UnityEngine.Vector2(p.x, p.z)));
                    if (!onRoad)
                    {
                        // Lane offsets can push a corner just outside the road rect; it must
                        // still be within the road corridor (within lane distance of a road edge).
                        onRoad = layout.RoadRects.Any(r =>
                            r.xMin - 4f <= p.x && p.x <= r.xMax + 4f && r.yMin - 4f <= p.z && p.z <= r.yMax + 4f &&
                            (p.x >= r.xMin - 4f && p.x <= r.xMax + 4f) && (p.z >= r.yMin - 4f && p.z <= r.yMax + 4f));
                    }
                    Assert.IsTrue(onRoad, "Traffic waypoint off-road at " + p);
                }
            }
        }
    }
}
