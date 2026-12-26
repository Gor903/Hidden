using System;
using System.Linq;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class BillStackTests
    {
        const float Eps = 0.01f;
        static readonly Box Stage = new Box(-60f, -30f, 120f, 54f);

        // The box a piece covers once turned about its middle.
        static Box Covered(BillStack.Piece piece)
        {
            float turn = piece.Degrees * (float)Math.PI / 180f;
            float cos = Math.Abs((float)Math.Cos(turn));
            float sin = Math.Abs((float)Math.Sin(turn));
            float w = piece.Box.W * cos + piece.Box.H * sin;
            float h = piece.Box.W * sin + piece.Box.H * cos;
            float x = piece.Box.X + piece.Box.W / 2f;
            float y = piece.Box.Y + piece.Box.H / 2f;
            return new Box(x - w / 2f, y - h / 2f, w, h);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void EveryPiece_StaysInsideTheStage(int pack)
        {
            var pieces = BillStack.Of(pack);

            Assert.IsNotEmpty(pieces);
            for (int i = 0; i < pieces.Count; i++) Assert.IsTrue(Stage.Contains(Covered(pieces[i])), "pack " + pack + " piece " + i);
        }

        [Test]
        public void TheSmallestPack_IsTwoBillsLyingAslant()
        {
            var pieces = BillStack.Of(0);

            Assert.AreEqual(2, pieces.Count);
            Assert.IsTrue(pieces.All(p => p.Kind == BillStack.PieceKind.Bill && Math.Abs(p.Box.W - 38f) < Eps && Math.Abs(p.Box.H - 24f) < Eps));
            Assert.AreEqual(-12f, pieces[0].Degrees, Eps);
            Assert.AreEqual(8f, pieces[1].Degrees, Eps);
            Assert.AreEqual(-28f, pieces[0].Box.X, Eps);
            Assert.AreEqual(-9f, pieces[0].Box.Y, Eps);
        }

        [Test]
        public void AStack_IsSlabsInTwoShades_ABillOnTop_AndABand()
        {
            var pieces = BillStack.Of(1);

            CollectionAssert.AreEqual(new[]
            {
                BillStack.PieceKind.Dark, BillStack.PieceKind.Light, BillStack.PieceKind.Dark, BillStack.PieceKind.Bill, BillStack.PieceKind.Band,
            }, pieces.Select(p => p.Kind));
            Assert.AreEqual(12f, pieces[0].Box.Y, Eps);
            Assert.AreEqual(7f, pieces[1].Box.Y, Eps);
            Assert.AreEqual(-19f, pieces[0].Box.X, Eps);
            Assert.AreEqual(8f, pieces[0].Box.H, Eps);
            Assert.AreEqual(-20f, pieces[3].Box.Y, Eps);
            Assert.AreEqual(0f, pieces[3].Degrees, Eps);
            Assert.AreEqual(-5f, pieces[4].Box.X, Eps);
            Assert.AreEqual(-20f, pieces[4].Box.Y, Eps);
            Assert.AreEqual(10f, pieces[4].Box.W, Eps);
            Assert.AreEqual(39f, pieces[4].Box.H, Eps);
        }

        [Test]
        public void TheBiggerPacks_HoldMoreStacks()
        {
            CollectionAssert.AreEqual(new[] { 2, 5, 11, 17 }, Enumerable.Range(0, 4).Select(p => BillStack.Of(p).Count));
            Assert.AreEqual(2, BillStack.Of(2).Count(p => p.Kind == BillStack.PieceKind.Band));
            Assert.AreEqual(3, BillStack.Of(3).Count(p => p.Kind == BillStack.PieceKind.Band));
        }

        [Test]
        public void APackBeyondTheLast_DrawsTheLast()
        {
            Assert.AreEqual(BillStack.Of(3).Count, BillStack.Of(7).Count);
            Assert.AreEqual(BillStack.Of(0).Count, BillStack.Of(-1).Count);
        }
    }
}
