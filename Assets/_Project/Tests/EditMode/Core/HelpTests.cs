using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;
using static Hidden.Tests.Core.LootYard;

namespace Hidden.Tests.Core
{
    // A request from the prisoner's words to the pay: taken on, found in a level, brought back.
    public class HelpTests
    {
        const int Nico = 1;
        const int Doc = 4;
        const string Hidden = "1|money=cash:0|help=who:nico,what:radio,where:level01,pay:13,found:0";
        const string Found = "1|money=cash:0|help=who:nico,what:radio,where:level01,pay:13,found:1";
        static readonly string[] Levels = { LevelId };

        MemoryWardrobeStore store;

        PlayerSave Load(string text)
        {
            store = new MemoryWardrobeStore { Text = text };
            return new PlayerSave(store, Economy());
        }

        static Letters Asking(PlayerSave save, int room)
        {
            var letters = new Letters(new PrisonConfig(), new Rng(1), new OfferMaker(save, Levels, 1));
            Assert.IsTrue(letters.Ask(room, LetterKind.Help));
            return letters;
        }

        static GeneratedLevel WithThing(params EnemySpec[] enemies)
        {
            GeneratedLevel level = Level(1, null, enemies);
            return new GeneratedLevel(1, level.Map, enemies, null, 1, null, Cell.Of(new Vec2(4.5f, 1.5f)));
        }

        [Test]
        public void TakingItOn_IsOneWrite_AndSurvivesARestart()
        {
            PlayerSave save = Load("1|owned=cap_red|worn=cap_red|money=cash:5|future=x");
            Offer offer = Asking(save, Doc).Offer(Doc);
            Assert.IsTrue(save.TakeRequest(Doc, offer));
            Assert.AreEqual(1, store.Saves);
            Assert.IsFalse(save.TakeRequest(Nico, offer), "one at a time");

            HelpRecord help = new PlayerSave(store, Economy()).Help;
            Assert.IsTrue(help.Active && !help.Found && help.HiddenIn(LevelId));
            Assert.AreEqual((Doc, offer.Thing, offer.Level, offer.Pay), (help.Room, help.Thing, help.Level, help.Pay));
            StringAssert.EndsWith("|future=x", store.Text);
        }

        [Test]
        public void WalkingOnTheThing_TakesIt_AndTheEscapeMarksItInTheSameWrite()
        {
            PlayerSave save = Load(Hidden);
            Run run = Start(WithThing(), save);
            Assert.AreEqual("radio", run.Loot.Thing);
            Assert.IsTrue(run.Loot.ThingWaits);

            WalkTo(run, new Vec2(4.5f, 1.5f));
            Assert.IsTrue(run.Loot.ThingTaken && !run.Loot.ThingWaits);
            Assert.AreEqual(0, store.Saves);
            Assert.IsFalse(save.Help.Found);

            WalkOut(run);
            Assert.AreEqual(1, store.Saves);
            Assert.IsTrue(new PlayerSave(store, Economy()).Help.Found);
            Assert.IsNull(Start(WithThing(), save).Loot.Thing, "it is hidden no more");
        }

        [Test]
        public void TheThing_StaysWithHimThroughALife_AndGoesWithTheRun()
        {
            PlayerSave save = Load(Hidden);
            Run run = Start(WithThing(Shooter()), save, 2);
            WalkTo(run, new Vec2(4.5f, 1.5f));
            LoseALife(run);
            Assert.IsFalse(run.Over);
            Assert.IsTrue(run.Loot.ThingTaken);
            LoseALife(run);
            Assert.IsTrue(run.Over);
            Assert.IsFalse(save.Help.Found);
            Assert.IsTrue(Start(WithThing(), save).Loot.ThingWaits, "and lies there again");
        }

        [Test]
        public void EscapingWithoutIt_LeavesTheRequestAsItWas()
        {
            PlayerSave save = Load(Hidden);
            Run run = Start(new GeneratedLevel(1, Level(1, null).Map, new EnemySpec[0], null, 1, null, Cell.Of(NookEnd)), save);
            WalkOut(run);
            Assert.IsTrue(save.HasWon(LevelId));
            Assert.IsTrue(save.Help.HiddenIn(LevelId));
        }

        [TestCase("1|money=cash:0")]
        [TestCase("1|money=cash:0|help=who:nico,what:radio,where:level02,pay:13,found:0")]
        [TestCase(Found)]
        public void ALevelHidesNothing_UnlessARequestSaysSo(string text)
        {
            Run run = Start(WithThing(), Load(text));
            Assert.IsNull(run.Loot.Thing);
            WalkTo(run, new Vec2(4.5f, 1.5f));
            Assert.IsFalse(run.Loot.ThingTaken || run.Loot.ThingWaits);
        }

        [Test]
        public void BringingIt_PaysOnce_AndEndsTheRequest_InOneWrite()
        {
            PlayerSave save = Load(Hidden);
            Assert.AreEqual(0, save.GiveThing(), "nothing to give yet");
            Assert.AreEqual(0, store.Saves);

            save = Load(Found);
            Assert.AreEqual(13, save.GiveThing());
            Assert.AreEqual(0, save.GiveThing());
            Assert.AreEqual(13, save.Money);
            Assert.AreEqual(1, store.Saves);
            StringAssert.DoesNotContain("help=", store.Text);
        }

