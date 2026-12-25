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
            public readonly List<string> Restored = new List<string>();
            public int Changed;

            public Log(IPurchaseService service)
            {
                service.Bought += Bought.Add;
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

            Assert.AreEqual("$1.49", service.Price("used_up"));
            for (int i = 0; i < 3; i++) service.Buy("used_up");
            for (int i = 0; i < 3; i++) service.Buy("kept");

            CollectionAssert.AreEqual(new[] { "used_up", "used_up", "used_up", "kept" }, log.Bought);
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
    }
}
