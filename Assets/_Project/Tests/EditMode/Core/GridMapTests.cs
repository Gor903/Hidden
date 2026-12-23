using System;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class GridMapTests
    {
        static GridMap Sample() => GridMap.Parse(new[]
        {
            "#EE#",
            "#.C#",
            "#s.#",
            "#P.#",
            "####",
        });

        [Test]
        public void Parse_ReadsSize()
        {
            var map = Sample();
            Assert.AreEqual(4, map.Width);
            Assert.AreEqual(5, map.Height);
        }

        [Test]
        public void Parse_FirstRowIsTheTop()
        {
            var map = Sample();
            Assert.AreEqual(TileKind.Wall, map.At(new Cell(0, 0)));
            Assert.AreEqual(TileKind.Start, map.At(new Cell(1, 1)));
            Assert.AreEqual(TileKind.Exit, map.At(new Cell(1, 4)));
            Assert.AreEqual(TileKind.Crate, map.At(new Cell(2, 3)));
        }

        [Test]
        public void Parse_FindsStartAndExits()
        {
            var map = Sample();
            Assert.AreEqual(new Cell(1, 1), map.Start);
            Assert.AreEqual(2, map.Exits.Count);
            Assert.IsTrue(map.IsExit(new Cell(2, 4)));
            Assert.IsFalse(map.IsExit(new Cell(2, 3)));
        }

        [Test]
        public void Blocked_IsWallAndCrateOnly()
        {
            var map = Sample();
            Assert.IsTrue(map.IsBlocked(new Cell(0, 2)));
            Assert.IsTrue(map.IsBlocked(new Cell(2, 3)));
            Assert.IsFalse(map.IsBlocked(new Cell(1, 2)));
            Assert.IsFalse(map.IsBlocked(new Cell(1, 1)));
            Assert.IsFalse(map.IsBlocked(new Cell(1, 4)));
        }

        [Test]
        public void Shadow_IsOnlyShadowTiles()
        {
            var map = Sample();
            Assert.IsTrue(map.IsShadow(new Cell(1, 2)));
            Assert.IsFalse(map.IsShadow(new Cell(2, 2)));
        }

        [TestCase(-1, 1)]
        [TestCase(1, -1)]
        [TestCase(4, 1)]
        [TestCase(1, 5)]
        public void Outside_IsWall(int x, int y)
        {
            var map = Sample();
            Assert.AreEqual(TileKind.Wall, map.At(new Cell(x, y)));
            Assert.IsTrue(map.IsBlocked(new Cell(x, y)));
            Assert.IsFalse(map.IsShadow(new Cell(x, y)));
            Assert.IsFalse(map.IsExit(new Cell(x, y)));
        }

        [Test]
        public void Parse_UnevenRows_Throws()
        {
            Assert.Throws<ArgumentException>(() => GridMap.Parse(new[] { "###", "##" }));
        }

        [Test]
        public void Parse_UnknownCharacter_Throws()
        {
            Assert.Throws<ArgumentException>(() => GridMap.Parse(new[] { "#x#" }));
        }

        [Test]
        public void Parse_NoRows_Throws()
        {
            Assert.Throws<ArgumentException>(() => GridMap.Parse(new string[0]));
        }
    }
}
