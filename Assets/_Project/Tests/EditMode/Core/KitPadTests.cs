using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class KitPadTests
    {
        const float Radius = 100f;
        const float Full = 400f;
        const float Eps = 1e-3f;
        const int Thumb = 3;
        const int Other = 4;
        static readonly Vec2 Left = new Vec2(600f, 200f);
        static readonly Vec2 Right = new Vec2(900f, 200f);

        static KitPad Pad(string money)
        {
            var pad = new KitPad();
            pad.Bind(new Kit(new PlayerSave(new MemoryWardrobeStore { Text = "1|money=" + money }, TestEconomy.Def())));
            pad.Lay(0, Left, Radius, Full);
            pad.Lay(1, Right, Radius, Full);
            return pad;
        }

        static KitPad Both() => Pad("cash:0,bottle:2,shock:1,take:bottle.shock");

        [Test]
        public void AKindAlone_KeepsItsOwnSide()
        {
            Assert.AreEqual(0, Pad("cash:0,bottle:1,take:bottle").SlotAt(0));
            Assert.AreEqual(-1, Pad("cash:0,bottle:1,take:bottle").SlotAt(1));
            Assert.AreEqual(-1, Pad("cash:0,shock:1,take:shock").SlotAt(0));
            Assert.AreEqual(0, Pad("cash:0,shock:1,take:shock").SlotAt(1));
        }

        [Test]
        public void OnlyAShownButton_CoversATouch()
        {
            KitPad pad = Pad("cash:0,bottle:1,take:bottle");
            Assert.IsTrue(pad.Covers(Left + new Vec2(99f, 0f)));
            Assert.IsFalse(pad.Covers(Left + new Vec2(101f, 0f)));
            Assert.IsFalse(pad.Covers(Right), "nothing is shown there");
            Assert.IsFalse(new KitPad().Covers(Vec2.Zero));
        }

        [Test]
        public void HoldDragLetGo_Throws()
        {
            KitPad pad = Both();
            pad.Press(Thumb, Left + new Vec2(20f, 0f));
            Assert.AreEqual(0, pad.HeldSlot);
            Assert.IsFalse(pad.Aiming || pad.Cancelling, "a resting finger aims at nothing yet");

            pad.Drag(Thumb, Left + new Vec2(0f, 250f));
            Assert.IsTrue(pad.Aiming);
            Assert.AreEqual(0.5f, pad.Aim.Y, Eps);
            pad.Drag(Thumb, Left + new Vec2(0f, 900f));
            Assert.AreEqual(1f, pad.Aim.Length, Eps);
            Assert.IsFalse(pad.TryTakeThrow(out _, out _), "not before it lets go");

            pad.Release(Thumb);
            Assert.IsTrue(pad.TryTakeThrow(out int slot, out Vec2 aim));
            Assert.AreEqual(0, slot);
            Assert.AreEqual(1f, aim.Y, Eps);
            Assert.IsFalse(pad.TryTakeThrow(out _, out _), "once");
            Assert.AreEqual(-1, pad.HeldSlot);
        }

        [Test]
        public void ATap_OrComingBack_OrALostTouch_ThrowsNothing()
        {
            KitPad pad = Both();
            pad.Press(Thumb, Left);
            pad.Release(Thumb);
            Assert.IsFalse(pad.TryTakeThrow(out _, out _), "a tap");

            pad.Press(Thumb, Left);
            pad.Drag(Thumb, Left + new Vec2(0f, 300f));
            pad.Drag(Thumb, Left + new Vec2(0f, 30f));
            Assert.IsTrue(pad.Cancelling);
            pad.Release(Thumb);
            Assert.IsFalse(pad.TryTakeThrow(out _, out _), "back on the button");

            pad.Press(Thumb, Left);
            pad.Drag(Thumb, Left + new Vec2(0f, 300f));
            pad.Cancel(Thumb);
            Assert.IsFalse(pad.TryTakeThrow(out _, out _), "the system took the touch");

            pad.Press(Thumb, Left);
            pad.Drag(Thumb, Left + new Vec2(0f, 300f));
            pad.Release(Thumb);
            pad.Cancel();
            Assert.IsFalse(pad.TryTakeThrow(out _, out _), "the life ended on the same frame");

            pad.Press(Other, Right);
            pad.Cancel();
            Assert.IsFalse(pad.TryTakeTap(out _), "nor does a tap outlive it");
        }

        [Test]
        public void TheTappedItem_WorksAtOnce_EvenWhileAnotherFingerAims()
        {
            KitPad pad = Both();
            pad.Press(Thumb, Left);
            pad.Drag(Thumb, Left + new Vec2(0f, 300f));
            pad.Press(Other, Right);

            Assert.IsTrue(pad.TryTakeTap(out int slot));
            Assert.AreEqual(1, slot);
            Assert.IsFalse(pad.TryTakeTap(out _));
            Assert.IsTrue(pad.Aiming);
            pad.Release(Other);
            Assert.IsTrue(pad.Aiming, "the other finger's lift is not the thumb's");
        }

        [Test]
        public void ASecondFinger_NeitherMovesNorEndsTheAim()
        {
            KitPad pad = Both();
            pad.Press(Thumb, Left);
            pad.Drag(Thumb, Left + new Vec2(0f, 250f));
            pad.Press(Other, Left);
            pad.Drag(Other, Vec2.Zero);
            pad.Release(Other);
            Assert.AreEqual(0.5f, pad.Aim.Y, Eps);
        }

        [Test]
        public void TheAim_StartsSmallAtTheButtonsEdge()
        {
            KitPad pad = Both();
            pad.Press(Thumb, Left);
            pad.Drag(Thumb, Left + new Vec2(103f, 0f));
            Assert.AreEqual(0.01f, pad.Aim.X, Eps);
        }
    }
}
