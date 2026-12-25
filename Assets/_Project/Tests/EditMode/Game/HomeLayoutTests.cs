using System.Collections.Generic;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class HomeLayoutTests
    {
        const float Eps = 0.05f;

        [Test]
        public void OnTheConceptsScreen_ItIsTheConcept()
        {
            var layout = new HomeLayout(1080f, 2400f);
            Assert.AreEqual(192f, layout.Block.Y, Eps);
            Assert.AreEqual(1902f, layout.Block.Bottom, Eps);
            Assert.AreEqual(40f, layout.Button(0).X, Eps);
            Assert.AreEqual(2112f, layout.Button(0).Y, Eps);
            Assert.AreEqual(1040f, layout.Button(3).Right, Eps);
            Assert.AreEqual(900f, layout.Popup.H, Eps);
            Assert.AreEqual(70f, layout.Popup.X, Eps);
            Assert.AreEqual(640f, layout.Popup.Y, Eps);
            Assert.AreEqual(940f, layout.Popup.W, Eps);
        }

        [Test]
        public void ThePopup_KeepsItsPlaceFromTheMiddle_OnOtherScreens()
        {
            Assert.AreEqual(640f + 120f, new HomeLayout(1080f, 2640f).Popup.Y, Eps);
            Assert.AreEqual(640f * 0.8f, new HomeLayout(1080f, 1920f).Popup.Y, Eps);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void NothingOverlaps_OrLeavesTheScreen(float width, float height)
        {
            var layout = new HomeLayout(width, height);
            var boxes = new List<Box> { layout.Header, layout.Block, layout.Hint };
            for (int i = 0; i < HomeLayout.Buttons; i++) boxes.Add(layout.Button(i));
            var screen = new Box(0f, 0f, width, height);
            for (int i = 0; i < boxes.Count; i++)
            {
                Assert.IsTrue(screen.Contains(boxes[i]), "box " + i);
                for (int j = 0; j < i; j++) Assert.IsFalse(boxes[i].Overlaps(boxes[j]), i + " over " + j);
            }
            Assert.IsTrue(screen.Contains(layout.Popup));
            Assert.LessOrEqual(layout.Title.Right, layout.Balance.X + Eps);
            Assert.LessOrEqual(height - layout.ButtonsHeight, layout.Button(0).Y + Eps, "every button is below the stick's reach");
        }

        [Test]
        public void ThePiecesOfThePopupAndTheButtons_StayInside_AndApart()
        {
            var layout = new HomeLayout(1080f, 2400f);
            Stacked(new Box(0f, 0f, layout.Popup.W, layout.Popup.H), layout.PopupPicture, layout.PopupTitle, layout.PopupText, layout.PopupOk);
            Stacked(new Box(0f, 0f, layout.Button(0).W, layout.Button(0).H), layout.EscapeLabel, layout.EscapeLevel);
            Stacked(new Box(0f, 0f, layout.Button(1).W, layout.Button(1).H), layout.ButtonIcon, layout.ButtonLabel);
        }

        static void Stacked(Box whole, params Box[] parts)
        {
            for (int i = 0; i < parts.Length; i++)
            {
                Assert.IsTrue(whole.Contains(parts[i]), "part " + i);
                if (i > 0) Assert.LessOrEqual(parts[i - 1].Bottom, parts[i].Y + Eps, "part " + i);
            }
        }

        [TestCase(1080f, 2400f, 0f, 0f)]
        [TestCase(1080f, 2400f, 90f, 60f)]
        [TestCase(1080f, 1920f, 0f, 0f)]
        [TestCase(1600f, 2560f, 0f, 40f)]
        public void TheCamera_ShowsThePrison_ExactlyInItsBlock(float width, float height, float cutout, float bar)
        {
            var layout = new HomeLayout(width, height - cutout - bar);
            CameraFrame frame = layout.Camera(width, height, 0f, bar);
            Box block = layout.Block;

            Assert.AreEqual(block.X, frame.ScreenX(PrisonPlan.X(0f), width, height), Eps);
            Assert.AreEqual(block.Right, frame.ScreenX(PrisonPlan.X(1080f), width, height), Eps);
            Assert.AreEqual(height - cutout - block.Y, frame.ScreenY(PrisonPlan.Y(192f), height), Eps);
            Assert.AreEqual(height - cutout - block.Bottom, frame.ScreenY(PrisonPlan.Y(1902f), height), Eps);
        }

        [Test]
        public void TheNames_SitInTheOuterCorners_AndYouOverThePlayer()
        {
            var layout = new HomeLayout(1080f, 2400f);
            Assert.AreEqual(40f, layout.Tag(2, 133f).X, Eps);
            Assert.AreEqual(566f, layout.Tag(2, 133f).Y, Eps);
            Assert.AreEqual(1040f, layout.Tag(3, 90f).Right, Eps);
            Assert.AreEqual(540f, layout.You(PrisonPlan.MapWidth / 2f, 10f, 46f).X + 40f, Eps);
            Assert.AreEqual(PrisonPlan.PixelY(10f) - 228f, layout.You(6.5f, 10f, 46f).Y, Eps);
            Assert.AreEqual(700f, PrisonPlan.PixelX(PrisonPlan.X(700f)), Eps);
            Assert.AreEqual(700f, PrisonPlan.PixelY(PrisonPlan.Y(700f)), Eps);
        }

        // Where the furniture, the props and the letters stand, from the concept's own cell drawing.
        [Test]
        public void ThePlacesInACell_AreTheConcepts()
        {
            Assert.AreEqual(18f, PrisonPlan.FrontHeight, Eps);
            Assert.AreEqual(102f, PrisonPlan.DoorwayHeight, Eps);
            Assert.AreEqual(54f, PrisonPlan.BedX(0), Eps);
            Assert.AreEqual(928f, PrisonPlan.BedX(1), Eps);
            Assert.AreEqual(388f, PrisonPlan.PropX(0), Eps);
            Assert.AreEqual(696f, PrisonPlan.PropX(1), Eps);
            Assert.AreEqual(232f + 116f, PrisonPlan.PropY(0), Eps);
            Assert.AreEqual(808f + 96f, PrisonPlan.LetterX(1), Eps, "right of a prisoner on the right");
            Assert.AreEqual(272f - 104f, PrisonPlan.LetterX(2), Eps, "left of a prisoner on the left");
            Assert.AreEqual(232f + 334f * 2f + 264f - 44f, PrisonPlan.LetterY(4), Eps);
            Assert.AreEqual(450f, PrisonPlan.BarsX(0) - PrisonPlan.BarsWidth / 2f, Eps);
            Assert.AreEqual(232f + 160f, PrisonPlan.DoorwayY(0), Eps);
        }

        // The popup's picture is the concept's 120x114 art box at 3.5 pixels per unit, with the figures' feet 31 units below its zero line.
        [Test]
        public void ThePopupsArt_IsMeasuredFromTheMiddleOfItsPicture()
        {
            var layout = new HomeLayout(1080f, 2400f);
            Assert.AreEqual(260f + 60f * HomeLayout.PopupArtUnit, layout.PopupArt(0f, 0f).X, Eps);
            Assert.AreEqual(50f + 56f * HomeLayout.PopupArtUnit, layout.PopupArt(0f, 0f).Y, Eps);
            Assert.AreEqual(layout.PopupArt(0f, 0f).X - 20f * HomeLayout.PopupArtUnit, layout.PopupArt(-20f, 0f).X, Eps);
            Assert.AreEqual(layout.PopupArt(0f, 0f).Y - 46f * HomeLayout.PopupArtUnit, layout.PopupArt(4f, -46f).Y, Eps);
            Assert.AreEqual(355f, layout.PopupArt(0f, HomeLayout.PopupFeetY).Y, 1f, "the concept's feet are 355 below the popup's top");
            Assert.IsTrue(layout.PopupPicture.Contains(layout.PopupArt(26f, HomeLayout.PopupFeetY)));
        }

        // The picture is the concept's and the rule is the map's; both must mean the same walls.
        [Test]
        public void TheDrawnPrison_IsTheMap()
        {
            var map = new PrisonMap(new PrisonConfig());
            Assert.AreEqual(PrisonPlan.MapWidth, map.Floor.Width);
            Assert.AreEqual(PrisonPlan.MapHeight, map.Floor.Height);
            for (int room = 0; room < PrisonMap.Rooms; room++)
            {
                float left = PrisonPlan.X(PrisonPlan.CellX(room));
                float top = PrisonPlan.Y(PrisonPlan.CellY(room));
                foreach (Vec2 at in new[] { map.Prisoner(room), map.Spot(room) })
                    Assert.IsTrue(at.X > left && at.X < left + PrisonPlan.Cells(PrisonPlan.CellWidth) && at.Y < top && at.Y > top - PrisonPlan.Cells(PrisonPlan.CellHeight), "room " + room);
                Assert.AreEqual(room, map.RoomAt(new Vec2(PrisonPlan.X(PrisonPlan.FeetX(room)), PrisonPlan.Y(PrisonPlan.FeetY(room)))));
                Assert.Less(Vec2.Distance(map.Prisoner(room), new Vec2(PrisonPlan.X(PrisonPlan.FeetX(room)), PrisonPlan.Y(PrisonPlan.FeetY(room)))), 0.5f, "drawn where he is met");
                Assert.AreEqual(map.Door(room).X, PrisonPlan.X(PrisonPlan.BarsX(room)), 0.05f, "the bars stand in the doorway's column");
                float gapTop = PrisonPlan.Y(PrisonPlan.CellY(room) + 160f);
                float gapBottom = PrisonPlan.Y(PrisonPlan.CellY(room) + 262f);
                Assert.That(map.Door(room).Y, Is.InRange(gapBottom, gapTop), "feet pass through the gap");
            }
            Assert.AreEqual(map.CorridorX + new PrisonConfig().corridorHalfWidth, PrisonPlan.X(610f), 0.05f, "he is safe from the bars on");
        }
    }
}
