using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // Lending in the test economy: 10, 30 or 60, three finishes, Tom +20%, Nico +5%, Slick +40%.
    public class LoanTests
    {
        const int Nico = 1;
        const int Tom = 2;
        const int Slick = 3;
        static readonly string[] Levels = { "level01" };

        MemoryWardrobeStore store;

        PlayerSave Load(string text)
        {
            store = new MemoryWardrobeStore { Text = text };
            return new PlayerSave(store, TestEconomy.Def());
        }

        static Offer Offer(PlayerSave save, int room, bool pays)
        {
            var letters = new Letters(new PrisonConfig(), new Rng(1), new OfferMaker(save, Levels, 1));
            Assert.IsTrue(letters.Ask(room, LetterKind.Loan, pays));
            return letters.Offer(room);
        }

        static void Finish(PlayerSave save, int times)
        {
            for (int i = 0; i < times; i++)
                if (i % 2 == 0) save.Win("level01", 0, new string[0]);
                else save.FinishJob(JobCatalogue.Laundry);
        }

        [Test]
        public void Lending_TakesTheMoneyAndNotesTheLoan_InOneWrite()
        {
            PlayerSave save = Load("1|money=cash:100");
            Assert.IsTrue(save.Lend(Tom, 30, Offer(save, Tom, true)));
            Assert.AreEqual(70, save.Money);
            Assert.AreEqual(1, store.Saves);
            StringAssert.Contains("|loan=who:tom,lent:30,back:36,left:3,pays:1", store.Text);
            Assert.AreEqual((Tom, 30, 36, 3), (save.Loan.Room, save.Loan.Lent, save.Loan.Back, save.Loan.Left));
        }

        [TestCase(20)]
        [TestCase(60)]
        [TestCase(0)]
        [TestCase(-10)]
        public void AnAmountNotOffered_OrNotThere_ChangesNothing(int amount)
        {
            PlayerSave save = Load("1|money=cash:50");
            Assert.IsFalse(save.Lend(Tom, amount, Offer(save, Tom, true)));
            Assert.AreEqual(50, save.Money);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void OnlyOneLoanAtATime()
        {
            PlayerSave save = Load("1|money=cash:100");
            Offer offer = Offer(save, Tom, true);
            Assert.IsTrue(save.Lend(Tom, 10, offer));
            Assert.IsFalse(save.Lend(Tom, 10, offer), "a second tap");
            Assert.AreEqual(90, save.Money);
        }

        [Test]
        public void EveryFinishedLevelOrJob_CountsInItsOwnWrite_AndTheLastMakesItDue()
        {
            PlayerSave save = Load("1|money=cash:100");
            save.Lend(Nico, 10, Offer(save, Nico, true));
            Finish(save, 2);
            Assert.AreEqual(3, store.Saves);
            Assert.AreEqual(1, new PlayerSave(store, TestEconomy.Def()).Loan.Left);
            Assert.IsNull(save.SettleLoan(), "not yet");
            Finish(save, 3);
            Assert.IsTrue(save.Loan.Due);
            Assert.AreEqual(6, store.Saves);
        }

        [Test]
        public void AnHonestOne_PaysOnce_InOneWrite_EvenAfterARestart()
        {
            PlayerSave save = Load("1|money=cash:100");
            save.Lend(Slick, 60, Offer(save, Slick, true));
            Finish(save, 3);
            save = new PlayerSave(store, TestEconomy.Def());
            int money = save.Money;
            store.Saves = 0;

            LoanEnd end = save.SettleLoan().Value;

            Assert.IsTrue(end.Paid);
            Assert.AreEqual((Slick, 84), (end.Room, end.Amount));
            Assert.AreEqual(money + 84, save.Money);
            Assert.AreEqual(1, store.Saves);
            Assert.IsNull(save.SettleLoan());
            StringAssert.DoesNotContain("loan=", store.Text);
            StringAssert.DoesNotContain("liars=", store.Text);
        }

        [Test]
        public void ALiar_CostsOnlyWhatWasLent_AndIsRemembered_UntilHePays()
        {
            PlayerSave save = Load("1|money=cash:100|liars=ghost");
            save.Lend(Slick, 60, Offer(save, Slick, false));
            save.Win("level01", 0, new string[0]);
            save.Win("level01", 0, new string[0]);
            save.Win("level01", 0, new string[0]);
            store.Saves = 0;

            LoanEnd end = save.SettleLoan().Value;

            Assert.IsFalse(end.Paid);
            Assert.AreEqual(60, end.Amount);
            Assert.AreEqual(40, save.Money);
            Assert.AreEqual(1, store.Saves);
            StringAssert.EndsWith("|liars=ghost,slick", store.Text);

            save = new PlayerSave(store, TestEconomy.Def());
            Assert.IsTrue(save.Loan.LiedLast(Slick));
            Assert.IsFalse(save.Loan.LiedLast(Tom));
            save.Lend(Slick, 10, Offer(save, Slick, true));
            Finish(save, 3);
            save.SettleLoan();
            Assert.IsFalse(save.Loan.LiedLast(Slick));
            StringAssert.EndsWith("|liars=ghost", store.Text);
        }

        [Test]
        public void AFullWallet_StillSettles()
        {
            PlayerSave save = Load("1|money=cash:1000|loan=who:tom,lent:10,back:12,left:0,pays:1");
            Assert.IsTrue(save.SettleLoan().Value.Paid);
            Assert.AreEqual(1000, save.Money);
            Assert.AreEqual(1, store.Saves);
            Assert.IsFalse(new PlayerSave(store, TestEconomy.Def()).Loan.Active);
        }

        [TestCase("who:you,lent:10,back:12,left:0,pays:1")]
        [TestCase("who:tom,lent:-10,back:12,left:0,pays:1")]
        [TestCase("who:tom,lent:10,back:0,left:0,pays:1")]
        [TestCase("who:tom,lent:10,back:12,left:-1,pays:1")]
        [TestCase("who:tom,lent:10,back:12,left:0,pays:yes")]
        [TestCase("who:tom,lent:10,back:12,left:0")]
        [TestCase("who:tom,lent:10,lent:60,back:12,left:0,pays:1")]
        [TestCase("tom,10,12")]
        public void ALoanItCannotRead_PaysNothing_AndIsWrittenBack(string damaged)
        {
            PlayerSave save = Load("1|money=cash:77|loan=" + damaged);
            Assert.IsNull(save.SettleLoan());
            save.Write();
            StringAssert.Contains("|loan=" + damaged, store.Text);
            Assert.IsTrue(save.Lend(Tom, 10, Offer(save, Tom, true)));
            StringAssert.DoesNotContain(damaged, store.Text);
        }

        [Test]
        public void ADamagedAmount_NeverPaysMoreThanTheLargestHonestLoan()
        {
            PlayerSave save = Load("1|money=cash:0|loan=who:nico,lent:999,back:999,left:99,pays:1");
            Assert.AreEqual(3, save.Loan.Left);
            Assert.AreEqual(60, save.Loan.Lent);
            Finish(save, 3);
            Assert.AreEqual(84, save.SettleLoan().Value.Amount);
        }

        // A loan made before the economy file changed keeps its promise as far as any loan of today could reach.
        [Test]
        public void ABorrowerWhoBorrowsNoMore_StillPaysBack()
        {
            PlayerSave save = Load("1|money=cash:0|loan=who:doc,lent:10,back:12,left:0,pays:1");
            Assert.AreEqual(12, save.SettleLoan().Value.Amount);
        }

        [Test]
        public void HalvesRoundUp()
        {
            Assert.AreEqual(63, LoanDef.Back(50, 25));
            Assert.AreEqual(22, LoanDef.Back(20, 10));
            Assert.AreEqual(150, LoanDef.Back(100, 50));
        }

        [Test]
        public void TheHint_SaysWhatWasPromised_AndWhoOwes()
        {
            string Hint(string sections) => HomeHint.Of(Load("1|money=cash:0" + sections), Levels);
            const string help = "|help=who:nico,what:radio,where:level01,pay:13,found:";
            const string loan = "|loan=who:tom,lent:10,back:12,pays:0,left:";
            Assert.AreEqual(Strings.Get(Strings.Key.PrisonHint), Hint(""));
            Assert.AreEqual("Find Nico's radio on level 1, then escape with it", Hint(help + 0));
            Assert.AreEqual("Bring the radio to Nico", Hint(help + 1));
            Assert.AreEqual("Old Tom owes you 12: finish 2 more levels or jobs", Hint(loan + 2));
            Assert.AreEqual("Old Tom owes you 12: finish one more level or job", Hint(loan + 1));
            Assert.AreEqual(Strings.Get(Strings.Key.PrisonHint), Hint(loan + 0));
            Assert.AreEqual("Bring the radio to Nico\nOld Tom owes you 12: finish one more level or job", Hint(help + 1 + loan + 1));
        }

        [Test]
        public void ABrokenEconomy_NamesEveryProblem()
        {
            EconomyDef def = TestEconomy.Def();
            def.help.min = 0;
            def.help.max = -1;
            def.letters.job = 0;
            def.letters.loan = -1;
            def.loan.amounts = new[] { 20, 20, 10 };
            def.loan.finishes = 0;
            def.loan.oneBadShare = 1.5f;
            def.loan.borrowers = new[]
            {
                new BorrowerDef { id = "ghost", percent = 10 }, new BorrowerDef { id = "tom", percent = 0 }, new BorrowerDef { id = "tom", percent = 5, paysShare = -1f },
            };
            var problems = def.Validate();
            foreach (string part in new[] { "help.min", "help.max", "letters.job", "letters.help and", "loan.amounts", "loan.finishes", "oneBadShare", "'ghost'", "listed twice", "percent of 'tom'", "paysShare of 'tom'" })
                Assert.IsTrue(problems.Any(p => p.Contains(part)), part);
            def.loan.amounts = null;
            def.loan.borrowers = null;
            Assert.DoesNotThrow(() => def.Validate());
        }
    }
}
