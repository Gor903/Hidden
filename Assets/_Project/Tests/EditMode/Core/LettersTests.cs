using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class LettersTests
    {
        const float Dt = 0.05f;

        static List<(int Room, int Tick)> Raise(Letters letters, int ticks, int playerRoom = 0)
        {
            var raised = new List<(int, int)>();
            var was = new bool[PrisonMap.Rooms];
            for (int t = 1; t <= ticks; t++)
            {
                letters.Tick(Dt, playerRoom);
                for (int room = 0; room < was.Length; room++)
                {
                    if (letters.Open(room) && !was[room]) raised.Add((room, t));
                    was[room] = letters.Open(room);
                }
            }
            return raised;
        }

        [Test]
        public void TheFirst_ComesSoon_AndTheRestWithinTheirTimes()
        {
            var config = new PrisonConfig();
            var raised = Raise(new Letters(config, new Rng(5)), 4000);

            Assert.AreEqual(config.lettersAtOnce, raised.Count, "never more at once, however long he waits");
            Assert.AreEqual(config.firstLetterSeconds, raised[0].Tick * Dt, 2f * Dt);
            for (int i = 1; i < raised.Count; i++)
                Assert.That((raised[i].Tick - raised[i - 1].Tick) * Dt, Is.InRange(config.letterMinSeconds - Dt, config.letterMaxSeconds + 2f * Dt));
        }

        [Test]
        public void TheSameSeed_AsksTheSame()
        {
            CollectionAssert.AreEqual(Raise(new Letters(new PrisonConfig(), new Rng(9)), 2000), Raise(new Letters(new PrisonConfig(), new Rng(9)), 2000));
        }

        [Test]
        public void ThePlayer_AndWhoeverHeIsWith_NeverAsk()
        {
            for (ulong seed = 0; seed < 50; seed++)
                foreach ((int room, int _) in Raise(new Letters(new PrisonConfig(), new Rng(seed)), 1500, playerRoom: 4))
                    Assert.IsTrue(room != 0 && room != 4);
        }

        [Test]
        public void AfterOneIsUsedUp_ANewOneComesLater()
        {
            var config = new PrisonConfig();
            var letters = new Letters(config, new Rng(2));
            int room = Raise(letters, 4000)[0].Room;
            letters.Remove(room);
            letters.Remove(room);
            Assert.AreEqual(4, letters.Count);

            for (int t = 0; t < config.letterMaxSeconds / Dt + 2; t++) letters.Tick(Dt, 0);
            Assert.AreEqual(config.lettersAtOnce, letters.Count);
        }
    }
}