        [Test]
        public void AFullWallet_StillEndsTheRequest()
        {
            PlayerSave save = Load(Found.Replace("cash:0", "cash:1000"));
            Assert.AreEqual(13, save.GiveThing());
            Assert.AreEqual(1000, save.Money);
            Assert.AreEqual(1, store.Saves);
            Assert.IsFalse(new PlayerSave(store, Economy()).Help.Active);
        }

        [TestCase("who:you,what:radio,where:level01,pay:13,found:1")]
        [TestCase("who:ghost,what:radio,where:level01,pay:13,found:1")]
        [TestCase("who:nico,what:piano,where:level01,pay:13,found:1")]
        [TestCase("who:nico,what:radio,where:level01,pay:-5,found:1")]
        [TestCase("who:nico,what:radio,where:level01,pay:0,found:1")]
        [TestCase("who:nico,what:radio,where:level01,pay:99999999999,found:1")]
        [TestCase("who:nico,what:radio,where:level01,pay:13,found:2")]
        [TestCase("who:nico,what:radio,where:LEVEL 1,pay:13,found:0")]
        [TestCase("who:nico,what:radio,pay:13,found:0")]
        [TestCase("who:nico,who:tom,what:radio,where:level01,pay:13,found:1")]
        [TestCase("::,,:")]
        [TestCase("noise")]
        public void ARequestItCannotRead_PaysNothing_AndIsWrittenBack(string damaged)
        {
            PlayerSave save = Load("1|money=cash:7|help=" + damaged);
            Assert.IsFalse(save.Help.Active);
            Assert.AreEqual(0, save.GiveThing());
            save.Write();
            StringAssert.Contains("|help=" + damaged, store.Text);

            Assert.IsTrue(save.TakeRequest(Nico, Asking(save, Nico).Offer(Nico)), "and does not stop a new one");
            StringAssert.DoesNotContain(damaged, store.Text);
        }

        [Test]
        public void ADamagedPay_IsNeverAboveTheHighest()
        {
            PlayerSave save = Load(Found.Replace("pay:13", "pay:900"));
            Assert.AreEqual(TestEconomy.Def().help.max, save.GiveThing());
        }

        [Test]
        public void AHugeText_IsDropped()
        {
            PlayerSave save = Load("1|money=cash:7|help=" + new string('a', 1000));
            save.Write();
            StringAssert.DoesNotContain("help=", store.Text);
        }

        [Test]
        public void AThingInALevelThisBuildDoesNotHave_LiesInTheNewestOne()
        {
            PlayerSave save = Load(Hidden.Replace("level01", "level99"));
            save.KeepHelpIn(new[] { "level01", "level02" });
            Assert.IsTrue(save.Help.HiddenIn("level02"));

            save = Load(Hidden);
            save.KeepHelpIn(new[] { "level01", "level02" });
            Assert.IsTrue(save.Help.HiddenIn("level01"));
            save.KeepHelpIn(new string[0]);
            Assert.IsTrue(save.Help.HiddenIn("level01"));
        }

        [TestCase("0")]
        [TestCase("1")]
        public void ARequestForALevelWithNeeds_MovesToTheNewestPlainOne(string found)
        {
            PlayerSave save = Load("1|money=cash:0|levels=level01,level02,level03|help=who:nico,what:radio,where:level04,pay:13,found:" + found);
            var list = new LevelList(new[] { LevelOne.Def(), LaterLevels.Two(), LaterLevels.Three(), LaterLevels.Four() }, save, 3);
            save.KeepHelpIn(list.ThingIds);
            Assert.AreEqual(("level03", 13, found == "1"), (save.Help.Level, save.Help.Pay, save.Help.Found));
            Assert.AreEqual(found == "0", list.Card(2).HidesThing);
            Assert.IsFalse(list.Card(3).HidesThing);
        }

        [Test]
        public void TheThingsPlace_IsASpot_NeverTheEnvelopes_AndTheSeedMovesIt()
        {
            Cell[] spots = EnvelopeSpots.In(GridMap.Parse(LevelOne.Def().map), 5);
            var seen = new HashSet<Cell>();
            for (ulong seed = 0; seed < 500; seed++)
            {
                Cell? envelope = EnvelopeSpots.Pick(spots, seed);
                Cell thing = EnvelopeSpots.PickThing(spots, seed, envelope).Value;
                CollectionAssert.Contains(spots, thing);
                Assert.AreNotEqual(envelope.Value, thing);
                Assert.AreEqual(thing, EnvelopeSpots.PickThing(spots, seed, envelope).Value);
                seen.Add(thing);
            }
            Assert.Greater(seen.Count, 10);
            Assert.IsNull(EnvelopeSpots.PickThing(new Cell[1], 1, new Cell(0, 0)));
            Assert.IsNull(EnvelopeSpots.PickThing(new Cell[0], 1, null));
        }

        [Test]
        public void EveryGeneratedLevel_HasAPlaceForIt()
        {
            LevelDef def = LevelOne.Def();
            var generator = new LevelGenerator(def, new StealthConfig());
            for (ulong seed = 1; seed <= 20; seed++)
                if (generator.TryGenerate(seed, out GeneratedLevel level)) Assert.IsTrue(level.Thing.HasValue && level.Thing != level.Envelope);
        }
    }
}
