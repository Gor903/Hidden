using System;
using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class GridPathTests
    {
        static GridMap Maze() => GridMap.Parse(new[]
        {
            "#######",
            "#.....#",
            "#.###.#",
            "#.#...#",
            "#.#.###",
            "#...#.#",
            "#######",
        });

        [Test]
        public void Find_SameCell_IsOneStep()
        {
            var path = new List<Cell>();
            Assert.IsTrue(GridPath.Find(Maze(), new Cell(1, 1), new Cell(1, 1), path));
            CollectionAssert.AreEqual(new[] { new Cell(1, 1) }, path);
        }

        [Test]
        public void Find_ReturnsTheShortestPath()
        {
            var path = new List<Cell>();
            Assert.IsTrue(GridPath.Find(Maze(), new Cell(1, 5), new Cell(5, 3), path));
            // Along the top row then down the right: 4 + 2 steps, so 7 cells.
            Assert.AreEqual(7, path.Count);
            Assert.AreEqual(new Cell(1, 5), path[0]);
            Assert.AreEqual(new Cell(5, 3), path[path.Count - 1]);
        }

        [Test]
        public void Find_PrefersTheShortcutWhenThereIsOne()
        {
            var open = GridMap.Parse(new[]
            {
                "#####",
                "#...#",
                "#...#",
                "#...#",
                "#####",
            });
            var path = new List<Cell>();
            Assert.IsTrue(GridPath.Find(open, new Cell(1, 1), new Cell(3, 3), path));
            Assert.AreEqual(5, path.Count);
        }

        [Test]
        public void Find_StepsAreFourNeighbourAndUnblocked()
        {
            var map = Maze();
            var path = new List<Cell>();
            Assert.IsTrue(GridPath.Find(map, new Cell(1, 1), new Cell(3, 3), path));
            for (int i = 0; i < path.Count; i++)
            {
                Assert.IsFalse(map.IsBlocked(path[i]));
                if (i == 0) continue;
                int manhattan = Math.Abs(path[i].X - path[i - 1].X) + Math.Abs(path[i].Y - path[i - 1].Y);
                Assert.AreEqual(1, manhattan);
            }
        }

        [Test]
        public void Find_Unreachable_ReturnsFalseAndEmptiesTheResult()
        {
            var path = new List<Cell> { new Cell(9, 9) };
            // The pocket at (5,1) is walled off from (1,1).
            var closed = GridMap.Parse(new[]
            {
                "#######",
                "#..#..#",
                "#..#..#",
                "#######",
            });
            Assert.IsFalse(GridPath.Find(closed, new Cell(1, 1), new Cell(5, 1), path));
            Assert.AreEqual(0, path.Count);
        }

        [Test]
        public void Find_BlockedTarget_ReturnsFalse()
        {
            var path = new List<Cell>();
            Assert.IsFalse(GridPath.Find(Maze(), new Cell(1, 1), new Cell(2, 2), path));
        }

        [Test]
        public void Find_OutsideTheMap_ReturnsFalse()
        {
            var path = new List<Cell>();
            Assert.IsFalse(GridPath.Find(Maze(), new Cell(1, 1), new Cell(-3, 4), path));
        }

        [Test]
        public void Find_ReplacesAPreviousResult()
        {
            var path = new List<Cell> { new Cell(7, 7), new Cell(8, 8) };
            Assert.IsTrue(GridPath.Find(Maze(), new Cell(1, 1), new Cell(1, 2), path));
            Assert.AreEqual(2, path.Count);
        }

        [Test]
        public void Find_WithScratch_MatchesAndDoesNotAllocate()
        {
            GridMap map = Maze();
            var scratch = new GridPath.Scratch(map);
            var path = new List<Cell>(map.Width * map.Height);
            var from = new Cell(1, 5);
            var to = new Cell(5, 3);
            var expected = new List<Cell>();
            GridPath.Find(map, from, to, expected);
            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < 100; i++)
                {
                    GridPath.Find(map, to, from, path, scratch);
                    GridPath.Find(map, from, to, path, scratch);
                }
            });
            CollectionAssert.AreEqual(expected, path);
            Assert.AreEqual(0L, bytes);
        }
    }
}
