using System;
using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class PrisonMapTests
    {
        static readonly PrisonMap Map = new PrisonMap(new PrisonConfig());

        [Test]
        public void TheFirstCell_IsThePlayers()
        {
            Assert.AreEqual(0, Map.RoomAt(Map.Home));
            Assert.AreEqual(Map.Home.X, Map.Prisoner(0).X);
        }

        [Test]
        public void EveryCell_HasItsPrisonerItsSpotAndItsDoor()
        {
            for (int room = 0; room < PrisonMap.Rooms; room++)
            {
                Assert.AreEqual(room, Map.RoomAt(Map.Prisoner(room)));
                Assert.AreEqual(room, Map.RoomAt(Map.Spot(room)));
                Assert.AreEqual(room, Map.RoomAt(Map.Door(room)), "a doorway is still the cell");
                Assert.AreEqual(room > 0, Map.Floor.IsBlocked(Cell.Of(Map.Prisoner(room))), "nobody walks through a prisoner");
                Assert.IsTrue(GridPath.Find(Map.Floor, Cell.Of(Map.Home), Cell.Of(Map.Spot(room)), new List<Cell>()));
            }
        }

        [Test]
        public void TheCorridor_IsAsWideAsItIsDrawn()
        {
            float y = Map.Door(0).Y;
            Assert.AreEqual(PrisonMap.Corridor, Map.RoomAt(new Vec2(Map.CorridorX - 0.87f, y)));
            Assert.AreEqual(0, Map.RoomAt(new Vec2(Map.CorridorX - 0.89f, y)));
            Assert.AreEqual(1, Map.RoomAt(new Vec2(Map.CorridorX + 0.89f, y)));
        }

        [Test]
        public void TheGuardsMap_HasOnlyTheCorridor()
        {
            for (int y = 0; y < Map.Sight.Height; y++)
                for (int x = 0; x < Map.Sight.Width; x++)
                    Assert.AreEqual(x != Cell.Of(new Vec2(Map.CorridorX, 0f)).X || Map.Floor.IsBlocked(new Cell(x, y)), Map.Sight.IsBlocked(new Cell(x, y)));
            Assert.IsFalse(Map.Sight.IsBlocked(Cell.Of(Map.ToSight(new Vec2(Map.CorridorX - 0.87f, 9.5f)))), "all of the drawn corridor is in his sight");
        }

        [TestCase(3, "#C.P.#...C.C#")]
        [TestCase(3, "#C.C.....C.C#")]
        [TestCase(7, "#C.C.#.#.C.C#")]
        public void ABrokenMap_IsRefused(int row, string line)
        {
            var config = new PrisonConfig();
            config.map[row] = line;
            Assert.Throws<ArgumentException>(() => new PrisonMap(config));
        }
    }
}
