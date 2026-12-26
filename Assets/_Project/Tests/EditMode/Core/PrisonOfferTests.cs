using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // The walk to a prisoner with something to ask, or with his thing in the pocket.
    public class PrisonOfferTests
    {
        const float Dt = 0.05f;
        const int Across = 1;
        const int Tom = 2;
        static readonly string[] Levels = { "level01" };

        static PrisonSim New(PlayerSave save) =>
            new PrisonSim(new PrisonConfig { firstLetterSeconds = 100000f }, new StealthConfig(), 3, new OfferMaker(save, Levels, 3));

        static PlayerSave Save(string text) => new PlayerSave(new MemoryWardrobeStore { Text = text }, TestEconomy.Def());

        static void GoTo(PrisonSim sim, Vec2 to)
        {
            for (int i = 0; i < 4000 && sim.State == PrisonState.Walking; i++)
            {
                Vec2 way = to - sim.PlayerPosition;
                if (way.Length < 0.08f) return;
                sim.Tick(way * (0.5f / way.Length), Dt);
            }
        }

        // The guard starts far off, so the straight way over is free at the start.
        static void Cross(PrisonSim sim)
        {
            GoTo(sim, sim.Map.Door(0));
            GoTo(sim, sim.Map.Spot(Across));
        }

        [Test]
        public void Accepting_RemovesEveryLetterOfThatKind_AndNoOther()
        {
            PlayerSave save = Save("1|money=cash:500");
            PrisonSim sim = New(save);
            sim.Letters.Ask(Across, LetterKind.Help);
            sim.Letters.Ask(5, LetterKind.Help);
            sim.Letters.Ask(6, LetterKind.Job);
            sim.Letters.Ask(Tom, LetterKind.Loan);
            Cross(sim);
            Assert.AreEqual(PrisonState.AtPrisoner, sim.State);
            save.TakeRequest(Across, sim.Letters.Offer(Across));

            sim.Accept();

            Assert.AreEqual(PrisonState.Walking, sim.State);
            Assert.IsFalse(sim.Letters.Open(Across) || sim.Letters.Open(5));
            Assert.IsTrue(sim.Letters.Open(6) && sim.Letters.Open(Tom));
            Assert.AreEqual(2, sim.Letters.Count);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Refusing_UsesTheLetterUp_AndLeavingKeepsIt(bool refused)
        {
            PrisonSim sim = New(Save("1|money=cash:500"));
            sim.Letters.Ask(Across, LetterKind.Loan);
            sim.Letters.Ask(Tom, LetterKind.Loan);
            Cross(sim);
            sim.EndJob(refused);
            Assert.AreEqual(!refused, sim.Letters.Open(Across));
            Assert.IsTrue(sim.Letters.Open(Tom));
            sim.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(PrisonState.Walking, sim.State, "he has to step away first");
        }

        [Test]
        public void WithTheThing_HisPrisonerWaits_AndMeetingHimIsBringing()
        {
            PlayerSave save = Save("1|money=cash:0|help=who:nico,what:radio,where:level01,pay:13,found:1");
            PrisonSim sim = New(save);
            Assert.AreEqual(Across, sim.ThingRoom);
            Cross(sim);
            Assert.AreEqual(PrisonState.Bringing, sim.State);
            Assert.AreEqual(Across, sim.JobRoom);
            Vec2 at = sim.PlayerPosition;
            sim.Tick(new Vec2(1f, 0f), Dt);
            Assert.AreEqual(at.X, sim.PlayerPosition.X, "nothing moves behind the screen");

            save.GiveThing();
            sim.EndJob(true);

            Assert.AreEqual(-1, sim.ThingRoom);
            Assert.AreEqual(PrisonState.Walking, sim.State);
            Assert.IsTrue(sim.Letters.Ask(Across, LetterKind.Help), "he can ask again");
        }

        [Test]
        public void BeforeItIsFound_HeWaitsInSilence()
        {
            PrisonSim sim = New(Save("1|money=cash:0|help=who:nico,what:radio,where:level01,pay:13,found:0"));
            Assert.AreEqual(-1, sim.ThingRoom);
            Assert.IsFalse(sim.Letters.Ask(Across, LetterKind.Job));
            Cross(sim);
            Assert.AreEqual(PrisonState.Walking, sim.State);
        }

        [Test]
        public void BeingSeen_CostsTheNearestLetter_NeverTheThingOrTheLoan()
        {
            PlayerSave save = Save("1|money=cash:0|help=who:nico,what:radio,where:level01,pay:13,found:1|loan=who:tom,lent:10,back:12,left:1,pays:1");
            PrisonSim sim = New(save);
            sim.Letters.Ask(5, LetterKind.Job);
            GoTo(sim, new Vec2(sim.Map.CorridorX, sim.Map.Door(0).Y));
            for (int i = 0; i < 4000 && sim.State == PrisonState.Walking; i++) sim.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(PrisonState.Seen, sim.State);
            Assert.AreEqual(5, sim.LostRoom);
            Assert.AreEqual(0, sim.Letters.Count);
            Assert.AreEqual(Across, sim.ThingRoom);
            Assert.IsTrue(save.Loan.Active && save.Help.Found);
        }

        [Test]
        public void ATick_AllocatesNothing()
        {
            PrisonSim sim = New(Save("1|money=cash:0|help=who:nico,what:radio,where:level01,pay:13,found:1"));
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < 2000; i++) sim.Tick(new Vec2(i % 20 < 10 ? 0.1f : -0.1f, 0f), Dt);
            }));
        }
    }
}
