using Hidden.Core;

namespace Hidden.Tests.Core
{
    // Numbers that differ from the shipped file on purpose, so a value copied into code fails a test.
    static class TestEconomy
    {
        public const int BottlePrice = 7;
        public const int ShockPrice = 11;

        public static EconomyDef Def() => new EconomyDef
        {
            maxMoney = 1000,
            maxOwned = 5,
            kindsPerLevel = 2,
            eachPerLevel = 2,
            gift = new[] { new GiftDef { id = "bottle", count = 1 } },
            items = new[]
            {
                new PriceDef { id = "bottle", price = BottlePrice }, new PriceDef { id = "smoke", price = 1 }, new PriceDef { id = "jammer", price = 1 },
                new PriceDef { id = "shock", price = ShockPrice }, new PriceDef { id = "knife", price = 1 }, new PriceDef { id = "gun", price = 1 },
            },
            bottle = new BottleDef { throwCells = 10f, hearCells = 5f, cellsPerSecond = 10f, minSeconds = 0.3f },
            smoke = new SmokeDef { throwCells = 2f, widthCells = 1f, seconds = 4f },
            jammer = new JammerDef { seconds = 7f },
            shock = new ShockDef { rangeCells = 2.5f, seconds = 4f },
            knife = new KnifeDef { rangeCells = 0.8f, seconds = 9f },
            jobs = new[] { new PayDef { id = "laundry", pay = 3 } },
            jobsAtFullPayPerDay = 2,
            laterJobShare = 0.25f,
            sideTasks = new[] { new PayDef { id = "ghost", pay = 4 } },
            packs = new[] { new PackDef { id = "money_small", money = 50, editorPrice = "$0.99" } },
        };
    }
}
