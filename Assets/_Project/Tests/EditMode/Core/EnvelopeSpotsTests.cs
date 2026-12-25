using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class EnvelopeSpotsTests
    {
        const int MinSteps = 5;

        static GridMap Level1() => GridMap.Parse(LevelOne.Def().map);

        [Test]
        public void Spots_AreOpenFloor_AwayFromTheStart()
        {
            GridMap map = Level1();
            Cell[] spots = EnvelopeSpots.In(map, MinSteps);
            Assert.IsNotEmpty(spots);
            var path = new List<Cell>();
            foreach (Cell spot in spots)
            {
                TileKind kind = map.At(spot);
                Assert.IsTrue(kind == TileKind.Floor || kind == TileKind.Shadow, spot + " is " + kind);
                Assert.IsTrue(GridPath.Find(map, map.Start, spot, path), spot + " is not reachable");
                Assert.Greater(path.Count, MinSteps, spot.ToString());
                Assert.IsFalse(path.Exists(map.IsExit), spot + " lies behind the exit");
            }
        }

        [Test]
        public void ACellBehindTheExit_IsNoSpot()
        {
            GridMap map = GridMap.Parse(new[] { "##########", "#P...E...#", "##########" });
            Cell[] spots = EnvelopeSpots.In(map, 1);
            CollectionAssert.Contains(spots, new Cell(3, 1));
            CollectionAssert.DoesNotContain(spots, new Cell(6, 1));
            CollectionAssert.DoesNotContain(spots, new Cell(5, 1));
        }

        [Test]
        public void TheSameSeed_GivesTheSameSpot()
        {
            Cell[] spots = EnvelopeSpots.In(Level1(), MinSteps);
            Assert.AreEqual(EnvelopeSpots.Pick(spots, 7), EnvelopeSpots.Pick(spots, 7));
            Assert.IsTrue(EnvelopeSpots.Pick(spots, 7).HasValue);
            var seen = new HashSet<Cell>();
            for (ulong seed = 0; seed < 200; seed++) seen.Add(EnvelopeSpots.Pick(spots, seed).Value);
            Assert.Greater(seen.Count, 10, "the seed should move it around");
        }

        [Test]
        public void AMapWithoutRoom_HasNone()
        {
            GridMap map = GridMap.Parse(new[] { "####", "#PE#", "####" });
            Cell[] spots = EnvelopeSpots.In(map, MinSteps);
            Assert.IsEmpty(spots);
            Assert.IsNull(EnvelopeSpots.Pick(spots, 1));
        }
    }
}
