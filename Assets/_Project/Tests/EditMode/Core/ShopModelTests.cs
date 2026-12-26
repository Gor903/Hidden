using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class ShopModelTests
    {
        MemoryWardrobeStore store;
        EditorPurchaseService editor;
        ShopModel shop;
        List<string> said;

        [SetUp]
        public void SetUp()
        {
            store = new MemoryWardrobeStore();
            editor = new EditorPurchaseService();
            shop = Make(editor);
        }

        ShopModel Make(IPurchaseService service)
        {
            var model = new ShopModel(new PlayerSave(store, TestEconomy.Def()), service);
            said = new List<string>();
            model.Said += said.Add;
            return model;
        }

        // A store text that owns and wears the given items.
        static string Saved(string owned, string worn) => "1|owned=" + owned + "|worn=" + worn;

        static List<string> Ids(Look look) => look.Extras.Select(e => e.Id).ToList();

        [Test]
        public void New_StartsOnTheSkinTab_ShowingTheWornLook()
        {
            Assert.AreEqual(ItemSlot.Skin, shop.Tab.Slot);
            Assert.AreEqual("skin_tone_1", shop.Selected.Id);
            Assert.AreEqual(Look.Default, shop.Shown);
            Assert.AreEqual(Look.Default, shop.Worn);
        }

        [Test]
        public void Button_NotOwned_WithAPrice_IsBuy()
        {
            shop.Tap("outfit_ninja");

            Assert.AreEqual(ShopButton.Buy, shop.Button);
            Assert.AreEqual("$3.99", shop.Price("outfit_ninja"));
            Assert.AreEqual(Strings.Key.OneTimePurchase, shop.Note);
        }

        [Test]
        public void Button_NotOwned_WithoutAPrice_IsHidden_WithANote()
        {
            shop = Make(new NullPurchaseService());

            shop.Tap("outfit_ninja");

            Assert.AreEqual(ShopButton.Hidden, shop.Button);
            Assert.AreEqual(Strings.Key.NotAvailableYet, shop.Note);
        }

        [TestCase(true, "", ShopButton.Hidden)]
        [TestCase(false, "$0.99", ShopButton.Hidden)]
        [TestCase(true, "$0.99", ShopButton.Buy)]
        public void Button_Buy_NeedsBothTheStoresYesAndAPrice(bool canBuy, string price, ShopButton expected)
        {
            shop = Make(new FakeService { Sells = canBuy, ShownPrice = price });

            shop.Tap("cap_red");

            Assert.AreEqual(expected, shop.Button);
        }

        [Test]
        public void Button_Owned_NotWorn_IsUse()
        {
            store.Text = Saved("outfit_guard", "");
            shop = Make(editor);

            shop.Tap("outfit_guard");

            Assert.AreEqual(ShopButton.Use, shop.Button);
            Assert.AreEqual(Strings.Key.YouOwnThis, shop.Note);
        }

        [Test]
        public void Button_FreeDefault_NotWorn_IsUse()
        {
            store.Text = Saved("cap_red", "cap_red");
            shop = Make(editor);

            shop.Tap("cap_none");

            Assert.AreEqual(ShopButton.Use, shop.Button);
        }

        [TestCase("outfit_stripes")]
        [TestCase("cap_gold")]
        [TestCase("extra_sunglasses")]
        public void Button_WornPaidItem_IsTakeOff(string id)
        {
            store.Text = Saved(id, id);
            shop = Make(editor);

            shop.Tap(id);

            Assert.AreEqual(ShopButton.TakeOff, shop.Button);
        }

        [Test]
        public void Button_WornSkin_AndWornFreeDefault_AreInUse()
        {
            store.Text = Saved("skin_tone_3", "skin_tone_3");
            shop = Make(editor);

            shop.Tap("skin_tone_3");
            Assert.AreEqual(ShopButton.InUse, shop.Button);

            shop.Tap("outfit_classic");
            Assert.AreEqual(ShopButton.InUse, shop.Button);
            shop.Press();
            Assert.AreEqual(0, store.Saves, "nothing to do");
        }

        [Test]
        public void Button_IsHidden_WhenNothingIsSelected()
        {
            shop.SelectTab(ItemSlot.Extra);

            Assert.IsNull(shop.Selected);
            Assert.AreEqual(ShopButton.Hidden, shop.Button);
            shop.Press();
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void Tap_TriesOn_WithoutSaving()
        {
            int changes = 0;
            shop.Changed += () => changes++;

            shop.SelectTab(ItemSlot.Cap);
            shop.Tap("cap_gold");

            Assert.AreEqual("cap_gold", shop.Shown.Cap.Id);
            Assert.AreEqual("cap_gold", shop.Selected.Id);
            Assert.AreEqual(Look.Default, shop.Worn);
            Assert.AreEqual(0, store.Saves);
            Assert.IsNull(store.Text);
            Assert.Greater(changes, 0);
        }

        [Test]
        public void Tap_UnknownId_ChangesNothing()
        {
            shop.Tap("no_such_item");
            shop.Tap(null);

            Assert.AreEqual(Look.Default, shop.Shown);
            Assert.AreEqual("skin_tone_1", shop.Selected.Id);
        }

        [Test]
        public void SelectTab_SelectsTheShownItemOfThatSlot()
        {
            shop.SelectTab(ItemSlot.Outfit);
            shop.Tap("outfit_guard");
            shop.SelectTab(ItemSlot.Cap);
            Assert.AreEqual("cap_none", shop.Selected.Id);

            shop.SelectTab(ItemSlot.Outfit);
            Assert.AreEqual("outfit_guard", shop.Selected.Id);
        }

        [Test]
        public void SelectTab_Extras_SelectsTheFirstShownExtra_OrNothing()
        {
            shop.SelectTab(ItemSlot.Extra);
            Assert.IsNull(shop.Selected);

            shop.Tap("extra_sunglasses");
            shop.Tap("extra_gold_chain");
            shop.SelectTab(ItemSlot.Cap);
            shop.SelectTab(ItemSlot.Extra);

            Assert.AreEqual("extra_gold_chain", shop.Selected.Id, "catalogue order");
        }

        [Test]
        public void Tap_SelectedTriedOnExtra_RemovesItFromThePreview()
        {
            shop.SelectTab(ItemSlot.Extra);
            shop.Tap("extra_gold_chain");
            Assert.IsTrue(shop.Shown.Wears("extra_gold_chain"));

            shop.Tap("extra_gold_chain");

            Assert.IsFalse(shop.Shown.Wears("extra_gold_chain"));
            Assert.IsNull(shop.Selected);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void Tap_ATriedOnExtraThatIsNotSelected_OnlySelectsIt()
        {
            shop.SelectTab(ItemSlot.Extra);
            shop.Tap("extra_gold_chain");
            shop.Tap("extra_sunglasses");

            shop.Tap("extra_gold_chain");

            Assert.AreEqual("extra_gold_chain", shop.Selected.Id);
            CollectionAssert.AreEqual(new[] { "extra_gold_chain", "extra_sunglasses" }, Ids(shop.Shown));
        }

        [Test]
        public void Tap_AWornExtra_StaysOnWhenSelected()
        {
            store.Text = Saved("extra_gold_chain", "extra_gold_chain");
            shop = Make(editor);

            shop.SelectTab(ItemSlot.Extra);
            shop.Tap("extra_gold_chain");

            Assert.IsTrue(shop.Shown.Wears("extra_gold_chain"));
            Assert.AreEqual(ShopButton.TakeOff, shop.Button);
        }

        [Test]
        public void TryOns_StayAcrossTabs()
        {
            shop.SelectTab(ItemSlot.Outfit);
            shop.Tap("outfit_ninja");
            shop.SelectTab(ItemSlot.Cap);
            shop.Tap("cap_red");
            shop.SelectTab(ItemSlot.Skin);

            Assert.AreEqual("outfit_ninja", shop.Shown.Outfit.Id);
            Assert.AreEqual("cap_red", shop.Shown.Cap.Id);
        }

        [Test]
        public void Close_DropsTryOns()
        {
            shop.Open();
            shop.SelectTab(ItemSlot.Cap);
            shop.Tap("cap_red");

            shop.Close();

            Assert.AreEqual(Look.Default, shop.Shown);
            Assert.AreEqual(Look.Default, shop.Worn);
        }

        [Test]
        public void Open_StartsOnTheSkinTab_WithTheWornLook()
        {
            store.Text = Saved("cap_red", "cap_red");
            shop = Make(editor);
            shop.SelectTab(ItemSlot.Extra);
            shop.Tap("extra_sunglasses");

            shop.Open();

            Assert.AreEqual(ItemSlot.Skin, shop.Tab.Slot);
            Assert.AreEqual("cap_red", shop.Shown.Cap.Id);
            Assert.IsFalse(shop.Shown.Wears("extra_sunglasses"));
        }

        [Test]
        public void Press_Buy_AsksTheStore_AndTheAnswerGrantsAndWears()
        {
            shop.SelectTab(ItemSlot.Cap);
            shop.Tap("cap_red");
            int worn = 0;
            shop.WornChanged += () => worn++;

            shop.Press();

            Assert.AreEqual("cap_red", shop.Worn.Cap.Id);
            Assert.IsTrue(shop.Owns("cap_red"));
            Assert.AreEqual(1, worn);
            Assert.AreEqual(ShopButton.TakeOff, shop.Button);
        }

        [Test]
        public void Bought_GrantsWearsSavesAndSaysYours()
        {
            shop.SelectTab(ItemSlot.Extra);
            shop.Tap("extra_gold_chain");

            editor.Buy("extra_gold_chain");

            Assert.IsTrue(shop.Owns("extra_gold_chain"));
            Assert.IsTrue(shop.Worn.Wears("extra_gold_chain"));
            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual("1|owned=extra_gold_chain|worn=extra_gold_chain|money=cash:0,bottle:1,take:bottle", store.Text);
            CollectionAssert.AreEqual(new[] { "Gold chain is yours!" }, said);
            Assert.AreEqual("Gold chain is yours!", shop.Message);
        }

        [Test]
        public void Bought_APluralItem_SaysAre()
        {
            editor.Buy("extra_prayer_beads");

            CollectionAssert.AreEqual(new[] { "Prayer beads are yours!" }, said);
        }

        [Test]
        public void Bought_ASkin_IsWornAtOnce()
        {
            editor.Buy("skin_tone_4");

            Assert.AreEqual("skin_tone_4", shop.Worn.Skin.Id);
            Assert.AreEqual("skin_tone_4", shop.Shown.Skin.Id);
        }

        [Test]
        public void Bought_Late_SelectsTheItem_SoTheButtonFitsThePreview()
        {
            var service = new FakeService { ShownPrice = "$0.99" };
            shop = Make(service);
            shop.Tap("cap_red");
            shop.Tap("cap_gold");

            service.RaiseBought("cap_red");

            Assert.AreEqual("cap_red", shop.Shown.Cap.Id);
            Assert.AreEqual("cap_red", shop.Selected.Id);
            Assert.AreEqual(ShopButton.TakeOff, shop.Button);
        }

        [Test]
        public void Bought_Late_OnAnotherTab_LeavesTheSelectionAlone()
        {
            var service = new FakeService();
            shop = Make(service);
            shop.Tap("cap_red");
            shop.Tap("outfit_ninja");

            service.RaiseBought("cap_red");

            Assert.AreEqual("outfit_ninja", shop.Selected.Id);
            Assert.AreEqual(ItemSlot.Outfit, shop.Tab.Slot);
        }

        [Test]
        public void Bought_AnUnknownProduct_ChangesNothing()
        {
            var service = new FakeService();
            shop = Make(service);

            service.RaiseBought("not_in_the_catalogue");
            service.RaiseBought("cap_none");

            Assert.AreEqual(Look.Default, shop.Worn);
            Assert.AreEqual(0, store.Saves);
            Assert.IsEmpty(said);
        }

        [Test]
        public void BuyingOne_DoesNotWearOtherTryOns()
        {
            shop.SelectTab(ItemSlot.Outfit);
            shop.Tap("outfit_ninja");
            shop.SelectTab(ItemSlot.Cap);
            shop.Tap("cap_red");

            shop.Press();

            Assert.AreEqual("cap_red", shop.Worn.Cap.Id);
            Assert.AreEqual("outfit_classic", shop.Worn.Outfit.Id);
            Assert.AreEqual("outfit_ninja", shop.Shown.Outfit.Id, "still only a try-on");
            Assert.IsFalse(shop.Owns("outfit_ninja"));
        }

        [Test]
        public void Restored_GrantsButDoesNotWear()
        {
            var service = new FakeService();
            shop = Make(service);

            service.RaiseRestored("cap_gold");

            Assert.IsTrue(shop.Owns("cap_gold"));
            Assert.AreEqual(Look.Default, shop.Worn);
            Assert.AreEqual(1, store.Saves);
            StringAssert.Contains("cap_gold", store.Text);
        }

        [Test]
        public void Restore_SaysHowItWent()
        {
            shop.Restore();
            CollectionAssert.AreEqual(new[] { "Nothing to restore" }, said);

            editor.Buy("cap_red");
            said.Clear();
            shop.Restore();
            CollectionAssert.AreEqual(new[] { "Purchases restored" }, said);

            shop = Make(new NullPurchaseService());
            shop.Restore();
            CollectionAssert.AreEqual(new[] { "Could not reach the store" }, said);
        }

        [Test]
        public void PriceArrivingLater_ShowsBuy()
        {
            editor = new EditorPurchaseService(pricesKnown: false);
            shop = Make(editor);
            int changes = 0;
            shop.Changed += () => changes++;
            shop.Tap("cap_gold");
            Assert.AreEqual(ShopButton.Hidden, shop.Button);
            changes = 0;

            editor.ShowPrices();

            Assert.AreEqual(ShopButton.Buy, shop.Button);
            Assert.AreEqual("$1.99", shop.Price("cap_gold"));
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void Price_OfAFreeItem_IsEmpty()
        {
            Assert.AreEqual("", shop.Price("cap_none"));
            Assert.AreEqual("", shop.Price("no_such_item"));
        }

        [Test]
        public void Press_Use_Wears_Saves_AndKeepsOtherTryOns()
        {
            store.Text = Saved("outfit_guard,cap_red", "");
            shop = Make(editor);
            shop.SelectTab(ItemSlot.Cap);
            shop.Tap("cap_red");
            shop.SelectTab(ItemSlot.Outfit);
            shop.Tap("outfit_guard");

            shop.Press();

            Assert.AreEqual("outfit_guard", shop.Worn.Outfit.Id);
            Assert.AreEqual("cap_none", shop.Worn.Cap.Id);
            Assert.AreEqual("cap_red", shop.Shown.Cap.Id);
            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual("1|owned=outfit_guard,cap_red|worn=outfit_guard|money=cash:0,bottle:1,take:bottle", store.Text);
        }

        [Test]
        public void Press_TakeOff_Saves_AndShowsTheDefault()
        {
            store.Text = Saved("outfit_guard,extra_gold_chain", "outfit_guard,extra_gold_chain");
            shop = Make(editor);
            shop.Tap("outfit_guard");

            shop.Press();

            Assert.AreEqual("outfit_classic", shop.Worn.Outfit.Id);
            Assert.AreEqual("outfit_classic", shop.Shown.Outfit.Id);
            Assert.AreEqual(ShopButton.Use, shop.Button);
            Assert.AreEqual("1|owned=outfit_guard,extra_gold_chain|worn=extra_gold_chain|money=cash:0,bottle:1,take:bottle", store.Text);

            shop.SelectTab(ItemSlot.Extra);
            shop.Tap("extra_gold_chain");
            shop.Press();
            Assert.IsFalse(shop.Shown.Wears("extra_gold_chain"));
            Assert.IsEmpty(shop.Worn.Extras);

            shop.Press();
            Assert.IsTrue(shop.Worn.Wears("extra_gold_chain"), "Use puts it back, and the preview shows it");
            Assert.IsTrue(shop.Shown.Wears("extra_gold_chain"));
        }

        [Test]
        public void Press_Use_OnAnExtra_PutsItOnTheLook_OfASavedWardrobe()
        {
            store.Text = Saved("extra_gold_chain", "");
            shop = Make(editor);
            shop.SelectTab(ItemSlot.Extra);
            shop.Tap("extra_gold_chain");

            shop.Press();

            CollectionAssert.AreEqual(new[] { "extra_gold_chain" }, Ids(shop.Worn));
            Assert.AreEqual(ShopButton.TakeOff, shop.Button);
        }

        [Test]
        public void New_AsksTheStoreForEveryProduct_AfterLoading()
        {
            var service = new FakeService();

            Make(service);

            CollectionAssert.AreEqual(Catalogue.Products, service.Inited.Take(Catalogue.Products.Count));
            CollectionAssert.AreEqual(TestEconomy.Def().packs.Select(p => (p.id, ProductKind.Repeatable, p.editorPrice)),
                service.Inited.Skip(Catalogue.Products.Count).Select(p => (p.Id, p.Kind, p.EditorPrice)));
        }

        [Test]
        public void New_FromADamagedSave_StartsWithTheDefaults()
        {
            store.Text = "garbage";

            shop = Make(editor);

            Assert.AreEqual(Look.Default, shop.Worn);
        }

        [Test]
        public void Tabs_AreTheListGiven_AndTheDefaultHasOnePerSlot_ThenMoney()
        {
            CollectionAssert.AreEqual(new ItemSlot?[] { ItemSlot.Skin, ItemSlot.Outfit, ItemSlot.Cap, ItemSlot.Extra, null }, shop.Tabs.Select(t => t.Slot));

            var sixth = new ShopTab(Strings.Key.Shop, ItemSlot.Skin);
            var model = new ShopModel(new PlayerSave(store, TestEconomy.Def()), editor, ShopTab.All.Concat(new[] { sixth }).ToArray());
            model.SelectTab(sixth);
            Assert.AreSame(sixth, model.Tab);
            Assert.AreEqual("skin_tone_1", model.Selected.Id);

            model.Tap("skin_tone_2");
            Assert.AreSame(sixth, model.Tab, "a tap on one of its own items keeps the tab");
        }

        [Test]
        public void EveryTab_HasALabel()
        {
            foreach (ShopTab tab in ShopTab.All) Assert.IsTrue(Strings.TryGet(tab.LabelKey, out _), tab.LabelKey);
        }

        [Test]
        public void ARepeatableProduct_NeverEntersTheWardrobe()
        {
            var service = new FakeService();
            shop = Make(service);

            service.RaiseBought("money_test");
            service.RaiseRestored("money_test");
            service.RaiseRestored("money_small");

            Assert.AreEqual(0, store.Saves);
            Assert.IsEmpty(service.Finished, "a build that knows it can still give it");
            Assert.IsEmpty(said);
        }

        [Test]
        public void TheMoneyTab_StartsOnTheFirstPack_AndHasNoItem()
        {
            shop.Open(ShopTab.Money);
            Assert.AreSame(ShopTab.Money, shop.Tab);
            Assert.IsNull(shop.Selected);
            Assert.AreEqual("money_small", shop.Pack.id);
            Assert.AreEqual(4, shop.Packs.Count);
            Assert.AreEqual("$0.99", shop.Price("money_small"));
            Assert.IsTrue(shop.SellsMoney);

            shop.TapPack("money_large");
            shop.TapPack("no_such_pack");
            Assert.AreEqual("money_large", shop.Pack.id);
            Assert.AreEqual(Look.Default, shop.Shown);

            shop.Tap("cap_red");
            Assert.IsNull(shop.Pack);
            Assert.AreEqual("cap_red", shop.Selected.Id);
            shop.SelectTab(ShopTab.Money);
            Assert.AreEqual("money_small", shop.Pack.id);
            Assert.IsNull(shop.Selected);
            shop.Open();
            Assert.IsNull(shop.Pack);
        }

        [TestCase(true, false, "$0.99", 0, ShopButton.Buy, Strings.Key.ForEscapeItems)]
        [TestCase(false, true, "$0.99", 0, ShopButton.Hidden, Strings.Key.WaitingForApproval)]
        [TestCase(false, true, "$0.99", 1000, ShopButton.Hidden, Strings.Key.WaitingForApproval)]
        [TestCase(true, false, "$0.99", 951, ShopButton.Hidden, Strings.Key.MoneyFull)]
        [TestCase(true, false, "", 951, ShopButton.Hidden, Strings.Key.NotAvailableYet)]
        [TestCase(true, false, "", 0, ShopButton.Hidden, Strings.Key.NotAvailableYet)]
        [TestCase(false, false, "$0.99", 0, ShopButton.Hidden, Strings.Key.NotAvailableYet)]
        public void APack_SaysWhyItCanOrCannotBeBought(bool sells, bool waits, string price, int money, ShopButton button, string note)
        {
            store.Text = "1|money=cash:" + money;
            shop = Make(new FakeService { Sells = sells, Waits = waits, ShownPrice = price });
            shop.Open(ShopTab.Money);
            Assert.AreEqual(button, shop.Button);
            Assert.AreEqual(note, shop.Note);
            Assert.AreEqual(price.Length > 0, shop.SellsMoney);
        }

        [TestCase(BuyEnd.Cancelled, "")]
        [TestCase(BuyEnd.Failed, "Purchase failed")]
        [TestCase(BuyEnd.Waiting, "Waiting for approval")]
        public void AStoppedPurchase_SaysWhatHappened(BuyEnd end, string words)
        {
            var service = new FakeService();
            shop = Make(service);
            int changes = 0;
            shop.Changed += () => changes++;
            service.RaiseStopped("money_small", end);
            Assert.AreEqual(words, shop.Message);
            Assert.AreEqual(1, changes);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void MoneyFromElsewhere_ReachesTheScreen()
        {
            var save = new PlayerSave(store, TestEconomy.Def());
            var model = new ShopModel(save, editor);
            int shown = -1;
            model.Changed += () => shown = model.Money;
            save.Earn("job", 9);
            Assert.AreEqual(9, shown);
        }

        [Test]
        public void Clothes_AreFinishedOnceSaved()
        {
            var service = new FakeService();
            shop = Make(service);
            service.RaiseBought("cap_red");
            CollectionAssert.AreEqual(new[] { "cap_red" }, service.Finished);
            Assert.AreEqual(1, store.Saves);
        }

        sealed class FakeService : IPurchaseService
        {
            public IReadOnlyList<ProductDef> Inited;
            public bool Sells = true;
            public string ShownPrice = "";
            public bool Waits;
            public readonly List<string> Finished = new List<string>();

            public event System.Action<Purchase> Bought;
            public event System.Action<string> Restored;
            public event System.Action<string, BuyEnd> Stopped;
            public event System.Action Changed;

            public void Init(IReadOnlyList<ProductDef> products) => Inited = products;

            public bool CanBuy(string productId) => Sells;

            public bool IsWaiting(string productId) => Waits;

            public string Price(string productId) => ShownPrice;

            public void Buy(string productId)
            {
            }

            public void Finish(Purchase purchase) => Finished.Add(purchase.ProductId);

            public void Restore(System.Action<RestoreResult> onDone) => onDone(RestoreResult.NothingToRestore);

            public void RaiseBought(string id) => Bought?.Invoke(new Purchase(id, System.Guid.NewGuid().ToString("N")));

            public void RaiseStopped(string id, BuyEnd end) => Stopped?.Invoke(id, end);

            public void RaiseRestored(string id) => Restored?.Invoke(id);

            public void RaiseChanged() => Changed?.Invoke();
        }
    }
}
