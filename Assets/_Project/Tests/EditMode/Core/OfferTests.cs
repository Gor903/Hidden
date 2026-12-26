using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // What the bubbles are about; who asks and when stays with LettersTests.
    public class OfferTests
    {
        const float Dt = 0.05f;
        const int Tom = 2;
        const int Slick = 3;
        const int Doc = 4;
        static readonly string[] Levels = { "level01", "level02" };
        static readonly int[] Borrowers = { 1, Tom, Slick };

        static PlayerSave Save(string text = "1|money=cash:500") => new PlayerSave(new MemoryWardrobeStore { Text = text }, TestEconomy.Def());

        static Letters New(PlayerSave save, ulong seed) => new Letters(new PrisonConfig(), new Rng(seed), new OfferMaker(save, Levels, seed));

        static void Fill(Letters letters, int ticks = 1200)
        {
            for (int i = 0; i < ticks; i++) letters.Tick(Dt, 0);
        }

        // Every offer raised over many seeds; each seed fills all the places once.
        static List<(int Room, Offer Offer)> Many(string text, int seeds = 200)
        {
            var all = new List<(int, Offer)>();
            for (ulong seed = 0; seed < (ulong)seeds; seed++)
            {
                Letters letters = New(Save(text), seed);
                Fill(letters);
                for (int room = 1; room < PrisonMap.Rooms; room++)
                    if (letters.Open(room)) all.Add((room, letters.Offer(room)));
            }
            return all;
        }

        [Test]
        public void EveryKindComes_AndOnlyTheThreeBorrow()
        {
            var all = Many("1|money=cash:500");
            foreach (LetterKind kind in new[] { LetterKind.Job, LetterKind.Help, LetterKind.Loan }) Assert.IsTrue(all.Any(o => o.Offer.Kind == kind), kind.ToString());
            CollectionAssert.AreEquivalent(Borrowers, all.Where(o => o.Offer.Kind == LetterKind.Loan).Select(o => o.Room).Distinct());
            CollectionAssert.AreEquivalent(Enumerable.Range(1, PrisonMap.Rooms - 1), all.Where(o => o.Offer.Kind == LetterKind.Help).Select(o => o.Room).Distinct());
        }

        [Test]
        public void AHelpOffer_NamesAThingALevelAndAPay()
        {
            HelpDef pay = TestEconomy.Def().help;
            Offer[] all = Many("1|money=cash:500").Where(o => o.Offer.Kind == LetterKind.Help).Select(o => o.Offer).ToArray();
            CollectionAssert.AreEquivalent(ThingCatalogue.All.Select(t => t.Id), all.Select(o => o.Thing).Distinct());
            CollectionAssert.AreEquivalent(Levels, all.Select(o => o.Level).Distinct());
            CollectionAssert.AreEquivalent(Enumerable.Range(pay.min, pay.max - pay.min + 1), all.Select(o => o.Pay).Distinct());
        }

        [Test]
        public void WhatIsAsked_NeverChangesWhoAsksAndWhen()
        {
            for (ulong seed = 0; seed < 30; seed++)
            {
                var plain = new Letters(new PrisonConfig(), new Rng(seed));
                Letters offered = New(Save(), seed);
                for (int tick = 0; tick < 2000; tick++)
                {
                    plain.Tick(Dt, 0);
                    offered.Tick(Dt, 0);
                    for (int room = 1; room < PrisonMap.Rooms; room++) Assert.AreEqual(plain.Open(room), offered.Open(room));
                }
            }
        }

        [Test]
        public void WithoutAMaker_EveryLetterIsASmallJob()
        {
            var letters = new Letters(new PrisonConfig(), new Rng(4));
            Fill(letters);
            for (int room = 1; room < PrisonMap.Rooms; room++) Assert.AreEqual(LetterKind.Job, letters.Offer(room).Kind);
            Assert.IsFalse(letters.Ask(1, LetterKind.Help));
        }

        [Test]
        public void AnOpenOffer_StaysAsItIs()
        {
            Letters letters = New(Save(), 11);
            Assert.IsTrue(letters.Ask(Slick, LetterKind.Loan, false));
            string[] before = letters.Offer(Slick).Clues.Select(c => c.Text).ToArray();
            Fill(letters);
            CollectionAssert.AreEqual(before, letters.Offer(Slick).Clues.Select(c => c.Text));
        }

        [TestCase("1|money=cash:9")]
        [TestCase("1|money=cash:500|loan=who:tom,lent:10,back:12,left:3,pays:1")]
        public void WithTooLittleMoney_OrALoanOut_NobodyBorrows(string text)
        {
            Assert.IsFalse(Many(text, 60).Any(o => o.Offer.Kind == LetterKind.Loan));
            Assert.IsFalse(New(Save(text), 1).Ask(Tom, LetterKind.Loan));
        }

        [Test]
        public void WhileHeHelps_NobodyElseAsksForHelp_AndThatPrisonerIsSilent()
        {
            var all = Many("1|money=cash:500|help=who:doc,what:book,where:level01,pay:13,found:0");
            Assert.IsFalse(all.Any(o => o.Offer.Kind == LetterKind.Help));
            Assert.IsFalse(all.Any(o => o.Room == Doc));
            Assert.AreEqual(200 * (new PrisonConfig().lettersAtOnce - 1), all.Count, "his thing takes one of the places");
        }

        [Test]
        public void WithNoLevel_NobodyAsksForHelp()
        {
            var letters = new Letters(new PrisonConfig(), new Rng(1), new OfferMaker(Save(), new string[0], 1));
            Assert.IsFalse(letters.Ask(1, LetterKind.Help));
            Assert.IsTrue(letters.Ask(1, LetterKind.Loan));
        }

        [Test]
        public void TheClues_AlwaysPointToTheOutcome()
        {
            var bad = new HashSet<(bool, int)>();
            var badPlaces = new HashSet<int>();
            for (ulong seed = 0; seed < 400; seed++)
                foreach (bool pays in new[] { true, false })
                {
                    Letters letters = New(Save(), seed);
                    Assert.IsTrue(letters.Ask(Slick, LetterKind.Loan, pays));
                    IReadOnlyList<Clue> clues = letters.Offer(Slick).Clues;
                    Assert.AreEqual(3, clues.Count);
                    bad.Add((pays, clues.Count(c => c.Bad)));
                    for (int i = 0; i < 3; i++)
                        if (pays && clues[i].Bad) badPlaces.Add(i);
                    Assert.AreEqual(0, clues[0].Speaker, "the first is what he sees");
                    Assert.IsTrue(clues[1].Speaker > 0 && clues[2].Speaker > 0 && clues[1].Speaker != clues[2].Speaker);
                    Assert.IsFalse(clues.Any(c => c.Speaker == Slick), "nobody speaks for himself");
                    CollectionAssert.AllItemsAreUnique(clues.Select(c => c.Key));
                    Assert.IsFalse(clues.Any(c => c.Key == Strings.Key.ClueLiedToYou), "he never lied");
                }
            CollectionAssert.AreEquivalent(new[] { (true, 0), (true, 1), (false, 2), (false, 3) }, bad);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, badPlaces);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AfterALie_AnotherPrisonerTellsOfIt(bool pays)
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                Letters letters = New(Save("1|money=cash:500|liars=slick"), seed);
                letters.Ask(Slick, LetterKind.Loan, pays);
                Clue[] clues = letters.Offer(Slick).Clues.ToArray();
                Clue told = clues.Single(c => c.Key == Strings.Key.ClueLiedToYou);
                Assert.IsTrue(told.Bad && told.Speaker > 0);
                Assert.IsTrue(pays ? clues.Count(c => c.Bad) == 1 : clues.Count(c => c.Bad) >= 2);
                letters.Ask(Tom, LetterKind.Loan, pays);
                Assert.IsFalse(letters.Offer(Tom).Clues.Any(c => c.Key == Strings.Key.ClueLiedToYou));
            }
        }

        [Test]
        public void HowOftenHePays_ComesFromTheEconomy()
        {
            EconomyDef economy = TestEconomy.Def();
            economy.letters = new LettersDef { job = 1, help = 0, loan = 1000000 };
            economy.loan.Of("tom").paysShare = 1f;
            economy.loan.Of("slick").paysShare = 0f;
            var save = new PlayerSave(new MemoryWardrobeStore { Text = "1|money=cash:500" }, economy);
            for (ulong seed = 0; seed < 100; seed++)
            {
                Letters letters = New(save, seed);
                Fill(letters);
                if (letters.Open(Tom)) Assert.LessOrEqual(letters.Offer(Tom).Clues.Count(c => c.Bad), 1);
                if (letters.Open(Slick)) Assert.GreaterOrEqual(letters.Offer(Slick).Clues.Count(c => c.Bad), 2);
            }
        }

        [Test]
        public void ASmallJob_IsAnyReadyOne_FixedWhileItsBubbleIsOpen()
        {
            string[] ready = { "laundry", "cooking", "mail_room" };
            var seen = new Dictionary<string, int>();
            for (ulong seed = 0; seed < 300; seed++)
            {
                var letters = new Letters(new PrisonConfig(), new Rng(seed), new OfferMaker(Save("1|money="), new string[0], seed, ready));
                Fill(letters);
                for (int room = 1; room < PrisonMap.Rooms; room++)
                {
                    if (!letters.Open(room)) continue;
                    string job = letters.Offer(room).Job;
                    seen[job] = seen.TryGetValue(job, out int times) ? times + 1 : 1;
                    Fill(letters, 100);
                    Assert.AreEqual(job, letters.Offer(room).Job);
                }
            }
            CollectionAssert.AreEquivalent(ready, seen.Keys);
            foreach (int times in seen.Values) Assert.That(times, Is.InRange(400, 600), "1500 letters among three jobs");
        }

        [Test]
        public void ALetterAskedFor_CanNameItsJob()
        {
            Letters letters = New(Save(), 2);
            Assert.IsTrue(letters.Ask(Doc, LetterKind.Job, job: "garden"));
            Assert.AreEqual("garden", letters.Offer(Doc).Job);
            Assert.IsTrue(letters.Ask(Doc, LetterKind.Job));
            CollectionAssert.Contains(JobCatalogue.Ready, letters.Offer(Doc).Job);
        }

        [Test]
        public void ANewLetter_AllocatesNothing()
        {
            Letters letters = New(Save(), 3);
            Fill(letters);
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < 4000; i++)
                {
                    letters.Tick(Dt, 0);
                    letters.Remove(1 + i % 9);
                }
            }));
        }
    }
}
