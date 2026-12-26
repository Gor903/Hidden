using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class PurchaseServiceTests
    {
        const string Chain = "extra_gold_chain";
        const string Cap = "cap_red";

        sealed class Log
        {
            public readonly List<string> Bought = new List<string>();
            public readonly List<string> Tokens = new List<string>();
            public readonly List<string> Restored = new List<string>();
            public readonly List<(string, BuyEnd)> Stopped = new List<(string, BuyEnd)>();
            public int Changed;

            public Log(IPurchaseService service)
            {
                service.Bought += p =>
                {
                    Bought.Add(p.ProductId);
                    Tokens.Add(p.Token);
                };
                service.Stopped += (id, end) => Stopped.Add((id, end));
                service.Restored += Restored.Add;
                service.Changed += () => Changed++;
            }
        }

        static RestoreResult Restore(IPurchaseService service)
        {
            RestoreResult? result = null;
            service.Restore(r => result = r);
            Assert.IsNotNull(result, "the callback ran");
            return result.Value;
        }

        [Test]
        public void Null_NeverSells_AndNeverRaises()
        {
            var service = new NullPurchaseService();
            var log = new Log(service);
            service.Init(Catalogue.Products);

            Assert.IsFalse(service.CanBuy(Chain));
            Assert.AreEqual("", service.Price(Chain));
            service.Buy(Chain);

            Assert.AreEqual(RestoreResult.Failed, Restore(service));
            Assert.IsEmpty(log.Bought);
            Assert.IsEmpty(log.Restored);
            Assert.IsEmpty(log.Stopped);
            Assert.IsFalse(service.IsWaiting(Chain));
            service.Finish(new Purchase(Chain, "token"));
            Assert.AreEqual(0, log.Changed);
        }

        [Test]
        public void Editor_BuysAtTheCataloguePrice()
        {
            var service = new EditorPurchaseService();
            var log = new Log(service);
            service.Init(Catalogue.Products);

            Assert.IsTrue(service.CanBuy(Chain));
            Assert.AreEqual("$1.99", service.Price(Chain));
            Assert.AreEqual("$4.99", service.Price("outfit_gold"));
            service.Buy(Chain);

            CollectionAssert.AreEqual(new[] { Chain }, log.Bought);
            Assert.IsEmpty(log.Restored);
        }

        [Test]
        public void Editor_RefusesWhatIsNotAProduct()
        {
            var service = new EditorPurchaseService();
            var log = new Log(service);
            service.Init(Catalogue.Products);

            Assert.IsFalse(service.CanBuy("cap_none"), "free");
            Assert.IsFalse(service.CanBuy("no_such_item"));
            Assert.AreEqual("", service.Price("cap_none"));
            service.Buy("no_such_item");
            service.Buy("cap_none");

            Assert.IsEmpty(log.Bought);
        }

        [Test]
        public void Editor_OnlySellsWhatInitListed()
        {
            var service = new EditorPurchaseService();
            service.Init(new[] { new ProductDef(Cap, ProductKind.OneTime, "$0.99") });

            Assert.IsTrue(service.CanBuy(Cap));
            Assert.IsFalse(service.CanBuy(Chain));
        }

        [Test]
        public void Editor_WithoutPrices_SellsNothing_UntilShowPrices()
        {
            var service = new EditorPurchaseService(pricesKnown: false);
            var log = new Log(service);
            service.Init(Catalogue.Products);

            Assert.IsFalse(service.CanBuy(Chain));
            Assert.AreEqual("", service.Price(Chain));

            service.ShowPrices();

            Assert.AreEqual(1, log.Changed);
            Assert.IsTrue(service.CanBuy(Chain));
            Assert.AreEqual("$1.99", service.Price(Chain));
        }

        [Test]
        public void Editor_Restore_RaisesRestored_OnlyForWhatWasBought()
        {
            var service = new EditorPurchaseService();
            var log = new Log(service);
            service.Init(Catalogue.Products);

            Assert.AreEqual(RestoreResult.NothingToRestore, Restore(service));
            Assert.IsEmpty(log.Restored);

            service.Buy(Chain);
            log.Bought.Clear();
            Assert.AreEqual(RestoreResult.Restored, Restore(service));

            CollectionAssert.AreEqual(new[] { Chain }, log.Restored);
            Assert.IsEmpty(log.Bought, "a restore is not a new purchase");
        }

        [Test]
        public void Editor_BuyingTwice_BuysOnce()
        {
            var service = new EditorPurchaseService();
            var log = new Log(service);
            service.Init(Catalogue.Products);
            service.Bought += service.Finish;

            service.Buy(Chain);
            service.Buy(Chain);

            Assert.AreEqual(1, log.Bought.Count);
        }

        static readonly ProductDef[] OneOfEach =
        {
            new ProductDef("kept", ProductKind.OneTime, "$0.99"), new ProductDef("used_up", ProductKind.Repeatable, "$1.49"),
        };

        [Test]
        public void Editor_SellsARepeatableProduct_AgainAndAgain()
        {
            var service = new EditorPurchaseService();
            var log = new Log(service);
            service.Init(OneOfEach);

            service.Bought += service.Finish;
            Assert.AreEqual("$1.49", service.Price("used_up"));
            for (int i = 0; i < 3; i++) service.Buy("used_up");
            for (int i = 0; i < 3; i++) service.Buy("kept");

            CollectionAssert.AreEqual(new[] { "used_up", "used_up", "used_up", "kept" }, log.Bought);
            CollectionAssert.AllItemsAreUnique(log.Tokens);
        }

        [Test]
        public void Editor_NeverRestoresARepeatableProduct()
        {
            var service = new EditorPurchaseService();
            var log = new Log(service);
            service.Init(OneOfEach);

            service.Buy("used_up");
            Assert.AreEqual(RestoreResult.NothingToRestore, Restore(service));

            service.Buy("kept");
            Assert.AreEqual(RestoreResult.Restored, Restore(service));
            CollectionAssert.AreEqual(new[] { "kept" }, log.Restored);
        }

        [Test]
        public void Null_SellsNoRepeatableProductEither()
        {
            var service = new NullPurchaseService();
            var log = new Log(service);
            service.Init(OneOfEach);

            service.Buy("used_up");

            Assert.IsFalse(service.CanBuy("used_up"));
            Assert.IsEmpty(log.Bought);
        }

        // A store on the given memory, as a restart makes it.
        static EditorPurchaseService Open(IWardrobeStore memory, StoreAnswer answer, out Log log, bool pricesKnown = true)
        {
            var service = new EditorPurchaseService(pricesKnown, memory, () => answer);
            log = new Log(service);
            service.Init(OneOfEach);
            return service;
        }

        [TestCase("kept")]
        [TestCase("used_up")]
        public void APaidPurchase_ComesBackAfterEveryStart_UntilItIsFinished(string product)
        {
            var memory = new MemoryWardrobeStore();
            Open(memory, StoreAnswer.Pays, out Log first).Buy(product);
            Assert.AreEqual("paid:" + product + ":" + first.Tokens[0], memory.Text);

            Open(memory, StoreAnswer.Pays, out Log second, pricesKnown: false);
            EditorPurchaseService service = Open(memory, StoreAnswer.Pays, out Log third);
            CollectionAssert.AreEqual(first.Tokens, second.Tokens, "also before the prices are known");
            CollectionAssert.AreEqual(first.Tokens, third.Tokens);

            service.Finish(new Purchase(product, "another"));
            Assert.IsNotEmpty(memory.Text);
            service.Finish(new Purchase(product, first.Tokens[0]));
            Open(memory, StoreAnswer.Pays, out Log last);
            Assert.IsEmpty(last.Bought);
        }

        [TestCase(StoreAnswer.Cancels, BuyEnd.Cancelled)]
        [TestCase(StoreAnswer.Fails, BuyEnd.Failed)]
        public void ACancelledOrFailedPurchase_LeavesNothing(StoreAnswer answer, BuyEnd end)
        {
            var memory = new MemoryWardrobeStore();
            EditorPurchaseService service = Open(memory, answer, out Log log);
            service.Buy("used_up");

            CollectionAssert.AreEqual(new[] { ("used_up", end) }, log.Stopped);
            Assert.IsEmpty(log.Bought);
            Assert.AreEqual(0, memory.Saves);
            Assert.IsTrue(service.CanBuy("used_up"));
        }

        [Test]
        public void ClosedBeforePaying_SaysNothing_AndBuyingAgainRepeatsThatPurchase()
        {
            var memory = new MemoryWardrobeStore();
            EditorPurchaseService service = Open(memory, StoreAnswer.ClosesBeforePaying, out Log log);
            service.Buy("used_up");
            Assert.IsEmpty(log.Bought);
            Assert.IsEmpty(log.Stopped);
            StringAssert.StartsWith("paid:used_up:", memory.Text);

            service.Buy("used_up");
            service.Buy("used_up");

            Assert.AreEqual(2, log.Tokens.Count);
            Assert.AreEqual("paid:used_up:" + log.Tokens[0], memory.Text);
            Assert.AreEqual(log.Tokens[0], log.Tokens[1]);
        }

        [Test]
        public void AOneTimePurchase_NotFinished_IsRaisedAgainByBuying_ButOnceFinishedIsNot()
        {
            var memory = new MemoryWardrobeStore();
            EditorPurchaseService service = Open(memory, StoreAnswer.Pays, out Log log);
            service.Buy("kept");
            service.Buy("kept");
            Assert.AreEqual(2, log.Tokens.Count, "the first write may have failed");
            Assert.AreEqual(log.Tokens[0], log.Tokens[1]);

            service.Finish(new Purchase("kept", log.Tokens[0]));
            service.Buy("kept");

            Assert.AreEqual(2, log.Tokens.Count);
        }

        [Test]
        public void ClosedBeforeFinishing_ForgetsTheFinish()
        {
            var memory = new MemoryWardrobeStore();
            EditorPurchaseService service = Open(memory, StoreAnswer.ClosesBeforeFinishing, out Log log);
            service.Bought += service.Finish;
            service.Buy("used_up");
            Assert.AreEqual("paid:used_up:" + log.Tokens[0], memory.Text);
        }

        [Test]
        public void AWaitingPurchase_IsNotSoldAgain_AndPaysOnceApproved()
        {
            var memory = new MemoryWardrobeStore();
            EditorPurchaseService service = Open(memory, StoreAnswer.Waits, out Log log);
            service.Buy("used_up");
            service.Buy("used_up");

            CollectionAssert.AreEqual(new[] { ("used_up", BuyEnd.Waiting) }, log.Stopped);
            Assert.AreEqual(1, log.Changed);
            Assert.IsTrue(service.IsWaiting("used_up"));
            Assert.IsFalse(service.CanBuy("used_up") || service.IsWaiting("kept"));

            service = Open(memory, StoreAnswer.Pays, out log);
            Assert.IsEmpty(log.Bought);
            Assert.IsTrue(service.IsWaiting("used_up"));
            service.Approve();
            Assert.AreEqual("paid:used_up:" + log.Tokens[0], memory.Text);
            Assert.IsFalse(service.IsWaiting("used_up"));
            service.Finish(new Purchase("used_up", log.Tokens[0]));
            service.Approve();
            Assert.AreEqual(1, log.Bought.Count);
        }

        [Test]
        public void AnApprovalWhileTheGameIsClosed_IsDeliveredAtTheNextStart()
        {
            var memory = new MemoryWardrobeStore();
            Open(memory, StoreAnswer.Waits, out _).Buy("used_up");
            new EditorPurchaseService(true, memory).Approve();
            Open(memory, StoreAnswer.Pays, out Log log);
            CollectionAssert.AreEqual(new[] { "used_up" }, log.Bought);
        }

        [Test]
        public void ADeclinedPurchase_IsGone()
        {
            var memory = new MemoryWardrobeStore();
            EditorPurchaseService service = Open(memory, StoreAnswer.Waits, out Log log);
            service.Buy("used_up");
            service.Decline();

            CollectionAssert.AreEqual(new[] { ("used_up", BuyEnd.Waiting), ("used_up", BuyEnd.Failed) }, log.Stopped);
            Assert.AreEqual(2, log.Changed);
            Assert.IsTrue(service.CanBuy("used_up"));
            Assert.IsEmpty(memory.Text);
        }

        [Test]
        public void SeveralUnfinished_AllComeBack_ThoughEachIsFinishedAsItComes()
        {
            var memory = new MemoryWardrobeStore { Text = "paid:kept:a;wait:used_up:b;paid:used_up:c;paid:not_listed:d" };
            var service = new EditorPurchaseService(true, memory);
            var log = new Log(service);
            service.Bought += service.Finish;
            service.Init(OneOfEach);

            CollectionAssert.AreEqual(new[] { "a", "c" }, log.Tokens);
            Assert.AreEqual("wait:used_up:b;paid:not_listed:d", memory.Text);
        }

        [TestCase("")]
        [TestCase("garbage")]
        [TestCase(";;::;")]
        [TestCase("paid:used_up")]
        [TestCase("paid:used_up:")]
        [TestCase("paid::token")]
        [TestCase("paid:USED UP:token")]
        [TestCase("lent:used_up:token")]
        [TestCase("paid:used_up:token:more")]
        public void DamagedMemory_IsSkipped_AndCostsTheOthersNothing(string damaged)
        {
            Open(new MemoryWardrobeStore { Text = damaged }, StoreAnswer.Pays, out Log log);
            Assert.IsEmpty(log.Bought);

            Open(new MemoryWardrobeStore { Text = damaged + ";paid:kept:good;" + damaged }, StoreAnswer.Pays, out log);
            CollectionAssert.AreEqual(new[] { "good" }, log.Tokens);
        }

        [TestCase("", "token")]
        [TestCase(null, "token")]
        [TestCase("used_up", "")]
        [TestCase("used_up", null)]
        public void APurchase_NeedsAProductAndAToken(string product, string token)
        {
            Assert.Throws<System.ArgumentException>(() => new Purchase(product, token));
        }
    }
}
