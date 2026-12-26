using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;
#if !UNITY_EDITOR
using System.Runtime.CompilerServices;
#endif

namespace Hidden.Tests.Core
{
    // The shipped prices, pay and packs: the numbers may change at any time, so only their shape is checked.
    public class EconomyFileTests
    {
#if UNITY_EDITOR
        static EconomyDef Shipped() => UnityEngine.JsonUtility.FromJson<EconomyDef>(File.ReadAllText(UnityEngine.Application.dataPath + "/_Project/Config/economy.json"));
#else
        static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path);

        static EconomyDef Shipped() => System.Text.Json.JsonSerializer.Deserialize<EconomyDef>(
            File.ReadAllText(Here() + "/../../../Config/economy.json"),
            new System.Text.Json.JsonSerializerOptions { IncludeFields = true, UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow });
#endif

        [Test]
        public void TheShippedFile_HasNoProblems()
        {
            CollectionAssert.IsEmpty(Shipped().Validate());
        }

        [Test]
        public void EveryPack_GivesMoreMoneyThanTheOneBefore_AndHasItsOwnId()
        {
            PackDef[] packs = Shipped().packs;
            CollectionAssert.AllItemsAreUnique(packs.Select(p => p.id));
            for (int i = 1; i < packs.Length; i++) Assert.Greater(packs[i].money, packs[i - 1].money);
        }

        [Test]
        public void TheLastDailyGift_IsTheBiggest_AndTheOthersAreAlike()
        {
            int[] gifts = Shipped().dailyGift;
            for (int i = 1; i < gifts.Length - 1; i++) Assert.AreEqual(gifts[0], gifts[i]);
            Assert.Greater(gifts[gifts.Length - 1], gifts[0]);
        }

        [Test]
        public void ABrokenFile_NamesEveryProblem()
        {
            EconomyDef def = TestEconomy.Def();
            def.items = def.items.Skip(1).Concat(new[] { new PriceDef { id = "sword", price = -1 } }).ToArray();
            def.kindsPerLevel = 3;
            def.shock = null;
            def.gift[0].id = "rope";
            def.gun = null;
            def.smoke.cellsPerSecond = 0f;
            def.bottle.hearCells = 0f;
            def.rewards = null;
            def.steal.rangeCells = 0f;
            def.steal.max = def.steal.min - 1;

            List<string> problems = def.Validate();

            foreach (string part in new[] { "no price for 'bottle'", "unknown id 'sword'", "price of 'sword'", "kindsPerLevel", "shock is missing", "'rope' cannot be given", "gun is missing", "smoke.cellsPerSecond", "bottle.hearCells", "rewards is missing", "steal.rangeCells", "steal.max" })
                Assert.IsTrue(problems.Any(p => p.Contains(part)), part);
        }

        [Test]
        public void BrokenPacks_AreNamed()
        {
            EconomyDef def = TestEconomy.Def();
            def.packs[0].id = "cap_red";
            def.packs[1].id = "Money 2";
            def.packs[2].id = def.packs[3].id;
            def.packs[2].editorPrice = "";
            def.packs[3].money = 0;
            string problems = string.Join("\n", def.Validate());
            foreach (string part in new[] { "'cap_red' is an item of the shop", "'Money 2' is not a valid id", "'money_huge' is listed twice", "no editorPrice for 'money_huge'", "money in 'money_huge'" })
                StringAssert.Contains(part, problems);

            def = TestEconomy.Def();
            def.packs[0].id = new string('m', 65);
            StringAssert.Contains("is not a valid id", string.Join("\n", def.Validate()));
            def.packs = new PackDef[0];
            StringAssert.Contains("packs must list 1 to 4", string.Join("\n", def.Validate()));
            def.packs = TestEconomy.Def().packs.Concat(new[] { new PackDef { id = "money_more", money = 1, editorPrice = "$1" } }).ToArray();
            StringAssert.Contains("packs must list 1 to 4", string.Join("\n", def.Validate()));
        }

        [Test]
        public void StealingReaches_FurtherThanACatch()
        {
            Assert.Greater(Shipped().steal.rangeCells, new OfficerConfig().catchDistance);
        }

        [Test]
        public void ThePacks_AreTheAgreedOnes()
        {
            PackDef[] packs = Shipped().packs;
            CollectionAssert.AreEqual(new[] { 200, 700, 2800, 6500 }, packs.Select(p => p.money));
            CollectionAssert.AreEqual(new[] { "$0.99", "$2.99", "$9.99", "$19.99" }, packs.Select(p => p.editorPrice));
        }

        [Test]
        public void AnEmptyFile_IsRefused_NotACrash()
        {
            CollectionAssert.IsNotEmpty(new EconomyDef().Validate());
        }

        [Test]
        public void TheTestEconomy_IsSound()
        {
            CollectionAssert.IsEmpty(TestEconomy.Def().Validate());
        }
    }
}
