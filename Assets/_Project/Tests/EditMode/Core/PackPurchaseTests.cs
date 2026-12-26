using System;
using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // A pack from the tap to the wallet over a real save: whatever goes wrong on the way, it pays once if it was paid for and never otherwise.
    public class PackPurchaseTests
    {
        const string Small = "money_small";
        const string Medium = "money_medium";
        const int SmallMoney = 50;
        const int MediumMoney = 80;
        const int Start = 5;

        sealed class PowerCut : Exception
        {
        }

        // Counts every write of the game and the store together, and cuts the power at one of them.
        sealed class Phone
        {
            const int Never = -1;

            int left = Never;
            bool lands;

            public void CutAt(int write, bool afterItLands)
            {
                left = write;
                lands = afterItLands;
            }

            public void Mend() => left = Never;

            public void Write(Action write)
            {
                if (left == 0)
                {
                    if (lands) write();
                    throw new PowerCut();
                }
                if (left > 0) left--;
                write();
            }
        }

        sealed class Disk : IWardrobeStore
        {
            readonly Phone phone;
            public readonly List<string> Written = new List<string>();
            public string Text;

            public Disk(Phone phone, string text)
            {
                this.phone = phone;
                Text = text;
            }

            public string Load() => Text;

            public void Save(string text) => phone.Write(() =>
            {
                Text = text;
                Written.Add(text);
            });
        }

        Phone phone;
        Disk disk;
        Disk memory;
        StoreAnswer answer;
        PlayerSave save;
        EditorPurchaseService store;
        ShopModel shop;
        List<string> said;
        List<string> earned;

        [SetUp]
        public void SetUp()
        {
            answer = StoreAnswer.Pays;
            NewPhone("1|money=cash:" + Start, null);
            StartTheGame();
        }

        void NewPhone(string saved, string bought)
        {
            phone = new Phone();
            disk = new Disk(phone, saved);
            memory = new Disk(phone, bought);
        }

        // New objects on the same two stores, as after a restart.
        void StartTheGame()
        {
            said = new List<string>();
            earned = new List<string>();
            save = new PlayerSave(disk, TestEconomy.Def());
            save.Earned += (source, amount) => earned.Add(source + " " + amount);
            store = new EditorPurchaseService(true, memory, () => answer);
            shop = new ShopModel(save, store);
            shop.Said += said.Add;
        }

        void Buy(string pack)
        {
            shop.Open(ShopTab.Money);
            shop.TapPack(pack);
            Assert.AreEqual(ShopButton.Buy, shop.Button);
            shop.Press();
        }

        int MoneyOnDisk => new PlayerSave(new MemoryWardrobeStore { Text = disk.Text }, TestEconomy.Def()).Money;

        void AssertNothingIsOpen() => Assert.IsTrue(string.IsNullOrEmpty(memory.Text), "still unfinished: " + memory.Text);

        [Test]
        public void APack_PaysWholeInOneWrite_WithItsMark_AndSaysSo()
        {
            Buy(Small);

            Assert.AreEqual(1, disk.Written.Count);
            StringAssert.Contains("money=cash:" + (Start + SmallMoney), disk.Text);
            StringAssert.Contains("|paid=money_small:", disk.Text);
            CollectionAssert.AreEqual(new[] { "You got 50!" }, said);
            CollectionAssert.AreEqual(new[] { "money_small 50" }, earned);
            Assert.AreEqual(Start + SmallMoney, shop.Money);
            AssertNothingIsOpen();
        }

        [Test]
        public void TheSameToken_PaysOnce_AndIsStillWritten()
        {
            PackDef pack = TestEconomy.Def().packs[0];
            Assert.IsTrue(save.PayPack(pack, "token"));
            Assert.IsFalse(save.PayPack(pack, "token"));
            Assert.AreEqual(2, disk.Written.Count, "the first write may have failed");
            Assert.AreEqual(Start + SmallMoney, save.Money);
            CollectionAssert.AreEqual(new[] { "money_small 50" }, earned);

            StartTheGame();
            Assert.IsFalse(save.PayPack(pack, "token"));
            Assert.AreEqual(Start + SmallMoney, save.Money);
        }

        [Test]
        public void ThreePurchases_PayThreeTimes()
        {
            for (int i = 0; i < 3; i++) Buy(Small);
            StartTheGame();
            Assert.AreEqual(Start + 3 * SmallMoney, save.Money);
        }

        [TestCase(StoreAnswer.Cancels, "")]
        [TestCase(StoreAnswer.Fails, "Purchase failed")]
        [TestCase(StoreAnswer.Waits, "Waiting for approval")]
        public void ACancelledFailedOrWaitingPurchase_PaysNothing(StoreAnswer given, string words)
        {
            answer = given;
            Buy(Small);
            Assert.AreEqual(words, string.Join(",", said));

            StartTheGame();

            Assert.AreEqual(Start, save.Money);
            Assert.IsEmpty(disk.Written);
            Assert.IsEmpty(earned);
        }

        [Test]
        public void ClosedBeforePaying_PaysOnce_AfterARestart()
        {
            answer = StoreAnswer.ClosesBeforePaying;
            Buy(Small);
            Assert.AreEqual(Start, save.Money);

            for (int i = 0; i < 3; i++)
            {
                StartTheGame();
                Assert.AreEqual(Start + SmallMoney, save.Money);
                Assert.AreEqual(i == 0 ? "You got 50!" : "", shop.Message);
            }
            AssertNothingIsOpen();
        }

        [Test]
        public void ClosedBeforeFinishing_PaysNothingMore()
        {
            answer = StoreAnswer.ClosesBeforeFinishing;
            Buy(Small);
            StringAssert.StartsWith("paid:", memory.Text);
            StartTheGame();
            StringAssert.StartsWith("paid:", memory.Text);

            answer = StoreAnswer.Pays;
            StartTheGame();

            Assert.AreEqual(Start + SmallMoney, save.Money);
            Assert.AreEqual("", shop.Message);
            AssertNothingIsOpen();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AFailedSave_IsNotFinished_AndOnePaymentFollows(bool restart)
        {
            shop.Open(ShopTab.Money);
            // The store's own note lands, the wallet's write does not.
            phone.CutAt(1, afterItLands: false);
            Assert.Throws<PowerCut>(shop.Press);
            phone.Mend();
            StringAssert.StartsWith("paid:", memory.Text);
            Assert.AreEqual(Start, MoneyOnDisk);

            if (restart) StartTheGame();
            else shop.Press();

            Assert.AreEqual(Start + SmallMoney, save.Money);
            Assert.AreEqual(Start + SmallMoney, MoneyOnDisk);
            AssertNothingIsOpen();
        }

        [Test]
        public void AListenerThatBreaks_AfterTheSave_CostsNothingAndPaysNothingMore()
        {
            Action broken = () => throw new InvalidOperationException();
            save.Changed += broken;
            shop.Open(ShopTab.Money);
            Assert.Throws<InvalidOperationException>(shop.Press);
            StringAssert.StartsWith("paid:", memory.Text);

            StartTheGame();

            Assert.AreEqual(Start + SmallMoney, save.Money);
            AssertNothingIsOpen();
        }

        // True when the power went before the purchase was through.
        bool Dies(Action act)
        {
            try
            {
                act();
                return false;
            }
            catch (PowerCut)
            {
                return true;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ThePowerGoes_AtAnyWrite_AndAgainAfterTheRestart_AndItPaysExactlyOnce(bool lands)
        {
            const int Enough = 10;
            int cuts = 0;
            bool died = true;
            for (int first = 0; died; first++)
            {
                Assert.Less(first, Enough, "the purchase never gets through");
                NewPhone("1|money=cash:" + Start, null);
                StartTheGame();
                phone.CutAt(first, lands);
                died = Dies(() => Buy(Small));
                phone.Mend();
                bool paid = !string.IsNullOrEmpty(memory.Text) || MoneyOnDisk > Start;
                Assert.IsTrue(paid || first == 0 && !lands, "only a purchase the store never noted is lost");
                string saved = disk.Text;
                string bought = memory.Text;

                bool diedAgain = true;
                for (int second = 0; diedAgain; second++)
                {
                    Assert.Less(second, Enough, "the restart never gets through");
                    NewPhone(saved, bought);
                    phone.CutAt(second, lands);
                    diedAgain = Dies(StartTheGame);
                    phone.Mend();
                    for (int i = 0; i < 2; i++)
                    {
                        StartTheGame();
                        Assert.AreEqual(paid ? Start + SmallMoney : Start, MoneyOnDisk, "cut at " + first + ", then at " + second);
                        Assert.AreEqual(MoneyOnDisk, save.Money);
                        AssertNothingIsOpen();
                    }
                    cuts++;
                }
            }
            Assert.Greater(cuts, 5, "the cuts did not reach the writes");
        }

        [Test]
        public void AnApprovedPurchase_PaysOnce_WhileTheShopIsClosed_AndIsToldAtTheNextOpening()
        {
            answer = StoreAnswer.Waits;
            Buy(Small);
            shop.Close();
            Assert.AreEqual("", shop.Message);

            store.Approve();
            store.Approve();

            Assert.AreEqual(Start + SmallMoney, save.Money);
            shop.Open();
            Assert.AreEqual("You got 50!", shop.Message);
            shop.Close();
            shop.Open();
            Assert.AreEqual("", shop.Message);
        }

        [Test]
        public void AnAnswerOnAnotherTab_Pays_AndLeavesTheSelectionAlone()
        {
            answer = StoreAnswer.Waits;
            Buy(Medium);
            shop.Tap("cap_red");

            store.Approve();

            Assert.AreEqual(Start + MediumMoney, save.Money);
            Assert.AreEqual("cap_red", shop.Selected.Id);
            Assert.AreEqual(ItemSlot.Cap, shop.Tab.Slot);

            Buy(Medium);
            shop.TapPack(Small);
            store.Approve();
            Assert.AreEqual(Small, shop.Pack.id);
            Assert.AreSame(ShopTab.Money, shop.Tab);
        }

        [Test]
        public void ADeclinedPurchase_PaysNothing_AndCanBeBoughtAgain()
        {
            answer = StoreAnswer.Waits;
            Buy(Small);
            Assert.AreEqual(ShopButton.Hidden, shop.Button);
            Assert.AreEqual(Strings.Key.WaitingForApproval, shop.Note);

            store.Decline();

            Assert.AreEqual("Purchase failed", shop.Message);
            answer = StoreAnswer.Pays;
            Buy(Small);
            StartTheGame();
            Assert.AreEqual(Start + SmallMoney, save.Money);
        }

        [Test]
        public void WithoutRoom_ThereIsNoBuying()
        {
            NewPhone("1|money=cash:950", null);
            StartTheGame();
            shop.Open(ShopTab.Money);
            Assert.AreEqual(ShopButton.Buy, shop.Button, "exactly full is still room");
            shop.TapPack(Medium);

            Assert.AreEqual(ShopButton.Hidden, shop.Button);
            Assert.AreEqual(Strings.Key.MoneyFull, shop.Note);
            shop.Press();
            Assert.IsNull(memory.Text);
            Assert.AreEqual(950, save.Money);
        }

        [Test]
        public void ALateDelivery_ArrivesWhole_AboveTheMost_ButNeverOverflows()
        {
            answer = StoreAnswer.Waits;
            Buy(Small);
            save.Earn("job", 990);
            Assert.AreEqual(995, save.Money);

            store.Approve();
            Assert.AreEqual(1045, save.Money);
            StartTheGame();
            Assert.AreEqual(1045, save.Money);

            NewPhone("1|money=cash:" + (int.MaxValue - 1), "paid:money_small:token");
            StartTheGame();
            Assert.AreEqual(int.MaxValue, save.Money);
            AssertNothingIsOpen();
        }

        [Test]
        public void Clothes_ComingBackAfterAFailedSave_AreGivenOnce_AndNotPutOnAgain()
        {
            shop.Tap("cap_red");
            phone.CutAt(1, afterItLands: false);
            Assert.Throws<PowerCut>(shop.Press);
            phone.Mend();
            StringAssert.StartsWith("paid:cap_red:", memory.Text);

            answer = StoreAnswer.ClosesBeforeFinishing;
            StartTheGame();
            Assert.IsTrue(shop.Owns("cap_red"));
            Assert.AreEqual("cap_red", shop.Worn.Cap.Id);
            shop.Tap("cap_red");
            shop.Press();
            Assert.AreEqual("cap_none", shop.Worn.Cap.Id);

            answer = StoreAnswer.Pays;
            StartTheGame();

            Assert.IsTrue(shop.Owns("cap_red"));
            Assert.AreEqual("cap_none", shop.Worn.Cap.Id, "he took it off");
            Assert.AreEqual("", shop.Message);
            AssertNothingIsOpen();
        }
    }
}
